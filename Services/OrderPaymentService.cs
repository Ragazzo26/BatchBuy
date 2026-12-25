using System.Data;
using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Services;

public record OperationResult(bool Success, string Message, int? EntityId = null);

public class OrderPaymentService
{
    private readonly ApplicationDbContext _db;
    private readonly DiscountService _discountService;
    private readonly CampaignLifecycleService _lifecycleService;

    public OrderPaymentService(
        ApplicationDbContext db,
        DiscountService discountService,
        CampaignLifecycleService lifecycleService)
    {
        _db = db;
        _discountService = discountService;
        _lifecycleService = lifecycleService;
    }

    public async Task<(bool Allowed, string? Reason)> CheckBuyerCapAsync(
        Campaign campaign,
        int businessProfileId,
        string normalizedAddressKey,
        CancellationToken ct = default)
    {
        if (!campaign.MaxBuyers.HasValue || !campaign.BuyerCapMode.HasValue)
            return (true, null);

        var paidOrders = await _db.CampaignOrders
            .Where(o => o.CampaignId == campaign.Id
                        && (o.Status == OrderStatus.Paid
                            || o.Status == OrderStatus.Processing
                            || o.Status == OrderStatus.Shipped
                            || o.Status == OrderStatus.Delivered
                            || o.Status == OrderStatus.Completed
                            || o.Status == OrderStatus.Disputed))
            .Select(o => new { o.BusinessProfileId, o.NormalizedDeliveryAddressKey })
            .ToListAsync(ct);

        if (campaign.BuyerCapMode == BuyerCapMode.ByBusinessId)
        {
            var distinct = paidOrders.Select(x => x.BusinessProfileId).Distinct().ToHashSet();
            if (distinct.Contains(businessProfileId))
                return (true, null);
            if (distinct.Count >= campaign.MaxBuyers.Value)
                return (false, "Bu kampanya için maksimum alıcı işletme sayısına ulaşıldı.");
        }
        else
        {
            var distinct = paidOrders.Select(x => x.NormalizedDeliveryAddressKey).Distinct(StringComparer.Ordinal).ToHashSet(StringComparer.Ordinal);
            if (distinct.Contains(normalizedAddressKey))
                return (true, null);
            if (distinct.Count >= campaign.MaxBuyers.Value)
                return (false, "Bu kampanya için maksimum teslimat adresi sayısına ulaşıldı.");
        }

        return (true, null);
    }

    public async Task<OperationResult> CreateUnpaidBookingAsync(
        int campaignId,
        int businessProfileId,
        int deliveryAddressId,
        int quantity,
        CancellationToken ct = default)
    {
        await _lifecycleService.ProcessCampaignAsync(campaignId, null, ct);

        var now = DateTime.UtcNow;
        var business = await _db.BusinessProfiles
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.Id == businessProfileId, ct);

        if (business is null || !business.User.IsActive)
            return new OperationResult(false, "Hesabınız aktif olmadığı için işlem yapılamaz.");

        if (business.VerificationStatus != VerificationStatus.Approved)
            return new OperationResult(false, "Rezervasyon oluşturmak için işletme doğrulamanızın onaylanmış olması gerekir.");

        var address = await _db.BusinessAddresses
            .FirstOrDefaultAsync(a => a.Id == deliveryAddressId && a.BusinessProfileId == businessProfileId && a.IsActive, ct);
        if (address is null)
            return new OperationResult(false, "Geçerli bir teslimat adresi seçiniz.");

        var campaign = await _db.Campaigns
            .Include(c => c.Product)
            .Include(c => c.SellerBusinessProfile)
                .ThenInclude(s => s.User)
            .FirstOrDefaultAsync(c => c.Id == campaignId, ct);

        if (campaign is null || campaign.Status != CampaignStatus.Active)
            return new OperationResult(false, "Kampanya şu anda aktif değil.");

        if (!campaign.Product.IsActive)
            return new OperationResult(false, "Bu ürün yönetici tarafından geçici olarak devre dışı bırakılmıştır.");

