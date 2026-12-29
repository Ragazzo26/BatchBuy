using System.ComponentModel.DataAnnotations;
using BatchBuy.Enums;

namespace BatchBuy.Models;

public class Campaign
{
    [Key]
    public int Id { get; set; }
    public int SellerBusinessProfileId { get; set; }
    public BusinessProfile SellerBusinessProfile { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int MeasurementUnitId { get; set; }
    public MeasurementUnit MeasurementUnit { get; set; } = null!;

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;
    [Required, StringLength(3000)]
    public string Description { get; set; } = string.Empty;

    public decimal CampaignUnitPrice { get; set; }
    public int AvailableStock { get; set; }
    public int TotalPaidQuantity { get; set; }
    public int MinPurchaseQuantity { get; set; }
    public decimal BaseDiscount { get; set; }

    public int? MaxBuyers { get; set; }
    public BuyerCapMode? BuyerCapMode { get; set; }

    public DateTime StartTimeUtc { get; set; }
    public int DurationDays { get; set; } = 3; // 3-7 whole days
    public int FinalWindowMinutes { get; set; } = 60; // 30 or 60 minutes

    public CampaignStatus Status { get; set; } = CampaignStatus.Draft;
    public bool IsFeatured { get; set; }

    public DateTime? PublishedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
    public DateTime? SettledAtUtc { get; set; }
    public decimal? FinalDiscountPercentage { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancellationReason { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<CampaignDiscountTier> DiscountTiers { get; set; } = new List<CampaignDiscountTier>();
    public ICollection<CampaignOrder> Orders { get; set; } = new List<CampaignOrder>();
    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

    // Computed helpers (not mapped)
    public DateTime Day2StartUtc => StartTimeUtc.AddHours(24);
    public DateTime BookingExpiryUtc => StartTimeUtc.AddHours(48);
    public DateTime EndTimeUtc => StartTimeUtc.AddDays(DurationDays);
    public DateTime FinalWindowStartUtc => EndTimeUtc.AddMinutes(-FinalWindowMinutes);
    public int StockRemaining => Math.Max(0, AvailableStock - TotalPaidQuantity);
}

public class CampaignDiscountTier
{
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public Campaign Campaign { get; set; } = null!;

    public int RequiredVolume { get; set; }
    public decimal DiscountPercentage { get; set; }
}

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

public class OrderStatusHistory
{
    [Key]
    public int Id { get; set; }
    public int CampaignOrderId { get; set; }
    public CampaignOrder CampaignOrder { get; set; } = null!;

    public OrderStatus? PreviousStatus { get; set; }
    public OrderStatus NewStatus { get; set; }
    [Required, StringLength(450)]
    public string ChangedByUserId { get; set; } = string.Empty;
    [Required, StringLength(40)]
    public string ActorRole { get; set; } = string.Empty;
    [StringLength(500)]
    public string? Note { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class CartItem
{
    public int Id { get; set; }
    public int BusinessProfileId { get; set; }
    public BusinessProfile BusinessProfile { get; set; } = null!;

    public int CampaignId { get; set; }
    public Campaign Campaign { get; set; } = null!;

    public int DeliveryAddressId { get; set; }
    public BusinessAddress DeliveryAddress { get; set; } = null!;

    public int Quantity { get; set; }
    public bool PayImmediately { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}
