using BatchBuy.Models;

namespace BatchBuy.ViewModels;

public class StoreCategoryCountViewModel
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public int ProductCount { get; set; }
}

public class StoreDetailsViewModel
{
    public BusinessProfile Seller { get; set; } = null!;
    public string? AvatarUrl { get; set; }
    public bool IsOwner { get; set; }
    public bool IsFollowing { get; set; }
    public bool IsAuthenticated { get; set; }
    public bool IsVerifiedSeller { get; set; }

    public string ActiveTab { get; set; } = "anasayfa";
    public int? CategoryId { get; set; }
    public string Search { get; set; } = string.Empty;
    public string Sort { get; set; } = "newest";

    // Real DB-computed statistics
    public int TotalActiveProducts { get; set; }
    public int FollowerCount { get; set; }
    public int FollowingCount { get; set; }
    public int? ChatResponseRatePercent { get; set; }
    public int ActiveCampaignCount { get; set; }
    public DateTime JoinedAtUtc { get; set; }

    public List<StoreCategoryCountViewModel> Categories { get; set; } = new();
    public List<CampaignCardViewModel> FeaturedCampaigns { get; set; } = new();
    public List<CampaignCardViewModel> ActiveCampaigns { get; set; } = new();
    public List<CampaignCardViewModel> PopularCampaigns { get; set; } = new();
    public List<CampaignCardViewModel> AllProducts { get; set; } = new();
    public List<CampaignCardViewModel> NewestProducts { get; set; } = new();
}