        if (!campaign.SellerBusinessProfile.User.IsActive)
            return new OperationResult(false, "Satıcı hesabı askıda olduğu için yeni rezervasyon alınamıyor.");

        if (campaign.SellerBusinessProfileId == businessProfileId)
            return new OperationResult(false, "Kendi kampanyanıza katılamazsınız.");

        var phase = _discountService.GetCampaignPhase(campaign, now);
        if (phase != CampaignPhase.Day1)
            return new OperationResult(false, "Ücretsiz rezervasyon yalnızca kampanyanın 1. gününde oluşturulabilir. Bu aşamada doğrudan ödeme yapmanız gerekir.");

        if (!_discountService.IsValidQuantityIncrement(quantity, campaign.MinPurchaseQuantity))
            return new OperationResult(false, $"Adet en az {campaign.MinPurchaseQuantity} olmalı ve {campaign.MinPurchaseQuantity} katları şeklinde girilmelidir.");

        if (campaign.StockRemaining < campaign.MinPurchaseQuantity)
            return new OperationResult(false, "Stok tükendi.");

        if (quantity > campaign.StockRemaining)
        {
            var maxValid = _discountService.GetMaxValidSinglePurchase(campaign.StockRemaining, campaign.MinPurchaseQuantity);
            return new OperationResult(false, $"Yetersiz stok. Seçilebilecek en fazla geçerli adet: {maxValid}.");
        }

        var hasActiveOrder = await _db.CampaignOrders.AnyAsync(o =>
            o.CampaignId == campaignId &&
            o.BusinessProfileId == businessProfileId &&
            o.Status != OrderStatus.Cancelled &&
            o.Status != OrderStatus.Expired, ct);

        if (hasActiveOrder)
            return new OperationResult(false, "Bu kampanyada zaten aktif bir siparişiniz veya rezervasyonunuz bulunuyor.");

        var capCheck = await CheckBuyerCapAsync(campaign, businessProfileId, address.NormalizedKey, ct);
        if (!capCheck.Allowed)
            return new OperationResult(false, capCheck.Reason!);

        var expectedAmount = CurrencyHelper.CalculateAmount(quantity, campaign.CampaignUnitPrice, campaign.BaseDiscount);
        var order = new CampaignOrder
        {
            CampaignId = campaign.Id,
            BusinessProfileId = businessProfileId,
            DeliveryAddressId = address.Id,
            DeliveryAddressSnapshot = FormatAddressSnapshot(address),
            NormalizedDeliveryAddressKey = address.NormalizedKey,
            Quantity = quantity,
            UnitPriceSnapshot = campaign.CampaignUnitPrice,
            BaseDiscountSnapshot = campaign.BaseDiscount,
            InitialAmountExpected = expectedAmount,
            InitialAmountPaid = 0m,
            Status = OrderStatus.Reserved,
            CreatedAtUtc = now
        };

        _db.CampaignOrders.Add(order);
        await _db.SaveChangesAsync(ct);

