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
