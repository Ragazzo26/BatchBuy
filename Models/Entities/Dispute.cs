using BatchBuy.Enums;

namespace BatchBuy.Models;

public class Dispute
{
    public int Id { get; set; }
    public int CampaignOrderId { get; set; }
    public CampaignOrder CampaignOrder { get; set; } = null!;

    public string OpenedByUserId { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DisputeStatus Status { get; set; } = DisputeStatus.Open;

    public string? ResolutionNote { get; set; }
    public decimal? RefundAmount { get; set; }
    public string? ResolvedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAtUtc { get; set; }

    public DisputeResponse? SellerResponse { get; set; }
    public ICollection<DisputeAttachment> Attachments { get; set; } = new List<DisputeAttachment>();
}
