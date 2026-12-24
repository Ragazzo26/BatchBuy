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
    public async Task<IActionResult> Profile()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var profile = await _db.BusinessProfiles
            .Include(b => b.Addresses)
            .Include(b => b.VerificationDocuments)
            .Include(b => b.SellerApplications)
            .FirstOrDefaultAsync(b => b.UserId == user.Id);

        if (profile is null)
        {
            var emptyVm = new BusinessProfileViewModel
            {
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
            CompanyName = profile.CompanyName,
            BusinessType = profile.BusinessType,
            ContactPersonName = profile.ContactPersonName,
            BusinessEmail = profile.BusinessEmail,
            BusinessPhone = profile.BusinessPhone,
            MainAddress = profile.MainAddress,
            TaxNumber = profile.TaxNumber,
            VerificationStatus = profile.VerificationStatus,
            VerificationReviewNote = profile.VerificationReviewNote,
            Addresses = profile.Addresses.Where(a => a.IsActive).OrderByDescending(a => a.IsDefault).ToList(),
            Documents = profile.VerificationDocuments.OrderByDescending(d => d.UploadedAtUtc).ToList(),
            SellerApplications = profile.SellerApplications.OrderByDescending(s => s.CreatedAtUtc).ToList(),
            IsSellerRole = User.IsInRole("Seller")
        };

        ViewBag.IsNewProfile = false;
        return View(vm);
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
            return RedirectToAction(nameof(Profile));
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
                TaxNumber = model.TaxNumber.Trim(),
                VerificationStatus = VerificationStatus.Pending,
                CreatedAtUtc = DateTime.UtcNow
            };
            _db.BusinessProfiles.Add(profile);
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = "İşletme profiliniz oluşturuldu ve doğrulama için yönetici onayına gönderildi.";
            return RedirectToAction(nameof(Profile));
        }

        profile.CompanyName = model.CompanyName.Trim();
        profile.BusinessType = model.BusinessType.Trim();
        profile.ContactPersonName = model.ContactPersonName.Trim();
        profile.BusinessEmail = model.BusinessEmail.Trim();
        profile.BusinessPhone = model.BusinessPhone.Trim();
        profile.MainAddress = model.MainAddress.Trim();
        profile.TaxNumber = model.TaxNumber.Trim();
        profile.UpdatedAtUtc = DateTime.UtcNow;

        if (profile.VerificationStatus is VerificationStatus.Rejected or VerificationStatus.MoreInformationRequired)
        {
            profile.VerificationStatus = VerificationStatus.Pending;
        }

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "İşletme profiliniz güncellendi.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAddress(BusinessAddressInputModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var profile = await _db.BusinessProfiles.Include(b => b.Addresses).FirstOrDefaultAsync(b => b.UserId == user.Id);
        if (profile is null) return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Lütfen tüm teslimat adresi alanlarını eksiksiz doldurunuz.";
            return RedirectToAction(nameof(Profile));
        }

        if (model.IsDefault || !profile.Addresses.Any(a => a.IsActive))
        {
            foreach (var addr in profile.Addresses)
                addr.IsDefault = false;
        }

        _db.BusinessAddresses.Add(new BusinessAddress
        {
            BusinessProfileId = profile.Id,
            Title = model.Title.Trim(),
            City = model.City.Trim(),
            District = model.District.Trim(),
            StreetLine = model.StreetLine.Trim(),
            PostalCode = model.PostalCode.Trim(),
            NormalizedKey = CurrencyHelper.NormalizeAddressKey(model.City, model.District, model.StreetLine, model.PostalCode),
            IsDefault = model.IsDefault || !profile.Addresses.Any(a => a.IsActive),
            IsActive = true
        });
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = "Yeni teslimat adresi eklendi.";
        return RedirectToAction(nameof(Profile));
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

        address.IsActive = false;
        address.IsDefault = false;
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = "Teslimat adresi pasif duruma alındı.";
        return RedirectToAction(nameof(Profile));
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
            return RedirectToAction(nameof(Profile));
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
        return RedirectToAction(nameof(Profile));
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
            return RedirectToAction(nameof(Profile));
        }

        var profile = await _db.BusinessProfiles.Include(b => b.SellerApplications).FirstOrDefaultAsync(b => b.UserId == user.Id);
        if (profile is null) return NotFound();

        if (profile.SellerApplications.Any(a => a.Status == SellerApplicationStatus.Pending))
        {
            TempData["ErrorMessage"] = "Zaten inceleme bekleyen bir satıcı başvurunuz mevcut.";
            return RedirectToAction(nameof(Profile));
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
        return RedirectToAction(nameof(Profile));
    }
}
