namespace BatchBuy.Models;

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
