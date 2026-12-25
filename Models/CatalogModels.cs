using System.ComponentModel.DataAnnotations;

namespace BatchBuy.Models;

public class ProductCategory
{
    [Key]
    public int Id { get; set; }
    public int? ParentCategoryId { get; set; }
    public ProductCategory? ParentCategory { get; set; }
    public ICollection<ProductCategory> SubCategories { get; set; } = new List<ProductCategory>();

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;
    [Required, StringLength(140)]
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string IconClass { get; set; } = "bi-box-seam";
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public class MeasurementUnit
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<Product> Products { get; set; } = new List<Product>();
    public ICollection<Campaign> Campaigns { get; set; } = new List<Campaign>();
}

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

public class ProductImage
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public string StoredFileName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public int SortOrder { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
}
