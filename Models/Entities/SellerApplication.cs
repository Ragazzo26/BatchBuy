using BatchBuy.Enums;

namespace BatchBuy.Models;

public class SellerApplication
{
    public int Id { get; set; }
    public int BusinessProfileId { get; set; }
    public BusinessProfile BusinessProfile { get; set; } = null!;

    public string? ApplicationNote { get; set; }
    public SellerApplicationStatus Status { get; set; } = SellerApplicationStatus.Pending;
    public string? ReviewNote { get; set; }
    public string? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
