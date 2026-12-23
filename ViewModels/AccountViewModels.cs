using System.ComponentModel.DataAnnotations;
using BatchBuy.Enums;
using BatchBuy.Models;

namespace BatchBuy.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Beni Hatırla")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Şifre en az 8 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Şifre Tekrarı")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hesap türü seçimi zorunludur.")]
    [Display(Name = "Hesap Amacı")]
    public string AccountIntent { get; set; } = "Buyer"; // "Buyer" or "BuyerAndSeller"

    [Required(ErrorMessage = "Şirket adı zorunludur.")]
    [StringLength(200)]
    [Display(Name = "Şirket / İşletme Adı")]
    public string CompanyName { get; set; } = string.Empty;

    [Required(ErrorMessage = "İşletme türü zorunludur.")]
    [StringLength(100)]
    [Display(Name = "İşletme Türü")]
    public string BusinessType { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [StringLength(30)]
    [Display(Name = "İşletme Telefonu")]
    public string BusinessPhone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ana adres zorunludur.")]
    [StringLength(500)]
    [Display(Name = "Ana İşletme Adresi")]
    public string MainAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "VKN (10 hane) veya TCKN (11 hane) zorunludur.")]
    [RegularExpression(@"^\d{10,11}$", ErrorMessage = "VKN 10 haneli veya TCKN 11 haneli rakamlardan oluşmalıdır.")]
    [Display(Name = "Vergi Kimlik No (VKN / TCKN)")]
    public string TaxNumber { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Satıcı Başvuru Notu (İsteğe Bağlı)")]
    public string? SellerApplicationNote { get; set; }
}

public class BusinessProfileViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Şirket adı zorunludur.")]
    [StringLength(200)]
    [Display(Name = "Şirket Adı")]
    public string CompanyName { get; set; } = string.Empty;

    [Required(ErrorMessage = "İşletme türü zorunludur.")]
    [StringLength(100)]
    [Display(Name = "İşletme Türü")]
    public string BusinessType { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yetkili adı zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Yetkili Adı")]
    public string ContactPersonName { get; set; } = string.Empty;

    [Required(ErrorMessage = "İşletme e-postası zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "İşletme E-postası")]
    public string BusinessEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "İşletme telefonu zorunludur.")]
    [StringLength(30)]
    [Display(Name = "İşletme Telefonu")]
    public string BusinessPhone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ana adres zorunludur.")]
    [StringLength(500)]
    [Display(Name = "Ana Adres")]
    public string MainAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "VKN/TCKN zorunludur.")]
    [RegularExpression(@"^\d{10,11}$", ErrorMessage = "VKN 10 veya TCKN 11 haneli rakam olmalıdır.")]
    [Display(Name = "Vergi Kimlik No (VKN / TCKN)")]
    public string TaxNumber { get; set; } = string.Empty;

    public VerificationStatus VerificationStatus { get; set; }
    public string? VerificationReviewNote { get; set; }
    public List<BusinessAddress> Addresses { get; set; } = new();
    public List<VerificationDocument> Documents { get; set; } = new();
    public List<SellerApplication> SellerApplications { get; set; } = new();
    public bool IsSellerRole { get; set; }
}

public class BusinessAddressInputModel
{
    [Required(ErrorMessage = "Adres başlığı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Adres Başlığı")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "İl zorunludur.")]
    [StringLength(100)]
    [Display(Name = "İl")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "İlçe zorunludur.")]
    [StringLength(100)]
    [Display(Name = "İlçe")]
    public string District { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açık adres zorunludur.")]
    [StringLength(300)]
    [Display(Name = "Sokak / Cadde / Bina")]
    public string StreetLine { get; set; } = string.Empty;

    [Required(ErrorMessage = "Posta kodu zorunludur.")]
    [StringLength(20)]
    [Display(Name = "Posta Kodu")]
    public string PostalCode { get; set; } = string.Empty;

    [Display(Name = "Varsayılan Adres")]
    public bool IsDefault { get; set; }
}
