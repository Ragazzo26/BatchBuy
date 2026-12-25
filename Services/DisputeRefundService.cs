using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Services;

public class DisputeRefundService
{
    private readonly ApplicationDbContext _db;
    private readonly AuditLogService _audit;

    public DisputeRefundService(ApplicationDbContext db, AuditLogService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<OperationResult> CancelCampaignByAdminOrSellerAsync(
        int campaignId,
        string actorUserId,
        string actorEmail,
        bool isAdmin,
        int? sellerBusinessProfileId,
        string? reason,
        CancellationToken ct = default)
    {
        var effectiveReason = string.IsNullOrWhiteSpace(reason) ? "İptal edildi." : reason.Trim();

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var campaign = await _db.Campaigns
                .Include(c => c.Orders)
                    .ThenInclude(o => o.BusinessProfile)
                .Include(c => c.Orders)
                    .ThenInclude(o => o.CashbackTransaction)
                .Include(c => c.Orders)
                    .ThenInclude(o => o.Payments)
                .Include(c => c.Orders)
                    .ThenInclude(o => o.RefundTransactions)
                .FirstOrDefaultAsync(c => c.Id == campaignId, ct);

            if (campaign is null)
                return new OperationResult(false, "Kampanya bulunamadı.");

            if (campaign.Status == CampaignStatus.Cancelled)
                return new OperationResult(false, "Kampanya zaten iptal edilmiş.");

            if (campaign.Status == CampaignStatus.Settled)
                return new OperationResult(false, "Sonuçlanmış kampanya iptal edilemez.");

            if (!isAdmin)
            {
                if (sellerBusinessProfileId != campaign.SellerBusinessProfileId)
                    return new OperationResult(false, "Bu kampanyayı iptal etme yetkiniz yok.");

                var hasPaidOrders = campaign.Orders.Any(o => o.Status is OrderStatus.Paid or OrderStatus.Processing or OrderStatus.Shipped or OrderStatus.Delivered or OrderStatus.Completed or OrderStatus.Disputed);
                if (campaign.Status == CampaignStatus.Active && hasPaidOrders)
                    return new OperationResult(false, "Ödenmiş siparişi bulunan aktif kampanyayı satıcı iptal edemez. Yöneticiye başvurunuz.");
            }

            var now = DateTime.UtcNow;
            campaign.Status = CampaignStatus.Cancelled;
            campaign.CancelledAtUtc = now;
            campaign.CancellationReason = effectiveReason;
            campaign.UpdatedAtUtc = now;

            foreach (var order in campaign.Orders)
            {
                if (order.Status is OrderStatus.Reserved or OrderStatus.AwaitingPayment)
                {
                    order.Status = OrderStatus.Cancelled;
                    order.CancelledAtUtc = now;
                    order.CancellationReason = effectiveReason;
                    order.UpdatedAtUtc = now;
                }
                else if (order.Status is OrderStatus.Paid or OrderStatus.Processing or OrderStatus.Shipped or OrderStatus.Delivered or OrderStatus.Completed or OrderStatus.Disputed)
                {
                    await IssueFullRefundInternalAsync(order, actorUserId, $"Kampanya iptali: {effectiveReason}", now);
                }

                if (order.Status == OrderStatus.Cancelled)
                {
                    _db.Notifications.Add(new Notification
                    {
                        UserId = order.BusinessProfile.UserId,
                        Type = NotificationType.CampaignCancelled,
                        Title = "Kampanya İptal Edildi",
                        Message = $"'{campaign.Title}' kampanyası iptal edildi.",
                        TargetUrl = "/Buyer",
                        CreatedAtUtc = now
                    });
                }
            }

            await _db.SaveChangesAsync(ct);

            if (isAdmin)
            {
                await _audit.LogAsync(actorUserId, actorEmail, "Campaign", campaign.Id.ToString(), "CancelCampaign", string.IsNullOrWhiteSpace(reason) ? null : reason.Trim());
            }

            await tx.CommitAsync(ct);
            return new OperationResult(true, "Kampanya iptal edildi ve ödenmiş siparişler için tam iade işlemleri oluşturuldu.");
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<OperationResult> ReleaseSellerPaymentAsync(
        int paymentId,
        string adminUserId,
        string adminEmail,
        string? reason,
        CancellationToken ct = default)
    {
        var trimmedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        var payment = await _db.Payments
            .Include(p => p.CampaignOrder)
                .ThenInclude(o => o.CashbackTransaction)
            .Include(p => p.CampaignOrder)
                .ThenInclude(o => o.RefundTransactions)
            .FirstOrDefaultAsync(p => p.Id == paymentId, ct);

        if (payment is null)
            return new OperationResult(false, "Ödeme kaydı bulunamadı.");

        if (payment.Status == PaymentStatus.ReleasedToSeller)
            return new OperationResult(false, "Bu ödeme zaten satıcıya aktarılmış.");

        if (payment.Status != PaymentStatus.ReleasePending)
            return new OperationResult(false, "Yalnızca 'Aktarım Bekliyor' durumundaki ödemeler satıcıya aktarılabilir.");

        var order = payment.CampaignOrder;
        var completedCashback = order.CashbackTransaction?.Status == CashbackStatus.Completed ? order.CashbackTransaction.Amount : 0m;
        var totalRefunds = order.RefundTransactions.Where(r => r.Status == PaymentStatus.Refunded).Sum(r => r.Amount);
        var netRelease = Math.Max(0m, CurrencyHelper.RoundMoney(order.InitialAmountPaid - completedCashback - totalRefunds));

        if (netRelease > order.InitialAmountPaid)
            return new OperationResult(false, "Hesaplanan aktarım tutarı tahsil edilen tutarı aşamaz.");

        var now = DateTime.UtcNow;
        payment.Status = PaymentStatus.ReleasedToSeller;
        payment.ReleasedAmount = netRelease;
        payment.ReleasedAtUtc = now;
        payment.ReleasedByUserId = adminUserId;

        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(adminUserId, adminEmail, "Payment", payment.Id.ToString(), "ReleaseToSeller", trimmedReason, $"Net: {CurrencyHelper.FormatTry(netRelease)}");

        return new OperationResult(true, $"Satıcıya {CurrencyHelper.FormatTry(netRelease)} tutarında ödeme aktarım kaydı tamamlandı.");
    }

    public async Task<OperationResult> ResolveDisputeAsync(
        int disputeId,
        string adminUserId,
        string adminEmail,
        DisputeStatus resolution,
        decimal? partialRefundAmount,
        string? reason,
        CancellationToken ct = default)
    {
        var effectiveReason = string.IsNullOrWhiteSpace(reason) ? "Yönetici kararı." : reason.Trim();
        var trimmedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var dispute = await _db.Disputes
                .Include(d => d.CampaignOrder)
                    .ThenInclude(o => o.BusinessProfile)
                .Include(d => d.CampaignOrder)
                    .ThenInclude(o => o.Campaign)
                        .ThenInclude(c => c.SellerBusinessProfile)
                .Include(d => d.CampaignOrder)
                    .ThenInclude(o => o.CashbackTransaction)
                .Include(d => d.CampaignOrder)
                    .ThenInclude(o => o.Payments)
                .Include(d => d.CampaignOrder)
                    .ThenInclude(o => o.RefundTransactions)
                .FirstOrDefaultAsync(d => d.Id == disputeId, ct);

            if (dispute is null)
                return new OperationResult(false, "İtiraz kaydı bulunamadı.");

            if (dispute.Status is DisputeStatus.ResolvedReleaseToSeller or DisputeStatus.ResolvedRefundToBuyer or DisputeStatus.ResolvedPartialRefund)
                return new OperationResult(false, "Bu itiraz zaten sonuçlandırılmış.");

            var order = dispute.CampaignOrder;
            var now = DateTime.UtcNow;

            if (resolution == DisputeStatus.ResolvedReleaseToSeller)
            {
                order.Status = OrderStatus.Completed;
                order.CompletedAtUtc = now;
                order.UpdatedAtUtc = now;

                if (order.CashbackTransaction is { Status: CashbackStatus.Pending } cb)
                {
                    cb.Status = CashbackStatus.Completed;
                    cb.CompletedAtUtc = now;
                }

                var held = order.Payments.FirstOrDefault(p => p.Status == PaymentStatus.PaidAndHeld);
                if (held is not null)
                    held.Status = PaymentStatus.ReleasePending;

                dispute.Status = DisputeStatus.ResolvedReleaseToSeller;
            }
            else if (resolution == DisputeStatus.ResolvedRefundToBuyer)
            {
                var refunded = await IssueFullRefundInternalAsync(order, adminUserId, $"İtiraz kararı (Tam İade): {effectiveReason}", now);
                dispute.Status = DisputeStatus.ResolvedRefundToBuyer;
                dispute.RefundAmount = refunded;
            }
            else if (resolution == DisputeStatus.ResolvedPartialRefund)
            {
                if (!partialRefundAmount.HasValue || partialRefundAmount.Value <= 0m)
                    return new OperationResult(false, "Kısmi iade tutarı sıfırdan büyük olmalıdır.");

                var requested = CurrencyHelper.RoundMoney(partialRefundAmount.Value);
                if (order.CashbackTransaction is { Status: CashbackStatus.Pending } cb)
                {
                    cb.Status = CashbackStatus.Completed;
                    cb.CompletedAtUtc = now;
                }

                var completedCashback = order.CashbackTransaction?.Status == CashbackStatus.Completed ? order.CashbackTransaction.Amount : 0m;
                var prevRefunds = order.RefundTransactions.Where(r => r.Status == PaymentStatus.Refunded).Sum(r => r.Amount);
                var maxAllowed = Math.Max(0m, CurrencyHelper.RoundMoney(order.InitialAmountPaid - completedCashback - prevRefunds));

                if (requested > maxAllowed)
                    return new OperationResult(false, $"Kısmi iade tutarı izin verilen üst sınırı ({CurrencyHelper.FormatTry(maxAllowed)}) aşamaz.");

                _db.RefundTransactions.Add(new RefundTransaction
                {
                    CampaignOrderId = order.Id,
                    Amount = requested,
                    Reason = $"İtiraz kararı (Kısmi İade): {effectiveReason}",
                    InitiatedByUserId = adminUserId,
                    Status = PaymentStatus.Refunded,
                    CreatedAtUtc = now,
                    CompletedAtUtc = now
                });

                order.Status = OrderStatus.Completed;
                order.CompletedAtUtc = now;
                order.UpdatedAtUtc = now;

                var held = order.Payments.FirstOrDefault(p => p.Status == PaymentStatus.PaidAndHeld);
                if (held is not null)
                    held.Status = PaymentStatus.ReleasePending;

                dispute.Status = DisputeStatus.ResolvedPartialRefund;
                dispute.RefundAmount = requested;
            }
            else
            {
                return new OperationResult(false, "Geçersiz itiraz çözüm seçeneği.");
            }

            dispute.ResolutionNote = trimmedReason;
            dispute.ResolvedByUserId = adminUserId;
            dispute.ResolvedAtUtc = now;

            _db.Notifications.Add(new Notification
            {
                UserId = order.BusinessProfile.UserId,
                Type = NotificationType.DisputeUpdated,
                Title = "İtirazınız Sonuçlandı",
                Message = $"#{order.Id} numaralı siparişinize ait itiraz '{dispute.Status.ToTurkishLabel()}' kararı ile sonuçlandı.",
                TargetUrl = "/Buyer",
                CreatedAtUtc = now
            });

            _db.Notifications.Add(new Notification
            {
                UserId = order.Campaign.SellerBusinessProfile.UserId,
                Type = NotificationType.DisputeUpdated,
                Title = "İtiraz Kararı Verildi",
                Message = $"#{order.Id} numaralı siparişe ait itiraz '{dispute.Status.ToTurkishLabel()}' kararı ile sonuçlandı.",
                TargetUrl = "/Seller/Orders",
                CreatedAtUtc = now
            });

            await _db.SaveChangesAsync(ct);
            await _audit.LogAsync(adminUserId, adminEmail, "Dispute", dispute.Id.ToString(), $"Resolve:{dispute.Status}", trimmedReason, dispute.RefundAmount.HasValue ? $"Refund: {CurrencyHelper.FormatTry(dispute.RefundAmount.Value)}" : null);
            await tx.CommitAsync(ct);

            return new OperationResult(true, "İtiraz kararı kaydedildi.");
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    private Task<decimal> IssueFullRefundInternalAsync(CampaignOrder order, string actorUserId, string reason, DateTime now)
    {
        // Cancel pending cashback before calculating full refund
        if (order.CashbackTransaction is { Status: CashbackStatus.Pending } cb)
        {
            cb.Status = CashbackStatus.Cancelled;
            cb.CancelledAtUtc = now;
            cb.Note = "Tam iade / iptal nedeniyle cashback iptal edildi.";
        }

        var completedCashback = order.CashbackTransaction?.Status == CashbackStatus.Completed ? order.CashbackTransaction.Amount : 0m;
        var prevRefunds = order.RefundTransactions.Where(r => r.Status == PaymentStatus.Refunded).Sum(r => r.Amount);
        var refundAmount = Math.Max(0m, CurrencyHelper.RoundMoney(order.InitialAmountPaid - completedCashback - prevRefunds));

        if (refundAmount > 0m)
        {
            _db.RefundTransactions.Add(new RefundTransaction
            {
                CampaignOrderId = order.Id,
                Amount = refundAmount,
                Reason = reason,
                InitiatedByUserId = actorUserId,
                Status = PaymentStatus.Refunded,
                CreatedAtUtc = now,
                CompletedAtUtc = now
            });
        }

        order.Status = OrderStatus.Cancelled;
        order.CancelledAtUtc = now;
        order.CancellationReason = reason;
        order.UpdatedAtUtc = now;

        var held = order.Payments.FirstOrDefault(p => p.Status is PaymentStatus.PaidAndHeld or PaymentStatus.ReleasePending or PaymentStatus.RefundPending);
        if (held is not null)
        {
            held.Status = PaymentStatus.Refunded;
            held.RefundedAtUtc = now;
        }

        return Task.FromResult(refundAmount);
    }
}
