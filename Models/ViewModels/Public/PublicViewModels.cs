using System.ComponentModel.DataAnnotations;
using BatchBuy.Enums;
using BatchBuy.Models;

namespace BatchBuy.ViewModels;

public class CampaignCardViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string SupplierName { get; set; } = string.Empty;
    public string UnitSymbol { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public decimal ReferencePrice { get; set; }
    public decimal CampaignUnitPrice { get; set; }
    public decimal BaseDiscount { get; set; }
    public decimal BaseDiscountPrice { get; set; }
    public decimal HighestTierDiscount { get; set; }
    public decimal HighestTierPrice { get; set; }
    public int PaidVolume { get; set; }
    public int HighestTierVolume { get; set; }
    public int ProgressPercent { get; set; }
    public string ProgressCssClass { get; set; } = "bg-danger";
    public int PaidBuyerCount { get; set; }
    public int StockRemaining { get; set; }
    public int MinPurchaseQuantity { get; set; }
    public CampaignStatus Status { get; set; }
    public CampaignPhase Phase { get; set; }
    public DateTime StartTimeUtc { get; set; }
    public DateTime EndTimeUtc { get; set; }
    public bool IsProductActive { get; set; } = true;
    public bool IsSellerActive { get; set; } = true;
}

public class HomeIndexViewModel
{
    public List<ProductCategory> Categories { get; set; } = new();
    public List<CampaignCardViewModel> FeaturedCampaigns { get; set; } = new();
    public List<CampaignCardViewModel> ClosingSoonCampaigns { get; set; } = new();
    public List<CampaignCardViewModel> PopularCampaigns { get; set; } = new();
}

public class CampaignListViewModel
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public int? SupplierId { get; set; }
    public string Sort { get; set; } = "endingSoon";
    public List<ProductCategory> Categories { get; set; } = new();
    public List<(int Id, string Name)> Suppliers { get; set; } = new();
    public List<CampaignCardViewModel> ActiveCampaigns { get; set; } = new();
    public List<CampaignCardViewModel> ScheduledCampaigns { get; set; } = new();
}

public class CorporateInquiryViewModel
{
    [Required(ErrorMessage = "Şirket adı zorunludur.")]
    [Display(Name = "Şirket Adı")]
    [StringLength(200)]
    public string CompanyName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yetkili adı zorunludur.")]
    [Display(Name = "Yetkili Adı")]
    [StringLength(150)]
    public string ContactName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    [StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [Display(Name = "Telefon")]
    [StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "İlgilendiğiniz ürün grubunu belirtiniz.")]
    [Display(Name = "İlgilenilen Ürün")]
    [StringLength(200)]
    public string ProductInterest { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tahmini alım hacmini belirtiniz.")]
    [Display(Name = "Tahmini Hacim")]
    [StringLength(100)]
    public string EstimatedVolume { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mesaj alanı zorunludur.")]
    [Display(Name = "Mesajınız")]
    [StringLength(2000)]
    public string Message { get; set; } = string.Empty;
}
