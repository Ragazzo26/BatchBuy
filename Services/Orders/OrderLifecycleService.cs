using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Services;

/// <summary>
/// Manages seller-side order lifecycle transitions (Processing, Packed, Shipped),
/// status history recording, and buyer notifications.
/// </summary>
public class OrderLifecycleService
{
    private readonly ApplicationDbContext _db;

    public OrderLifecycleService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<(bool Found, bool Succeeded, string? Message)> MarkOrderProcessingAsync(
        int sellerBusinessProfileId,
        string sellerUserId,
        int orderId)
    {
        var order = await _db.CampaignOrders
            .Include(o => o.Campaign)
            .Include(o => o.BusinessProfile)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.Campaign.SellerBusinessProfileId == sellerBusinessProfileId);

        if (order is null) return (false, false, null);
        if (order.Status != OrderStatus.Paid)
            return (true, false, "Yalnızca 'Sipariş Alındı' durumundaki siparişler hazırlanmaya alınabilir.");

        var now = DateTime.UtcNow;
        var prev = order.Status;
        order.Status = OrderStatus.Processing;
        order.ProcessingAtUtc = now;
        order.UpdatedAtUtc = now;

        _db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            CampaignOrderId = order.Id,
            PreviousStatus = prev,
            NewStatus = OrderStatus.Processing,
            ChangedByUserId = sellerUserId,
            ActorRole = "Seller",
            Note = "Satıcı sipariş hazırlığına başladı.",
            CreatedAtUtc = now
        });

        _db.Notifications.Add(new Notification
        {
            UserId = order.BusinessProfile.UserId,
            Type = NotificationType.OrderShipped,
            Title = "Siparişiniz Hazırlanıyor",
            Message = $"#{order.Id} numaralı siparişiniz satıcı tarafından hazırlanmaya başlandı.",
            TargetUrl = $"/Buyer/OrderDetails/{order.Id}",
            CreatedAtUtc = now
        });

        await _db.SaveChangesAsync();
        return (true, true, $"#{order.Id} numaralı sipariş hazırlanıyor durumuna alındı.");
    }

    public async Task<(bool Found, bool Succeeded, string? Message)> MarkOrderPackedAsync(
        int sellerBusinessProfileId,
        string sellerUserId,
        int orderId)
    {
        var order = await _db.CampaignOrders
            .Include(o => o.Campaign)
            .Include(o => o.BusinessProfile)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.Campaign.SellerBusinessProfileId == sellerBusinessProfileId);

        if (order is null) return (false, false, null);
        if (order.Campaign.Status != CampaignStatus.Settled)
            return (true, false, "Paketleme yalnızca sonuçlanmış kampanyalarda yapılabilir.");
        if (order.Status != OrderStatus.Processing)
            return (true, false, "Paketleme için sipariş önce 'Hazırlanıyor' aşamasında olmalıdır.");

        var now = DateTime.UtcNow;
        var prev = order.Status;
        order.Status = OrderStatus.Packed;
        order.PackedAtUtc = now;
        order.UpdatedAtUtc = now;

        _db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            CampaignOrderId = order.Id,
            PreviousStatus = prev,
            NewStatus = OrderStatus.Packed,
            ChangedByUserId = sellerUserId,
            ActorRole = "Seller",
            Note = "Sipariş paketlendi, kargoya verilmeye hazır.",
            CreatedAtUtc = now
        });

        _db.Notifications.Add(new Notification
        {
            UserId = order.BusinessProfile.UserId,
            Type = NotificationType.OrderShipped,
            Title = "Siparişiniz Paketlendi",
            Message = $"#{order.Id} numaralı siparişiniz paketlendi ve kargoya verilmek üzere hazır.",
            TargetUrl = $"/Buyer/OrderDetails/{order.Id}",
            CreatedAtUtc = now
        });

        await _db.SaveChangesAsync();
        return (true, true, $"#{order.Id} numaralı sipariş paketlendi olarak işaretlendi.");
    }

    public async Task<(bool Found, bool Succeeded, string? Message)> ShipOrderAsync(
        int sellerBusinessProfileId,
        string sellerUserId,
        int orderId,
        string? carrierName,
        string? trackingNumber,
        DateTime? shippedDate,
        string? notes)
    {
        var order = await _db.CampaignOrders
            .Include(o => o.Campaign)
            .Include(o => o.BusinessProfile)
            .Include(o => o.Shipment)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.Campaign.SellerBusinessProfileId == sellerBusinessProfileId);

        if (order is null) return (false, false, null);
        if (order.Status is not (OrderStatus.Processing or OrderStatus.Packed))
            return (true, false, "Kargoya verilmeden önce sipariş 'Hazırlanıyor' aşamasında olmalıdır.");

        var now = DateTime.UtcNow;
        var shippedUtc = shippedDate.HasValue
            ? TurkeyTimeHelper.IstanbulToUtc(shippedDate.Value)
            : now;

        var safeCarrier = string.IsNullOrWhiteSpace(carrierName) ? "İç Teslimat" : carrierName.Trim();
        var safeTracking = string.IsNullOrWhiteSpace(trackingNumber) ? $"BB-{order.Id:D6}" : trackingNumber.Trim();

        if (order.Shipment is null)
        {
            _db.Shipments.Add(new Shipment
            {
                CampaignOrderId = order.Id,
                CarrierName = safeCarrier,
                TrackingNumber = safeTracking,
                ShippedAtUtc = shippedUtc,
                Notes = notes?.Trim()
            });
        }
        else
        {
            order.Shipment.CarrierName = safeCarrier;
            order.Shipment.TrackingNumber = safeTracking;
            order.Shipment.ShippedAtUtc = shippedUtc;
            order.Shipment.Notes = notes?.Trim();
            order.Shipment.UpdatedAtUtc = now;
        }

        var prev = order.Status;
        order.Status = OrderStatus.Shipped;
        order.ShippedAtUtc = shippedUtc;
        order.UpdatedAtUtc = now;

        _db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            CampaignOrderId = order.Id,
            PreviousStatus = prev,
            NewStatus = OrderStatus.Shipped,
            ChangedByUserId = sellerUserId,
            ActorRole = "Seller",
            Note = string.IsNullOrWhiteSpace(notes) ? "Sipariş kargoya verildi." : notes.Trim(),
            CreatedAtUtc = now
        });

        _db.Notifications.Add(new Notification
        {
            UserId = order.BusinessProfile.UserId,
            Type = NotificationType.OrderShipped,
            Title = "Siparişiniz Kargoya Verildi",
            Message = $"#{order.Id} numaralı siparişiniz kargoya verildi.",
            TargetUrl = $"/Buyer/OrderDetails/{order.Id}",
            CreatedAtUtc = now
        });

        await _db.SaveChangesAsync();
        return (true, true, $"#{order.Id} numaralı sipariş kargoya verildi.");
    }
}
