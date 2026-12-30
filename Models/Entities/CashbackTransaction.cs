using BatchBuy.Enums;

namespace BatchBuy.Models;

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
