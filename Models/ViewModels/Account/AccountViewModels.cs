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

public class QuickRegisterViewModel
{
    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(75)]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(75)]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [StringLength(30)]
    [Display(Name = "Telefon (İsteğe Bağlı)")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Şifre Tekrarı")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class CompleteRegistrationViewModel
{
    public string Intent { get; set; } = "Buyer"; // "Buyer" or "Seller"
    public bool IsSellerIntent => string.Equals(Intent, "Seller", StringComparison.OrdinalIgnoreCase);
    public OnboardingStatus OnboardingStatus { get; set; } = OnboardingStatus.NotStarted;

    // Personal Information (prefilled from quick registration)
    public string? ExistingProfilePhotoFileName { get; set; }
    public bool RemoveProfilePhoto { get; set; }

    [StringLength(75)]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [StringLength(75)]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty; // Read-only from Identity

    [StringLength(30)]
    [Display(Name = "Telefon Numarası")]
    public string? PhoneNumber { get; set; }

    // Business Information
    [StringLength(200)]
    [Display(Name = "İşletme Adı")]
    public string? CompanyName { get; set; }

    [StringLength(100)]
    [Display(Name = "Faaliyet Alanı")]
    public string? BusinessType { get; set; }

    [StringLength(30)]
    [Display(Name = "İşletme Telefonu")]
    public string? BusinessPhone { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir işletme e-posta adresi giriniz.")]
    [StringLength(200)]
    [Display(Name = "İşletme E-postası (Farklıysa)")]
    public string? BusinessEmail { get; set; }

    // Seller-only field
    [StringLength(500)]
    [Display(Name = "Satmak İstediğiniz Ürünler")]
    public string? IntendedProductGroups { get; set; }

    // Primary Address (reuses BusinessAddress.StreetLine for Cadde / Sokak)
    [StringLength(100)]
    [Display(Name = "Adres Başlığı")]
    public string? AddressTitle { get; set; }

    [StringLength(150)]
    [Display(Name = "Teslim Alacak Kişi")]
    public string? RecipientName { get; set; }

    [StringLength(30)]
    [Display(Name = "Telefon Numarası")]
    public string? RecipientPhone { get; set; }

    [StringLength(100)]
    [Display(Name = "İl")]
    public string? City { get; set; }

    [StringLength(100)]
    [Display(Name = "İlçe")]
    public string? District { get; set; }

    [StringLength(120)]
    [Display(Name = "Mahalle")]
    public string? Neighborhood { get; set; }

    [StringLength(300)]
    [Display(Name = "Cadde / Sokak")]
    public string? StreetLine { get; set; }

    [StringLength(40)]
    [Display(Name = "Bina No")]
    public string? BuildingNumber { get; set; }

    [StringLength(40)]
    [Display(Name = "Daire / İş Yeri No (İsteğe Bağlı)")]
    public string? ApartmentOrOfficeNo { get; set; }

    [StringLength(20)]
    [Display(Name = "Posta Kodu")]
    public string? PostalCode { get; set; }

    [StringLength(500)]
    [Display(Name = "Ek Adres Detayları (İsteğe Bağlı)")]
    public string? FullAddress { get; set; }

    [StringLength(300)]
    [Display(Name = "Adres Tarifi (İsteğe Bağlı)")]
    public string? Directions { get; set; }
}

public class PersonalProfileViewModel
{
    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(75)]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(75)]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    [StringLength(30)]
    [Display(Name = "Telefon Numarası")]
    public string? PhoneNumber { get; set; }

    public bool RemoveProfilePhoto { get; set; }
}

public class BusinessProfileViewModel
{
    public int Id { get; set; }

    // Personal info (for Profilim tab)
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? ProfilePhotoFileName { get; set; }
    public string? RegistrationIntent { get; set; }
    public OnboardingStatus OnboardingStatus { get; set; }

    // Business info
    [Required(ErrorMessage = "İşletme adı zorunludur.")]
    [StringLength(200)]
    [Display(Name = "İşletme Adı")]
    public string CompanyName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Faaliyet alanı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Faaliyet Alanı")]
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

    [Required(ErrorMessage = "Ana adres özeti zorunludur.")]
    [StringLength(500)]
    [Display(Name = "Ana Adres")]
    public string MainAddress { get; set; } = string.Empty;

    [RegularExpression(@"^(\d{10,11})?$", ErrorMessage = "VKN 10 veya TCKN 11 haneli rakam olmalıdır.")]
    [Display(Name = "Vergi Kimlik No (İsteğe Bağlı)")]
    public string? TaxNumber { get; set; }

    [StringLength(500)]
    [Display(Name = "Satmak İstediğiniz Ürünler")]
    public string? IntendedProductGroups { get; set; }

    public VerificationStatus VerificationStatus { get; set; }
    public string? VerificationReviewNote { get; set; }
    public List<BusinessAddress> Addresses { get; set; } = new();
    public List<VerificationDocument> Documents { get; set; } = new();
    public List<SellerApplication> SellerApplications { get; set; } = new();
    public bool IsSellerRole { get; set; }
}

public class BusinessAddressInputModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Adres başlığı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Adres Başlığı")]
    public string Title { get; set; } = string.Empty;

    [StringLength(150)]
    [Display(Name = "Teslim Alacak Kişi")]
    public string? RecipientName { get; set; }

    [StringLength(30)]
    [Display(Name = "Telefon Numarası")]
    public string? RecipientPhone { get; set; }

    [Required(ErrorMessage = "İl zorunludur.")]
    [StringLength(100)]
    [Display(Name = "İl")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "İlçe zorunludur.")]
    [StringLength(100)]
    [Display(Name = "İlçe")]
    public string District { get; set; } = string.Empty;

    [StringLength(120)]
    [Display(Name = "Mahalle")]
    public string? Neighborhood { get; set; }

    [Required(ErrorMessage = "Cadde / Sokak zorunludur.")]
    [StringLength(300)]
    [Display(Name = "Cadde / Sokak")]
    public string StreetLine { get; set; } = string.Empty;

    [StringLength(40)]
    [Display(Name = "Bina No")]
    public string? BuildingNumber { get; set; }

    [StringLength(40)]
    [Display(Name = "Daire / İş Yeri No")]
    public string? ApartmentOrOfficeNo { get; set; }

    [Required(ErrorMessage = "Posta kodu zorunludur.")]
    [StringLength(20)]
    [Display(Name = "Posta Kodu")]
    public string PostalCode { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Ek Adres Detayları")]
    public string? FullAddress { get; set; }

    [StringLength(300)]
    [Display(Name = "Adres Tarifi")]
    public string? Directions { get; set; }

    [Display(Name = "Varsayılan Adres")]
    public bool IsDefault { get; set; }
}
