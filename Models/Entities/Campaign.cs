using System.ComponentModel.DataAnnotations;
using BatchBuy.Enums;

namespace BatchBuy.Models;

public class Campaign
{
    [Key]
    public int Id { get; set; }
    public int SellerBusinessProfileId { get; set; }
    public BusinessProfile SellerBusinessProfile { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int MeasurementUnitId { get; set; }
    public MeasurementUnit MeasurementUnit { get; set; } = null!;

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;
    [Required, StringLength(3000)]
    public string Description { get; set; } = string.Empty;

    public decimal CampaignUnitPrice { get; set; }
    public int AvailableStock { get; set; }
    public int TotalPaidQuantity { get; set; }
    public int MinPurchaseQuantity { get; set; }
    public decimal BaseDiscount { get; set; }

    public int? MaxBuyers { get; set; }
    public BuyerCapMode? BuyerCapMode { get; set; }

    public DateTime StartTimeUtc { get; set; }
    public int DurationDays { get; set; } = 3; // 3-7 whole days
    public int FinalWindowMinutes { get; set; } = 60; // 30 or 60 minutes

    public CampaignStatus Status { get; set; } = CampaignStatus.Draft;
    public bool IsFeatured { get; set; }

    public DateTime? PublishedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
    public DateTime? SettledAtUtc { get; set; }
    public decimal? FinalDiscountPercentage { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancellationReason { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<CampaignDiscountTier> DiscountTiers { get; set; } = new List<CampaignDiscountTier>();
    public ICollection<CampaignOrder> Orders { get; set; } = new List<CampaignOrder>();
    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

    // Computed helpers (not mapped)
    public DateTime Day2StartUtc => StartTimeUtc.AddHours(24);
    public DateTime BookingExpiryUtc => StartTimeUtc.AddHours(48);
    public DateTime EndTimeUtc => StartTimeUtc.AddDays(DurationDays);
    public DateTime FinalWindowStartUtc => EndTimeUtc.AddMinutes(-FinalWindowMinutes);
    public int StockRemaining => Math.Max(0, AvailableStock - TotalPaidQuantity);
}
