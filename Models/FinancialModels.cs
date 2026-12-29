using BatchBuy.Enums;

namespace BatchBuy.Models;

public class Payment
{
    public int Id { get; set; }
    public int CampaignOrderId { get; set; }
    public CampaignOrder CampaignOrder { get; set; } = null!;

    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public string SimulationReference { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
    public decimal? ReleasedAmount { get; set; }

    public DateTime AttemptedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAtUtc { get; set; }
    public DateTime? ReleasedAtUtc { get; set; }
    public string? ReleasedByUserId { get; set; }
    public DateTime? RefundedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

public class CashbackTransaction
{
    public int Id { get; set; }
    public int CampaignOrderId { get; set; }
    public CampaignOrder CampaignOrder { get; set; } = null!;

    public decimal Amount { get; set; }
    public decimal AppliedFinalDiscount { get; set; }
    public CashbackStatus Status { get; set; } = CashbackStatus.NotApplicable;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? Note { get; set; }
}

public class RefundTransaction
{
    public int Id { get; set; }
    public int CampaignOrderId { get; set; }
    public CampaignOrder CampaignOrder { get; set; } = null!;

    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string InitiatedByUserId { get; set; } = string.Empty;
    public PaymentStatus Status { get; set; } = PaymentStatus.Refunded;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
}

public class Shipment
{
    public int Id { get; set; }
    public int CampaignOrderId { get; set; }
    public CampaignOrder CampaignOrder { get; set; } = null!;

    public string CarrierName { get; set; } = string.Empty;
    public string TrackingNumber { get; set; } = string.Empty;
    public DateTime ShippedAtUtc { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}

public class Invoice
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public int CampaignOrderId { get; set; }
    public CampaignOrder CampaignOrder { get; set; } = null!;

    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;

    // Immutable Buyer snapshot
    public string BuyerCompanyName { get; set; } = string.Empty;
    public string BuyerEmail { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;
    public string DeliveryAddressSnapshot { get; set; } = string.Empty;

    // Immutable Seller snapshot
    public string SellerCompanyName { get; set; } = string.Empty;
    public string SellerEmail { get; set; } = string.Empty;
    public string SellerPhone { get; set; } = string.Empty;

    // Immutable Product / Campaign snapshot
    public string CampaignTitle { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string? ProductImageUrl { get; set; }
    public string UnitSymbol { get; set; } = string.Empty;

    // Immutable Pricing snapshot
    public int Quantity { get; set; }
    public decimal OriginalUnitPrice { get; set; }
    public decimal AppliedDiscountPercentage { get; set; }
    public decimal FinalUnitPrice { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TotalAmount { get; set; }

    public string PaymentStatusSnapshot { get; set; } = string.Empty;
    public string OrderStatusSnapshot { get; set; } = string.Empty;
}
