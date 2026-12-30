using System.ComponentModel.DataAnnotations;

namespace BatchBuy.Models;

public class Product
{
    [Key]
    public int Id { get; set; }
    public int SellerBusinessProfileId { get; set; }
    public BusinessProfile SellerBusinessProfile { get; set; } = null!;

    public int CategoryId { get; set; }
    public ProductCategory Category { get; set; } = null!;

    public int MeasurementUnitId { get; set; }
    public MeasurementUnit MeasurementUnit { get; set; } = null!;

    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;
    [StringLength(100)]
    public string? Brand { get; set; }
    [StringLength(80)]
    public string? Sku { get; set; }
    [Required, StringLength(2000)]
    public string Description { get; set; } = string.Empty;
    public decimal ReferenceUnitPrice { get; set; }
    public bool IsActive { get; set; } = true;
    public string? DeactivationReason { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
    public ICollection<Campaign> Campaigns { get; set; } = new List<Campaign>();
}
