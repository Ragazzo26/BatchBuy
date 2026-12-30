using BatchBuy.Enums;

namespace BatchBuy.Models;

public class CampaignOrder
{
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public Campaign Campaign { get; set; } = null!;

    public int BusinessProfileId { get; set; }
    public BusinessProfile BusinessProfile { get; set; } = null!;

    public int DeliveryAddressId { get; set; }
    public BusinessAddress DeliveryAddress { get; set; } = null!;
    public string DeliveryAddressSnapshot { get; set; } = string.Empty;
    public string NormalizedDeliveryAddressKey { get; set; } = string.Empty;

    public int Quantity { get; set; }
    public decimal UnitPriceSnapshot { get; set; }
    public decimal BaseDiscountSnapshot { get; set; }
    public decimal InitialAmountExpected { get; set; }
    public decimal InitialAmountPaid { get; set; }
    public decimal? FinalDiscountPercentage { get; set; }
    public decimal? AmountAtFinalDiscount { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Reserved;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public DateTime? ProcessingAtUtc { get; set; }
    public DateTime? PackedAtUtc { get; set; }
    public DateTime? ShippedAtUtc { get; set; }
    public DateTime? DeliveredAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime? ExpiredAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancellationReason { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public CashbackTransaction? CashbackTransaction { get; set; }
    public ICollection<RefundTransaction> RefundTransactions { get; set; } = new List<RefundTransaction>();
    public Shipment? Shipment { get; set; }
    public Invoice? Invoice { get; set; }
    public Dispute? Dispute { get; set; }
    public ICollection<OrderStatusHistory> StatusHistory { get; set; } = new List<OrderStatusHistory>();
}
