namespace BatchBuy.Models;

public class StoreFollow
{
    public int Id { get; set; }
    public string FollowerUserId { get; set; } = string.Empty;
    public ApplicationUser FollowerUser { get; set; } = null!;

    public int SellerBusinessProfileId { get; set; }
    public BusinessProfile SellerBusinessProfile { get; set; } = null!;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