        return new OperationResult(true, $"#{order.Id} numaralı rezervasyonunuz oluşturuldu. Rezervasyon stok ayırmaz; 48 saat içinde ödeme yapılmalıdır.", order.Id);
    }

    public async Task<OperationResult> CreateImmediateOrderForPaymentAsync(
        int campaignId,
        int businessProfileId,
        int deliveryAddressId,
        int quantity,
        CancellationToken ct = default)
    {
        await _lifecycleService.ProcessCampaignAsync(campaignId, null, ct);

        var now = DateTime.UtcNow;
        var business = await _db.BusinessProfiles
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.Id == businessProfileId, ct);

        if (business is null || !business.User.IsActive)
            return new OperationResult(false, "Hesabınız aktif olmadığı için işlem yapılamaz.");

        if (business.VerificationStatus != VerificationStatus.Approved)
            return new OperationResult(false, "Sipariş ve ödeme için işletme doğrulamanızın onaylanmış olması gerekir.");

        var address = await _db.BusinessAddresses
            .FirstOrDefaultAsync(a => a.Id == deliveryAddressId && a.BusinessProfileId == businessProfileId && a.IsActive, ct);
        if (address is null)
            return new OperationResult(false, "Geçerli bir teslimat adresi seçiniz.");

        var campaign = await _db.Campaigns
            .Include(c => c.Product)
            .Include(c => c.SellerBusinessProfile)
                .ThenInclude(s => s.User)
            .FirstOrDefaultAsync(c => c.Id == campaignId, ct);

        if (campaign is null || campaign.Status != CampaignStatus.Active)
            return new OperationResult(false, "Kampanya şu anda aktif değil.");

        if (!campaign.Product.IsActive)
            return new OperationResult(false, "Bu ürün yönetici tarafından devre dışı bırakılmıştır.");

        if (!campaign.SellerBusinessProfile.User.IsActive)
            return new OperationResult(false, "Satıcı hesabı askıda olduğu için yeni ödeme alınamıyor.");

        if (campaign.SellerBusinessProfileId == businessProfileId)
            return new OperationResult(false, "Kendi kampanyanıza katılamazsınız.");

        var phase = _discountService.GetCampaignPhase(campaign, now);
        if (phase is CampaignPhase.NotStarted or CampaignPhase.Ended)
            return new OperationResult(false, "Kampanya ödeme penceresi dışında.");

        if (!_discountService.IsValidQuantityIncrement(quantity, campaign.MinPurchaseQuantity))
            return new OperationResult(false, $"Adet en az {campaign.MinPurchaseQuantity} olmalı ve {campaign.MinPurchaseQuantity} katları şeklinde girilmelidir.");

        if (campaign.StockRemaining < campaign.MinPurchaseQuantity)
            return new OperationResult(false, "Stok tükendi.");

        if (quantity > campaign.StockRemaining)
        {
            var maxValid = _discountService.GetMaxValidSinglePurchase(campaign.StockRemaining, campaign.MinPurchaseQuantity);
            return new OperationResult(false, $"Yetersiz stok. Seçilebilecek en fazla geçerli adet: {maxValid}.");
        }

        var existingOrder = await _db.CampaignOrders.FirstOrDefaultAsync(o =>
            o.CampaignId == campaignId &&
            o.BusinessProfileId == businessProfileId &&
            o.Status != OrderStatus.Cancelled &&
            o.Status != OrderStatus.Expired, ct);

        if (existingOrder is not null)
        {
            if (existingOrder.Status is OrderStatus.Reserved or OrderStatus.AwaitingPayment)
                return new OperationResult(true, "Mevcut rezervasyonunuz ödeme ekranına yönlendiriliyor.", existingOrder.Id);
            return new OperationResult(false, "Bu kampanyada zaten ödenmiş bir siparişiniz bulunuyor.");
        }

        var capCheck = await CheckBuyerCapAsync(campaign, businessProfileId, address.NormalizedKey, ct);
        if (!capCheck.Allowed)
            return new OperationResult(false, capCheck.Reason!);

        var expectedAmount = CurrencyHelper.CalculateAmount(quantity, campaign.CampaignUnitPrice, campaign.BaseDiscount);
        var order = new CampaignOrder
        {
            CampaignId = campaign.Id,
            BusinessProfileId = businessProfileId,
            DeliveryAddressId = address.Id,
            DeliveryAddressSnapshot = FormatAddressSnapshot(address),
            NormalizedDeliveryAddressKey = address.NormalizedKey,
            Quantity = quantity,
            UnitPriceSnapshot = campaign.CampaignUnitPrice,
            BaseDiscountSnapshot = campaign.BaseDiscount,
            InitialAmountExpected = expectedAmount,
            InitialAmountPaid = 0m,
            Status = OrderStatus.AwaitingPayment,
            CreatedAtUtc = now
        };

        _db.CampaignOrders.Add(order);
        await _db.SaveChangesAsync(ct);

        return new OperationResult(true, "Sipariş ödeme için hazır.", order.Id);
    }

    public async Task<OperationResult> UpdateUnpaidBookingQuantityAsync(int orderId, int businessProfileId, int newQuantity, CancellationToken ct = default)
    {
        var order = await _db.CampaignOrders
            .Include(o => o.Campaign)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.BusinessProfileId == businessProfileId, ct);

        if (order is null)
            return new OperationResult(false, "Sipariş bulunamadı.");

        if (order.Status is not (OrderStatus.Reserved or OrderStatus.AwaitingPayment))
            return new OperationResult(false, "Yalnızca ödenmemiş rezervasyonların adedi güncellenebilir.");

        await _lifecycleService.ProcessCampaignAsync(order.CampaignId, null, ct);
        await _db.Entry(order).ReloadAsync(ct);
        await _db.Entry(order.Campaign).ReloadAsync(ct);

        if (order.Campaign.Status != CampaignStatus.Active)
            return new OperationResult(false, "Kampanya aktif değil.");

        var phase = _discountService.GetCampaignPhase(order.Campaign, DateTime.UtcNow);
        if (!_discountService.IsValidQuantityIncrement(newQuantity, order.Campaign.MinPurchaseQuantity))
            return new OperationResult(false, $"Adet en az {order.Campaign.MinPurchaseQuantity} olmalı ve {order.Campaign.MinPurchaseQuantity} katları olmalıdır.");

        var maxValid = _discountService.GetMaxValidSinglePurchase(order.Campaign.StockRemaining, order.Campaign.MinPurchaseQuantity);
        if (newQuantity > maxValid)
            return new OperationResult(false, $"Mevcut stok için en fazla {maxValid} adet seçilebilir.");

        if (phase == CampaignPhase.Day1)
        {
            order.Quantity = newQuantity;
        }
        else if (phase == CampaignPhase.Day2)
        {
            // Shortage exception only!
            if (order.Campaign.StockRemaining >= order.Quantity)
                return new OperationResult(false, "2. günde normal adet değişikliği yapılamaz. Yalnızca kalan stok rezervasyonunuzdan az ise azaltma yapılabilir.");

            if (newQuantity != maxValid)
                return new OperationResult(false, $"Stok yetersizliği istisnası kapsamında adet yalnızca geçerli en yüksek miktar olan {maxValid} değerine düşürülebilir.");

            order.Quantity = newQuantity;
        }
        else
        {
            return new OperationResult(false, "Bu aşamada rezervasyon adedi değiştirilemez.");
        }

        order.InitialAmountExpected = CurrencyHelper.CalculateAmount(order.Quantity, order.UnitPriceSnapshot, order.BaseDiscountSnapshot);
        order.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return new OperationResult(true, $"Rezervasyon adediniz {order.Quantity} olarak güncellendi.");
    }

    public async Task<OperationResult> CancelUnpaidBookingAsync(int orderId, int businessProfileId, CancellationToken ct = default)
    {
        var order = await _db.CampaignOrders
            .Include(o => o.Campaign)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.BusinessProfileId == businessProfileId, ct);

        if (order is null)
            return new OperationResult(false, "Sipariş bulunamadı.");

        if (order.Status is not (OrderStatus.Reserved or OrderStatus.AwaitingPayment))
            return new OperationResult(false, "Yalnızca ödenmemiş rezervasyonlar iptal edilebilir.");

        await _lifecycleService.ProcessCampaignAsync(order.CampaignId, null, ct);
        await _db.Entry(order).ReloadAsync(ct);
        await _db.Entry(order.Campaign).ReloadAsync(ct);

        var phase = _discountService.GetCampaignPhase(order.Campaign, DateTime.UtcNow);
        bool shortageBelowMin = order.Campaign.StockRemaining < order.Campaign.MinPurchaseQuantity;

        if (phase != CampaignPhase.Day1 && !shortageBelowMin)
            return new OperationResult(false, "1. gün sonrasında rezervasyon ücretsiz iptal edilemez (stok minimum adedin altına düşmedikçe).");

        order.Status = OrderStatus.Cancelled;
        order.CancelledAtUtc = DateTime.UtcNow;
        order.CancellationReason = shortageBelowMin ? "Stok yetersizliği istisnası ile alıcı iptali." : "Alıcı tarafından 1. günde iptal edildi.";
        order.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return new OperationResult(true, "Rezervasyonunuz iptal edildi.");
    }

    public async Task<OperationResult> SimulatePaymentAsync(int orderId, int businessProfileId, bool succeed, CancellationToken ct = default)
    {
        if (!succeed)
        {
            var unpaid = await _db.CampaignOrders
                .Include(o => o.Campaign)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.BusinessProfileId == businessProfileId, ct);

            if (unpaid is null)
                return new OperationResult(false, "Sipariş bulunamadı.");

            if (unpaid.Status is not (OrderStatus.Reserved or OrderStatus.AwaitingPayment))
                return new OperationResult(false, "Bu sipariş için ödeme denemesi yapılamaz.");

            var serverAmount = CurrencyHelper.CalculateAmount(unpaid.Quantity, unpaid.UnitPriceSnapshot, unpaid.BaseDiscountSnapshot);
            _db.Payments.Add(new Payment
            {
                CampaignOrderId = unpaid.Id,
                Amount = serverAmount,
                Status = PaymentStatus.Failed,
                SimulationReference = $"SIM-FAIL-{Guid.NewGuid():N}"[..20],
                FailureReason = "Test ödemesi: Başarısız ödeme senaryosu seçildi.",
                AttemptedAtUtc = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(ct);
            return new OperationResult(false, "Test ödemesi başarısız olarak kaydedildi. Siparişiniz ödenmemiş durumda bekliyor; tekrar deneyebilirsiniz.");
        }

        // Transaction-safe successful payment confirmation with concurrency retries
        for (int attempt = 0; attempt < 3; attempt++)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
            try
            {
                var order = await _db.CampaignOrders
                    .Include(o => o.BusinessProfile)
                        .ThenInclude(b => b.User)
                    .Include(o => o.Campaign)
                        .ThenInclude(c => c.Product)
                    .Include(o => o.Campaign)
                        .ThenInclude(c => c.SellerBusinessProfile)
                            .ThenInclude(s => s.User)
                    .Include(o => o.Payments)
                    .FirstOrDefaultAsync(o => o.Id == orderId && o.BusinessProfileId == businessProfileId, ct);

                if (order is null)
                    return new OperationResult(false, "Sipariş bulunamadı.");

                if (order.Status is not (OrderStatus.Reserved or OrderStatus.AwaitingPayment))
                    return new OperationResult(false, "Bu sipariş zaten ödenmiş veya ödeme alınamaz durumda.");

                if (!order.BusinessProfile.User.IsActive)
                    return new OperationResult(false, "Hesabınız askıya alındığı için ödeme tamamlanamaz.");

                if (order.BusinessProfile.VerificationStatus != VerificationStatus.Approved)
                    return new OperationResult(false, "Ödeme için işletme doğrulamanızın onaylanmış olması gerekir.");

                var campaign = order.Campaign;
                var now = DateTime.UtcNow;

                if (campaign.Status != CampaignStatus.Active || now < campaign.StartTimeUtc || now >= campaign.EndTimeUtc)
                    return new OperationResult(false, "Kampanya aktif ödeme süresi dışındadır.");

                if (!campaign.Product.IsActive)
                    return new OperationResult(false, "Bu ürün yönetici tarafından devre dışı bırakıldığı için ödeme alınamıyor.");

                if (!campaign.SellerBusinessProfile.User.IsActive)
                    return new OperationResult(false, "Satıcı hesabı askıda olduğu için ödeme alınamıyor.");

                if (order.Status == OrderStatus.Reserved && now >= campaign.BookingExpiryUtc)
                    return new OperationResult(false, "Rezervasyon süresi (48 saat) dolduğu için ödeme alınamaz.");

                if (!_discountService.IsValidQuantityIncrement(order.Quantity, campaign.MinPurchaseQuantity))
                    return new OperationResult(false, "Sipariş adedi minimum alım katlarına uygun değil.");

                if (campaign.StockRemaining < order.Quantity)
                {
                    var maxValid = _discountService.GetMaxValidSinglePurchase(campaign.StockRemaining, campaign.MinPurchaseQuantity);
                    return new OperationResult(false, $"Stok yetersiz. Kalan stok ile alınabilecek en fazla geçerli adet: {maxValid}.");
                }

                var capCheck = await CheckBuyerCapAsync(campaign, businessProfileId, order.NormalizedDeliveryAddressKey, ct);
                if (!capCheck.Allowed)
                    return new OperationResult(false, capCheck.Reason!);

                if (order.Payments.Any(p => p.Status is PaymentStatus.PaidAndHeld or PaymentStatus.ReleasePending or PaymentStatus.ReleasedToSeller))
                    return new OperationResult(false, "Bu sipariş için zaten onaylanmış bir ödeme bulunmaktadır.");

                // Server-side financial calculation
                var amount = CurrencyHelper.CalculateAmount(order.Quantity, campaign.CampaignUnitPrice, campaign.BaseDiscount);

                campaign.TotalPaidQuantity += order.Quantity;
                campaign.UpdatedAtUtc = now;

                order.InitialAmountExpected = amount;
                order.InitialAmountPaid = amount;
                order.Status = OrderStatus.Paid;
                order.PaidAtUtc = now;
                order.UpdatedAtUtc = now;

                _db.Payments.Add(new Payment
                {
                    CampaignOrderId = order.Id,
                    Amount = amount,
                    Status = PaymentStatus.PaidAndHeld,
                    SimulationReference = $"SIM-OK-{Guid.NewGuid():N}"[..18],
                    AttemptedAtUtc = now,
                    PaidAtUtc = now
                });

                _db.Notifications.Add(new Notification
                {
                    UserId = order.BusinessProfile.UserId,
                    Type = NotificationType.PaymentConfirmed,
                    Title = "Ödeme Onaylandı (Test)",
                    Message = $"'{campaign.Title}' kampanyasındaki #{order.Id} siparişiniz için {CurrencyHelper.FormatTry(amount)} tutarındaki test ödemesi kaydedildi.",
                    TargetUrl = "/Buyer",
                    CreatedAtUtc = now
                });

                // Remove matching cart item if present
                var cartItem = await _db.CartItems.FirstOrDefaultAsync(ci => ci.BusinessProfileId == businessProfileId && ci.CampaignId == campaign.Id, ct);
                if (cartItem is not null)
                    _db.CartItems.Remove(cartItem);

                await _db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                return new OperationResult(true, $"Test ödemesi kaydedildi. {CurrencyHelper.FormatTry(amount)} tutarındaki kayıt yönetici kontrolündedir.", order.Id);
            }
            catch (DbUpdateConcurrencyException)
            {
                await tx.RollbackAsync(ct);
                if (attempt == 2)
                    return new OperationResult(false, "Yoğun işlem nedeniyle ödeme doğrulanamadı. Lütfen tekrar deneyiniz.");
            }
            catch
            {
                await tx.RollbackAsync(ct);
                throw;
            }
        }

        return new OperationResult(false, "Ödeme işlemi tamamlanamadı.");
    }

    private static string FormatAddressSnapshot(BusinessAddress address)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(address.Neighborhood)) parts.Add(address.Neighborhood.Trim());
        if (!string.IsNullOrWhiteSpace(address.StreetLine)) parts.Add(address.StreetLine.Trim());
        if (!string.IsNullOrWhiteSpace(address.BuildingNumber)) parts.Add($"No:{address.BuildingNumber.Trim()}");
        if (!string.IsNullOrWhiteSpace(address.ApartmentOrOfficeNo)) parts.Add($"Daire:{address.ApartmentOrOfficeNo.Trim()}");
        parts.Add($"{address.District}/{address.City} ({address.PostalCode})");
        return $"{address.Title}: {string.Join(", ", parts)}";
    }
}
