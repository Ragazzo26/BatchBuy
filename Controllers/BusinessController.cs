using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using BatchBuy.Services;
using BatchBuy.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Controllers;

[Authorize]
public class BusinessController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly FileStorageService _fileStorage;

    public BusinessController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        FileStorageService fileStorage)
    {
        _db = db;
        _userManager = userManager;
        _fileStorage = fileStorage;
    }

    [HttpGet]
    public async Task<IActionResult> Profile(string? section = null, string tab = "profil", string status = "all", string? q = null)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        // Map legacy ?tab=... links seamlessly into the unified sidebar sections
        var resolvedSection = (section ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(resolvedSection))
        {
            resolvedSection = tab.ToLowerInvariant() switch
            {
                "destek" => "destek",
                "siparislerim" => "siparislerim",
                "bildirimler" => "bildirimler",
                "alici" => "alici",
                "satici" => "satici",
                _ => "hesabim"
            };
        }
        var allowedSections = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "hesabim", "siparislerim", "bildirimler", "alici", "satici", "destek" };
        if (!allowedSections.Contains(resolvedSection))
            resolvedSection = "hesabim";

        if (resolvedSection == "satici" && !User.IsInRole("Seller"))
            resolvedSection = "hesabim";

        var profile = await _db.BusinessProfiles
            .Include(b => b.Addresses)
            .Include(b => b.VerificationDocuments)
            .Include(b => b.SellerApplications)
            .FirstOrDefaultAsync(b => b.UserId == user.Id);

        ViewBag.ActiveSection = resolvedSection;
        ViewBag.ActiveTab = tab;
        ViewBag.OrderStatusFilter = string.IsNullOrWhiteSpace(status) ? "all" : status.ToLowerInvariant();
        ViewBag.OrderSearch = q ?? "";

        ViewBag.UnreadNotificationCount = await _db.Notifications
            .AsNoTracking()
            .CountAsync(n => n.UserId == user.Id && !n.IsRead);

        if (resolvedSection == "bildirimler")
        {
            ViewBag.Notifications = await _db.Notifications
                .AsNoTracking()
                .Where(n => n.UserId == user.Id)
                .OrderByDescending(n => n.CreatedAtUtc)
                .Take(50)
                .ToListAsync();
        }

        if (profile is not null && resolvedSection is "siparislerim" or "alici")
        {
            var allOrders = await _db.CampaignOrders
                .AsNoTracking()
                .Include(o => o.Campaign).ThenInclude(c => c.Product).ThenInclude(p => p.Images)
                .Include(o => o.Campaign).ThenInclude(c => c.MeasurementUnit)
                .Include(o => o.Campaign).ThenInclude(c => c.SellerBusinessProfile)
                .Include(o => o.Payments)
                .Include(o => o.RefundTransactions)
                .Include(o => o.Dispute)
                .Include(o => o.Invoice)
                .Where(o => o.BusinessProfileId == profile.Id)
                .OrderByDescending(o => o.CreatedAtUtc)
                .ToListAsync();

            ViewBag.AllOrderCounts = new Dictionary<string, int>
            {
                ["all"] = allOrders.Count,
                ["awaiting"] = allOrders.Count(o => o.Status is OrderStatus.Reserved or OrderStatus.AwaitingPayment),
                ["processing"] = allOrders.Count(o => o.Status is OrderStatus.Paid or OrderStatus.Processing or OrderStatus.Packed),
                ["shipped"] = allOrders.Count(o => o.Status == OrderStatus.Shipped),
                ["delivered"] = allOrders.Count(o => o.Status is OrderStatus.Delivered or OrderStatus.Completed),
                ["cancelled"] = allOrders.Count(o => o.Status is OrderStatus.Cancelled or OrderStatus.Expired),
                ["returns"] = allOrders.Count(o => o.Status == OrderStatus.Disputed || o.RefundTransactions.Any())
            };

            var filtered = (status?.ToLowerInvariant()) switch
            {
                "awaiting" => allOrders.Where(o => o.Status is OrderStatus.Reserved or OrderStatus.AwaitingPayment),
                "processing" => allOrders.Where(o => o.Status is OrderStatus.Paid or OrderStatus.Processing or OrderStatus.Packed),
                "shipped" => allOrders.Where(o => o.Status == OrderStatus.Shipped),
                "delivered" => allOrders.Where(o => o.Status is OrderStatus.Delivered or OrderStatus.Completed),
                "cancelled" => allOrders.Where(o => o.Status is OrderStatus.Cancelled or OrderStatus.Expired),
                "returns" => allOrders.Where(o => o.Status == OrderStatus.Disputed || o.RefundTransactions.Any()),
                _ => allOrders
            };

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                filtered = filtered.Where(o =>
                    o.Id.ToString() == term ||
                    $"#{o.Id}" == term ||
                    o.Campaign.Product.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    o.Campaign.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    o.Campaign.SellerBusinessProfile.CompanyName.Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            ViewBag.ProfileOrders = filtered.ToList();
        }
        else if (resolvedSection is "siparislerim" or "alici")
        {
            ViewBag.AllOrderCounts = new Dictionary<string, int>
            {
                ["all"] = 0, ["awaiting"] = 0, ["processing"] = 0,
                ["shipped"] = 0, ["delivered"] = 0, ["cancelled"] = 0, ["returns"] = 0
            };
            ViewBag.ProfileOrders = new List<CampaignOrder>();
        }

        if (profile is not null && User.IsInRole("Seller") && resolvedSection == "satici")
        {
            ViewBag.SellerProductCount = await _db.Products.AsNoTracking().CountAsync(p => p.SellerBusinessProfileId == profile.Id);
            ViewBag.SellerActiveCampaignCount = await _db.Campaigns.AsNoTracking().CountAsync(c => c.SellerBusinessProfileId == profile.Id && c.Status == CampaignStatus.Active);
            ViewBag.SellerOrderCount = await _db.CampaignOrders.AsNoTracking().CountAsync(o => o.Campaign.SellerBusinessProfileId == profile.Id && o.Status != OrderStatus.Reserved && o.Status != OrderStatus.AwaitingPayment);
            ViewBag.SellerPendingProcessCount = await _db.CampaignOrders.AsNoTracking().CountAsync(o => o.Campaign.SellerBusinessProfileId == profile.Id && o.Status == OrderStatus.Paid);
        }

        if (profile is null)
        {
            var emptyVm = new BusinessProfileViewModel
            {
                FirstName = user.FirstName ?? string.Empty,
                LastName = user.LastName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                ProfilePhotoFileName = user.ProfilePhotoFileName,
                RegistrationIntent = user.RegistrationIntent,
                OnboardingStatus = user.OnboardingStatus,
                ContactPersonName = user.FullName,
                BusinessEmail = user.Email ?? string.Empty,
                BusinessPhone = user.PhoneNumber ?? string.Empty,
                VerificationStatus = VerificationStatus.Pending,
                IsSellerRole = User.IsInRole("Seller")
            };
            ViewBag.IsNewProfile = true;
            return View(emptyVm);
        }

        var vm = new BusinessProfileViewModel
        {
            Id = profile.Id,
            FirstName = user.FirstName ?? string.Empty,
            LastName = user.LastName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            ProfilePhotoFileName = user.ProfilePhotoFileName,
            RegistrationIntent = user.RegistrationIntent,
            OnboardingStatus = user.OnboardingStatus,
            CompanyName = profile.CompanyName,
            BusinessType = profile.BusinessType,
            ContactPersonName = profile.ContactPersonName,
            BusinessEmail = profile.BusinessEmail,
            BusinessPhone = profile.BusinessPhone,
            MainAddress = profile.MainAddress,
            TaxNumber = profile.TaxNumber,
            IntendedProductGroups = profile.IntendedProductGroups,
            VerificationStatus = profile.VerificationStatus,
            VerificationReviewNote = profile.VerificationReviewNote,
            Addresses = profile.Addresses.Where(a => a.IsActive).OrderByDescending(a => a.IsDefault).ThenByDescending(a => a.CreatedAtUtc).ToList(),
            Documents = profile.VerificationDocuments.OrderByDescending(d => d.UploadedAtUtc).ToList(),
            SellerApplications = profile.SellerApplications.OrderByDescending(s => s.CreatedAtUtc).ToList(),
            IsSellerRole = User.IsInRole("Seller")
        };

        ViewBag.IsNewProfile = false;
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePersonalProfile(PersonalProfileViewModel model, IFormFile? profilePhoto)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Lütfen ad ve soyad alanlarını eksiksiz doldurunuz.";
            return RedirectToAction(nameof(Profile), new { tab = "profil" });
        }

        if (profilePhoto is not null && profilePhoto.Length > 0)
        {
            var saved = await _fileStorage.SaveProfilePhotoAsync(profilePhoto);
            if (!saved.Success)
            {
                TempData["ErrorMessage"] = saved.Error;
                return RedirectToAction(nameof(Profile), new { tab = "profil" });
            }

            if (!string.IsNullOrEmpty(user.ProfilePhotoFileName))
                _fileStorage.DeleteProfilePhoto(user.ProfilePhotoFileName);

            user.ProfilePhotoFileName = saved.StoredFileName;
        }
        else if (model.RemoveProfilePhoto && !string.IsNullOrEmpty(user.ProfilePhotoFileName))
        {
            _fileStorage.DeleteProfilePhoto(user.ProfilePhotoFileName);
            user.ProfilePhotoFileName = null;
        }

        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();
        user.FullName = $"{user.FirstName} {user.LastName}".Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim();

        await _userManager.UpdateAsync(user);
        TempData["SuccessMessage"] = "Kişisel bilgileriniz güncellendi.";
        return RedirectToAction(nameof(Profile), new { tab = "profil" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmNewPassword)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        if (string.IsNullOrWhiteSpace(currentPassword) || string.IsNullOrWhiteSpace(newPassword))
        {
            TempData["ErrorMessage"] = "Mevcut şifre ve yeni şifre zorunludur.";
            return RedirectToAction(nameof(Profile), new { tab = "guvenlik" });
        }

        if (newPassword != confirmNewPassword)
        {
            TempData["ErrorMessage"] = "Yeni şifre ve şifre tekrarı eşleşmiyor.";
            return RedirectToAction(nameof(Profile), new { tab = "guvenlik" });
        }

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
        {
            var err = string.Join(" ", result.Errors.Select(e => e.Code switch
            {
                "PasswordMismatch" => "Mevcut şifreniz hatalı.",
                "PasswordTooShort" => "Yeni şifre yeterince uzun değil.",
                _ => e.Description
            }));
            TempData["ErrorMessage"] = err;
            return RedirectToAction(nameof(Profile), new { tab = "guvenlik" });
        }

        TempData["SuccessMessage"] = "Şifreniz başarıyla güncellendi.";
        return RedirectToAction(nameof(Profile), new { tab = "guvenlik" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(BusinessProfileViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var profile = await _db.BusinessProfiles.FirstOrDefaultAsync(b => b.UserId == user.Id);
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Lütfen tüm işletme profili alanlarını geçerli şekilde doldurunuz.";
            return RedirectToAction(nameof(Profile), new { tab = "isletme" });
        }

        if (profile is null)
        {
            profile = new BusinessProfile
            {
                UserId = user.Id,
                CompanyName = model.CompanyName.Trim(),
                BusinessType = model.BusinessType.Trim(),
                ContactPersonName = model.ContactPersonName.Trim(),
                BusinessEmail = model.BusinessEmail.Trim(),
                BusinessPhone = model.BusinessPhone.Trim(),
                MainAddress = model.MainAddress.Trim(),
                TaxNumber = string.IsNullOrWhiteSpace(model.TaxNumber) ? null : model.TaxNumber.Trim(),
                IntendedProductGroups = string.IsNullOrWhiteSpace(model.IntendedProductGroups) ? null : model.IntendedProductGroups.Trim(),
                VerificationStatus = VerificationStatus.Approved,
                VerificationReviewedAtUtc = DateTime.UtcNow,
                CreatedAtUtc = DateTime.UtcNow
            };
            _db.BusinessProfiles.Add(profile);
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = "İşletme profiliniz oluşturuldu. Kampanyalara hemen katılabilirsiniz.";
            return RedirectToAction(nameof(Profile), new { tab = "isletme" });
        }

        profile.CompanyName = model.CompanyName.Trim();
        profile.BusinessType = model.BusinessType.Trim();
        profile.ContactPersonName = model.ContactPersonName.Trim();
        profile.BusinessEmail = model.BusinessEmail.Trim();
        profile.BusinessPhone = model.BusinessPhone.Trim();
        profile.MainAddress = model.MainAddress.Trim();
        profile.TaxNumber = string.IsNullOrWhiteSpace(model.TaxNumber) ? profile.TaxNumber : model.TaxNumber.Trim();
        if (model.IntendedProductGroups is not null)
        {
            profile.IntendedProductGroups = string.IsNullOrWhiteSpace(model.IntendedProductGroups)
                ? null
                : model.IntendedProductGroups.Trim();
        }
        profile.UpdatedAtUtc = DateTime.UtcNow;

        if (profile.VerificationStatus is VerificationStatus.Rejected or VerificationStatus.MoreInformationRequired)
        {
            profile.VerificationStatus = VerificationStatus.Pending;
        }

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "İşletme profiliniz güncellendi.";
        return RedirectToAction(nameof(Profile), new { tab = "isletme" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSellerProductGroups(string? intendedProductGroups)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var profile = await _db.BusinessProfiles.FirstOrDefaultAsync(b => b.UserId == user.Id);
        if (profile is null) return RedirectToAction(nameof(Profile), new { tab = "isletme" });

        profile.IntendedProductGroups = string.IsNullOrWhiteSpace(intendedProductGroups) ? null : intendedProductGroups.Trim();
        profile.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = "Satış ürün gruplarınız güncellendi.";
        return RedirectToAction(nameof(Profile), new { tab = "satis" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAddress(BusinessAddressInputModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var profile = await _db.BusinessProfiles.Include(b => b.Addresses).FirstOrDefaultAsync(b => b.UserId == user.Id);
        if (profile is null)
        {
            TempData["ErrorMessage"] = "Adres eklemeden önce işletme bilgilerinizi kaydediniz.";
            return RedirectToAction(nameof(Profile), new { tab = "isletme" });
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Lütfen zorunlu teslimat adresi alanlarını doldurunuz.";
            return RedirectToAction(nameof(Profile), new { tab = "adresler" });
        }

        var hasActive = profile.Addresses.Any(a => a.IsActive);
        if (model.IsDefault || !hasActive)
        {
            foreach (var addr in profile.Addresses)
                addr.IsDefault = false;
        }

        _db.BusinessAddresses.Add(new BusinessAddress
        {
            BusinessProfileId = profile.Id,
            Title = model.Title.Trim(),
            RecipientName = model.RecipientName?.Trim(),
            RecipientPhone = model.RecipientPhone?.Trim(),
            City = model.City.Trim(),
            District = model.District.Trim(),
            Neighborhood = model.Neighborhood?.Trim(),
            StreetLine = model.StreetLine.Trim(),
            BuildingNumber = model.BuildingNumber?.Trim(),
            ApartmentOrOfficeNo = model.ApartmentOrOfficeNo?.Trim(),
            PostalCode = model.PostalCode.Trim(),
            FullAddress = model.FullAddress?.Trim(),
            Directions = model.Directions?.Trim(),
            NormalizedKey = CurrencyHelper.NormalizeAddressKey(model.City, model.District, model.StreetLine, model.PostalCode),
            IsDefault = model.IsDefault || !hasActive,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = "Yeni teslimat adresi eklendi.";
        return RedirectToAction(nameof(Profile), new { tab = "adresler" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAddress(BusinessAddressInputModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var profile = await _db.BusinessProfiles.Include(b => b.Addresses).FirstOrDefaultAsync(b => b.UserId == user.Id);
        if (profile is null || !model.Id.HasValue) return NotFound();

        var address = profile.Addresses.FirstOrDefault(a => a.Id == model.Id.Value && a.IsActive);
        if (address is null) return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Lütfen zorunlu adres alanlarını eksiksiz doldurunuz.";
            return RedirectToAction(nameof(Profile), new { tab = "adresler" });
        }

        if (model.IsDefault)
        {
            foreach (var addr in profile.Addresses)
                addr.IsDefault = false;
            address.IsDefault = true;
        }

        address.Title = model.Title.Trim();
        address.RecipientName = model.RecipientName?.Trim();
        address.RecipientPhone = model.RecipientPhone?.Trim();
        address.City = model.City.Trim();
        address.District = model.District.Trim();
        address.Neighborhood = model.Neighborhood?.Trim();
        address.StreetLine = model.StreetLine.Trim();
        address.BuildingNumber = model.BuildingNumber?.Trim();
        address.ApartmentOrOfficeNo = model.ApartmentOrOfficeNo?.Trim();
        address.PostalCode = model.PostalCode.Trim();
        address.FullAddress = model.FullAddress?.Trim();
        address.Directions = model.Directions?.Trim();
        address.NormalizedKey = CurrencyHelper.NormalizeAddressKey(model.City, model.District, model.StreetLine, model.PostalCode);

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Adres güncellendi. Geçmiş siparişlerin teslimat adresi kayıtları korunmuştur.";
        return RedirectToAction(nameof(Profile), new { tab = "adresler" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDefaultAddress(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var profile = await _db.BusinessProfiles.Include(b => b.Addresses).FirstOrDefaultAsync(b => b.UserId == user.Id);
        if (profile is null) return NotFound();

        var target = profile.Addresses.FirstOrDefault(a => a.Id == id && a.IsActive);
        if (target is null) return NotFound();

        foreach (var addr in profile.Addresses)
            addr.IsDefault = addr.Id == id;

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Varsayılan teslimat adresi güncellendi.";
        return RedirectToAction(nameof(Profile), new { tab = "adresler" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAddress(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var profile = await _db.BusinessProfiles.FirstOrDefaultAsync(b => b.UserId == user.Id);
        if (profile is null) return NotFound();

        var address = await _db.BusinessAddresses.FirstOrDefaultAsync(a => a.Id == id && a.BusinessProfileId == profile.Id && a.IsActive);
        if (address is null) return NotFound();

        var usedInOrder = await _db.CampaignOrders.AnyAsync(o => o.DeliveryAddressId == address.Id);
        if (usedInOrder)
        {
            TempData["ErrorMessage"] = "Bu adres geçmiş bir siparişte kullanıldığı için silinemez. Yeni siparişler için farklı bir varsayılan adres seçebilirsiniz.";
            return RedirectToAction(nameof(Profile), new { tab = "adresler" });
        }

        var usedInCart = await _db.CartItems.AnyAsync(c => c.DeliveryAddressId == address.Id);
        if (usedInCart)
        {
            TempData["ErrorMessage"] = "Bu adres sepetinizdeki bir kampanyada seçili olduğu için kaldırılamaz.";
            return RedirectToAction(nameof(Profile), new { tab = "adresler" });
        }

        address.IsActive = false;
        address.IsDefault = false;
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = "Teslimat adresi pasif duruma alındı.";
        return RedirectToAction(nameof(Profile), new { tab = "adresler" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadVerificationDocument(IFormFile file, string? description)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var profile = await _db.BusinessProfiles.FirstOrDefaultAsync(b => b.UserId == user.Id);
        if (profile is null) return NotFound();

        var saved = await _fileStorage.SavePrivateDocumentAsync(file);
        if (!saved.Success)
        {
            TempData["ErrorMessage"] = saved.Error;
            return RedirectToAction(nameof(Profile), new { tab = "isletme" });
        }

        _db.VerificationDocuments.Add(new VerificationDocument
        {
            BusinessProfileId = profile.Id,
            OriginalFileName = Path.GetFileName(file.FileName),
            StoredFileName = saved.StoredFileName!,
            ContentType = saved.ContentType!,
            FileSizeBytes = saved.FileSize,
            Description = description?.Trim(),
            UploadedAtUtc = DateTime.UtcNow
        });

        if (profile.VerificationStatus is VerificationStatus.MoreInformationRequired or VerificationStatus.Rejected)
        {
            profile.VerificationStatus = VerificationStatus.Pending;
        }

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Doğrulama belgesi güvenli olarak yüklendi.";
        return RedirectToAction(nameof(Profile), new { tab = "isletme" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyForSeller(string? applicationNote)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        if (User.IsInRole("Seller"))
        {
            TempData["ErrorMessage"] = "Zaten satıcı yetkiniz bulunuyor.";
            return RedirectToAction(nameof(Profile), new { tab = "satis" });
        }

        var profile = await _db.BusinessProfiles.Include(b => b.SellerApplications).FirstOrDefaultAsync(b => b.UserId == user.Id);
        if (profile is null) return NotFound();

        if (profile.SellerApplications.Any(a => a.Status == SellerApplicationStatus.Pending))
        {
            TempData["ErrorMessage"] = "Zaten inceleme bekleyen bir satıcı başvurunuz mevcut.";
            return RedirectToAction(nameof(Profile), new { tab = "satis" });
        }

        _db.SellerApplications.Add(new SellerApplication
        {
            BusinessProfileId = profile.Id,
            ApplicationNote = string.IsNullOrWhiteSpace(applicationNote) ? "Satıcı olmak için başvuru." : applicationNote.Trim(),
            Status = SellerApplicationStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = "Satıcı başvurunuz alındı ve yönetici onayına gönderildi.";
        return RedirectToAction(nameof(Profile), new { tab = "satis" });
    }
}
