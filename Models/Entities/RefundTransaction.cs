using BatchBuy.Enums;

namespace BatchBuy.Models;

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
