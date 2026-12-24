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

public class BusinessAddress
{
    public int Id { get; set; }
    public int BusinessProfileId { get; set; }
    public BusinessProfile BusinessProfile { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string? RecipientName { get; set; }
    public string? RecipientPhone { get; set; }
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string? Neighborhood { get; set; }
    public string StreetLine { get; set; } = string.Empty; // Reused for Cadde / Sokak
    public string? BuildingNumber { get; set; }
    public string? ApartmentOrOfficeNo { get; set; }
    public string PostalCode { get; set; } = string.Empty;
    public string? FullAddress { get; set; } // Optional additional delivery details (not a duplicate of structured fields)
    public string? Directions { get; set; }
    public string NormalizedKey { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class VerificationDocument
{
    public int Id { get; set; }
    public int BusinessProfileId { get; set; }
    public BusinessProfile BusinessProfile { get; set; } = null!;

    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string? Description { get; set; }
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
}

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
