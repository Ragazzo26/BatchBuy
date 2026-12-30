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
