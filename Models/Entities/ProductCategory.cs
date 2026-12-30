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
