using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Services;

public class CampaignLifecycleService
{
    private readonly ApplicationDbContext _db;
    private readonly DiscountService _discountService;
    private readonly ILogger<CampaignLifecycleService> _logger;

    public CampaignLifecycleService(
        ApplicationDbContext db,
        DiscountService discountService,
        ILogger<CampaignLifecycleService> logger)
    {
        _db = db;
        _discountService = discountService;
        _logger = logger;
    }

    public async Task ProcessAllAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var candidateIds = await _db.Campaigns
            .Where(c => c.Status == CampaignStatus.Scheduled || c.Status == CampaignStatus.Active || c.Status == CampaignStatus.Closed)
            .Select(c => c.Id)
            .ToListAsync(ct);

        foreach (var id in candidateIds)
        {
            if (ct.IsCancellationRequested) break;
            try
            {
                await ProcessCampaignAsync(id, now, ct);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(ex, "Concurrency conflict while processing campaign {CampaignId}. Will retry on next cycle.", id);
            }
        }

        await AutoCompleteShippedOrdersAsync(now, ct);
    }

    public async Task ProcessCampaignAsync(int campaignId, DateTime? nowOverrideUtc = null, CancellationToken ct = default)
    {
        var now = nowOverrideUtc ?? DateTime.UtcNow;

        var campaign = await _db.Campaigns
            .Include(c => c.DiscountTiers)
            .Include(c => c.Orders)
                .ThenInclude(o => o.BusinessProfile)
            .Include(c => c.Orders)
                .ThenInclude(o => o.CashbackTransaction)
            .FirstOrDefaultAsync(c => c.Id == campaignId, ct);

        if (campaign is null)
            return;

        bool changed = false;

        // 1. Scheduled -> Active
        if (campaign.Status == CampaignStatus.Scheduled && now >= campaign.StartTimeUtc)
        {
            campaign.Status = CampaignStatus.Active;
            campaign.UpdatedAtUtc = now;
            changed = true;
        }

        if (campaign.Status == CampaignStatus.Active)
        {
            // 2. Day 2 start (+24h): Reserved -> AwaitingPayment
            if (now >= campaign.Day2StartUtc && now < campaign.BookingExpiryUtc)
            {
                foreach (var order in campaign.Orders.Where(o => o.Status == OrderStatus.Reserved))
                {
                    order.Status = OrderStatus.AwaitingPayment;
                    order.UpdatedAtUtc = now;
                    _db.Notifications.Add(new Notification
                    {
                        UserId = order.BusinessProfile.UserId,
                        Type = NotificationType.Day2PaymentWindowStarted,
                        Title = "2. Gün Ödeme Penceresi Başladı",
                        Message = $"'{campaign.Title}' kampanyasındaki #{order.Id} numaralı rezervasyonunuz için ödeme penceresi açıldı. 48. saat dolmadan ödemenizi tamamlayın.",
                        TargetUrl = "/Buyer",
                        CreatedAtUtc = now
                    });
                    changed = true;
                }
            }

            // 3. Individual order payment expiry: each unpaid order expires 48h after its OWN creation (or when campaign ends),
            // never based on the campaign's Day 2 boundary (so new orders placed after Hour 48 stay payable while campaign is active!)
            foreach (var order in campaign.Orders.Where(o => o.Status == OrderStatus.Reserved || o.Status == OrderStatus.AwaitingPayment))
            {
                var orderDeadlineUtc = order.CreatedAtUtc.AddHours(48);
                if (now >= orderDeadlineUtc || now >= campaign.EndTimeUtc)
                {
                    order.Status = OrderStatus.Expired;
                    order.ExpiredAtUtc = now;
                    order.UpdatedAtUtc = now;
                    _db.Notifications.Add(new Notification
                    {
                        UserId = order.BusinessProfile.UserId,
                        Type = NotificationType.BookingExpired,
                        Title = "Sipariş Ödeme Süresi Doldu",
                        Message = $"'{campaign.Title}' kampanyasındaki #{order.Id} numaralı ödenmemiş siparişinizin ödeme süresi doldu. Kampanya hâlâ aktifse yeni sipariş oluşturabilirsiniz.",
                        TargetUrl = $"/Campaign/Details/{campaign.Id}",
                        CreatedAtUtc = now
                    });
                    changed = true;
                }
            }

            // 4. Campaign end -> Closed
            if (now >= campaign.EndTimeUtc)
            {
                campaign.Status = CampaignStatus.Closed;
                campaign.ClosedAtUtc = now;
                campaign.UpdatedAtUtc = now;
                changed = true;
            }
        }

        if (changed)
        {
            await _db.SaveChangesAsync(ct);
        }

        // 5. Closed -> Settled (idempotent)
        if (campaign.Status == CampaignStatus.Closed)
        {
            await SettleCampaignAsync(campaign.Id, now, ct);
        }
    }

    public async Task<bool> SettleCampaignAsync(int campaignId, DateTime? nowOverrideUtc = null, CancellationToken ct = default)
    {
        var now = nowOverrideUtc ?? DateTime.UtcNow;

        using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var campaign = await _db.Campaigns
                .Include(c => c.DiscountTiers)
                .Include(c => c.SellerBusinessProfile)
                .Include(c => c.Orders)
                    .ThenInclude(o => o.BusinessProfile)
                .Include(c => c.Orders)
                    .ThenInclude(o => o.CashbackTransaction)
                .FirstOrDefaultAsync(c => c.Id == campaignId, ct);

            if (campaign is null)
                return false;

            // Already settled or cancelled -> idempotent exit
            if (campaign.Status == CampaignStatus.Settled || campaign.Status == CampaignStatus.Cancelled)
                return false;

            if (campaign.Status != CampaignStatus.Closed)
                return false;

            // Expire any lingering unpaid orders safely
            foreach (var unpaid in campaign.Orders.Where(o => o.Status == OrderStatus.Reserved || o.Status == OrderStatus.AwaitingPayment))
            {
                unpaid.Status = OrderStatus.Expired;
                unpaid.ExpiredAtUtc = now;
                unpaid.UpdatedAtUtc = now;
            }

            var paidOrders = campaign.Orders
                .Where(o => o.Status is OrderStatus.Paid or OrderStatus.Processing or OrderStatus.Shipped or OrderStatus.Delivered or OrderStatus.Completed or OrderStatus.Disputed)
                .ToList();

            var totalPaidVolume = paidOrders.Sum(o => o.Quantity);
            campaign.TotalPaidQuantity = totalPaidVolume;

            var finalDiscount = _discountService.DetermineFinalDiscount(campaign.BaseDiscount, totalPaidVolume, campaign.DiscountTiers);
            campaign.FinalDiscountPercentage = finalDiscount;
            campaign.Status = CampaignStatus.Settled;
            campaign.SettledAtUtc = now;
            campaign.UpdatedAtUtc = now;

            foreach (var order in paidOrders)
            {
                order.FinalDiscountPercentage = finalDiscount;
                order.AmountAtFinalDiscount = CurrencyHelper.CalculateAmount(order.Quantity, order.UnitPriceSnapshot, finalDiscount);
                order.UpdatedAtUtc = now;

                if (order.CashbackTransaction is null)
                {
                    var cashbackAmount = Math.Max(0m, CurrencyHelper.RoundMoney(order.InitialAmountPaid - order.AmountAtFinalDiscount.Value));
                    var cbStatus = cashbackAmount > 0m ? CashbackStatus.Pending : CashbackStatus.NotApplicable;

                    _db.CashbackTransactions.Add(new CashbackTransaction
                    {
                        CampaignOrderId = order.Id,
                        Amount = cashbackAmount,
                        AppliedFinalDiscount = finalDiscount,
                        Status = cbStatus,
                        CreatedAtUtc = now,
                        Note = cashbackAmount > 0m
                            ? $"Toplu indirim %{finalDiscount:N2} olarak sonuçlandı. Sipariş tamamlandığında kullanılabilir."
                            : "Ek kademe indirimi oluşmadı."
                    });

                    if (cashbackAmount > 0m)
                    {
                        _db.Notifications.Add(new Notification
                        {
                            UserId = order.BusinessProfile.UserId,
                            Type = NotificationType.CashbackIssued,
                            Title = "Cashback Tanımlandı",
                            Message = $"'{campaign.Title}' kampanyası %{finalDiscount:N2} indirimle sonuçlandı. #{order.Id} siparişiniz için {CurrencyHelper.FormatTry(cashbackAmount)} cashback (beklemede) oluşturuldu.",
                            TargetUrl = "/Buyer",
                            CreatedAtUtc = now
                        });
                    }
                }

                _db.Notifications.Add(new Notification
                {
                    UserId = order.BusinessProfile.UserId,
                    Type = NotificationType.CampaignSettled,
                    Title = "Kampanya Sonuçlandı",
                    Message = $"'{campaign.Title}' kampanyası tamamlandı. Nihai toplu indirim oranı: %{finalDiscount:N2}.",
                    TargetUrl = "/Buyer",
                    CreatedAtUtc = now
                });
            }

            _db.Notifications.Add(new Notification
            {
                UserId = campaign.SellerBusinessProfile.UserId,
                Type = NotificationType.CampaignSettled,
                Title = "Kampanyanız Sonuçlandı",
                Message = $"'{campaign.Title}' kampanyası {paidOrders.Count} ödenmiş sipariş ve toplam {totalPaidVolume} birim hacim ile %{finalDiscount:N2} nihai indirimle sonuçlandı. Artık sipariş hazırlığına başlayabilirsiniz.",
                TargetUrl = "/Seller/Orders",
                CreatedAtUtc = now
            });

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return true;
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<int> AutoCompleteShippedOrdersAsync(DateTime? nowOverrideUtc = null, CancellationToken ct = default)
    {
        var now = nowOverrideUtc ?? DateTime.UtcNow;
        var cutoff = now.AddDays(-7);

        var eligible = await _db.CampaignOrders
            .Include(o => o.Dispute)
            .Include(o => o.CashbackTransaction)
            .Include(o => o.Payments)
            .Include(o => o.BusinessProfile)
            .Include(o => o.Campaign)
            .Where(o => o.Status == OrderStatus.Shipped
                        && o.ShippedAtUtc != null
                        && o.ShippedAtUtc <= cutoff
                        && o.Dispute == null)
            .ToListAsync(ct);

        int count = 0;
        foreach (var order in eligible)
        {
            order.Status = OrderStatus.Completed;
            order.DeliveredAtUtc ??= now;
            order.CompletedAtUtc = now;
            order.UpdatedAtUtc = now;

            if (order.CashbackTransaction is { Status: CashbackStatus.Pending } cb)
            {
                cb.Status = CashbackStatus.Completed;
                cb.CompletedAtUtc = now;
            }

            var heldPayment = order.Payments.FirstOrDefault(p => p.Status == PaymentStatus.PaidAndHeld);
            if (heldPayment is not null)
            {
                var completedCb = order.CashbackTransaction?.Status == CashbackStatus.Completed ? order.CashbackTransaction.Amount : 0m;
                var net = Math.Max(0m, CurrencyHelper.RoundMoney(order.InitialAmountPaid - completedCb));
                heldPayment.Status = PaymentStatus.ReleasedToSeller;
                heldPayment.ReleasedAmount = net;
                heldPayment.ReleasedAtUtc = now;
            }

            _db.Notifications.Add(new Notification
            {
                UserId = order.BusinessProfile.UserId,
                Type = NotificationType.OrderShipped,
                Title = "Sipariş Otomatik Tamamlandı",
                Message = $"#{order.Id} numaralı siparişiniz kargolanmasının üzerinden 7 gün geçtiği ve itiraz bulunmadığı için otomatik olarak tamamlandı.",
                TargetUrl = "/Buyer",
                CreatedAtUtc = now
            });
            count++;
        }

        if (count > 0)
            await _db.SaveChangesAsync(ct);

        return count;
    }
}
