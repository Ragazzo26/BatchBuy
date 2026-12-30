using BatchBuy.Enums;

namespace BatchBuy.Models;

public class BusinessProfile
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public string CompanyName { get; set; } = string.Empty;
    public string BusinessType { get; set; } = string.Empty;
    public string ContactPersonName { get; set; } = string.Empty;
    public string BusinessEmail { get; set; } = string.Empty;
    public string BusinessPhone { get; set; } = string.Empty;
    public string MainAddress { get; set; } = string.Empty;
    public string? TaxNumber { get; set; } // Optional legacy column (no longer requested during onboarding)
    public string? IntendedProductGroups { get; set; } // Free-text product groups for Seller onboarding

    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Pending;
    public string? VerificationReviewNote { get; set; }
    public string? VerificationReviewedByUserId { get; set; }
    public DateTime? VerificationReviewedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<BusinessAddress> Addresses { get; set; } = new List<BusinessAddress>();
    public ICollection<VerificationDocument> VerificationDocuments { get; set; } = new List<VerificationDocument>();
    public ICollection<SellerApplication> SellerApplications { get; set; } = new List<SellerApplication>();
    public ICollection<Product> Products { get; set; } = new List<Product>();
    public ICollection<Campaign> Campaigns { get; set; } = new List<Campaign>();
    public ICollection<CampaignOrder> Orders { get; set; } = new List<CampaignOrder>();
    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
}
