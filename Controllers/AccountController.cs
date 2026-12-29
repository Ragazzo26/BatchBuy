using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using BatchBuy.Services;
using BatchBuy.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _db;
    private readonly FileStorageService _fileStorage;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext db,
        FileStorageService fileStorage)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
        _fileStorage = fileStorage;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("sensitive")]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user is not null && !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Hesabınız yönetici tarafından askıya alınmıştır. Giriş yapılamaz.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            model.Email.Trim(),
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            if (user is not null && !await _userManager.IsInRoleAsync(user, "Admin") && user.OnboardingStatus != OnboardingStatus.Completed)
            {
                return RedirectToAction(nameof(CompleteRegistration));
            }

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);
            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Çok fazla başarısız deneme nedeniyle hesabınız geçici olarak kilitlendi.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        return View(model);
    }

    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View();
    }

    [HttpGet]
    public IActionResult RegisterBuyer()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View(new QuickRegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("sensitive")]
    public Task<IActionResult> RegisterBuyer(QuickRegisterViewModel model)
        => HandleQuickRegistrationAsync(model, "Buyer", nameof(RegisterBuyer));

    [HttpGet]
    public IActionResult RegisterSeller()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View(new QuickRegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("sensitive")]
    public Task<IActionResult> RegisterSeller(QuickRegisterViewModel model)
        => HandleQuickRegistrationAsync(model, "Seller", nameof(RegisterSeller));

    private async Task<IActionResult> HandleQuickRegistrationAsync(QuickRegisterViewModel model, string intent, string viewName)
    {
        if (!ModelState.IsValid)
            return View(viewName, model);

        var email = model.Email.Trim();
        var firstName = model.FirstName.Trim();
        var lastName = model.LastName.Trim();

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            FullName = $"{firstName} {lastName}".Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim(),
            RegistrationIntent = intent,
            OnboardingStatus = OnboardingStatus.NotStarted,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var err in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, err.Description);
            }
            return View(viewName, model);
        }

        // Enforce server-side: public registration never grants Admin or Seller immediately.
        await _userManager.AddToRoleAsync(user, "Buyer");
        await _signInManager.SignInAsync(user, isPersistent: false);

        return RedirectToAction(nameof(CompleteRegistration));
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> CompleteRegistration()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        if (User.IsInRole("Admin"))
            return RedirectToAction("Index", "Admin");

        var isSellerIntent = string.Equals(user.RegistrationIntent, "Seller", StringComparison.OrdinalIgnoreCase);

        if (user.OnboardingStatus == OnboardingStatus.Completed)
        {
            return isSellerIntent
                ? RedirectToAction(nameof(SellerApplicationStatus))
                : RedirectToAction("Profile", "Business");
        }

        var profile = await _db.BusinessProfiles
            .AsNoTracking()
            .Include(b => b.Addresses)
            .FirstOrDefaultAsync(b => b.UserId == user.Id);

        var defaultAddress = profile?.Addresses.FirstOrDefault(a => a.IsDefault && a.IsActive)
            ?? profile?.Addresses.FirstOrDefault(a => a.IsActive);

        var (fallbackFirst, fallbackLast) = SplitFullName(user.FullName);

        var vm = new CompleteRegistrationViewModel
        {
            Intent = isSellerIntent ? "Seller" : "Buyer",
            OnboardingStatus = user.OnboardingStatus,
            ExistingProfilePhotoFileName = user.ProfilePhotoFileName,
            FirstName = string.IsNullOrWhiteSpace(user.FirstName) ? fallbackFirst : user.FirstName,
            LastName = string.IsNullOrWhiteSpace(user.LastName) ? fallbackLast : user.LastName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            CompanyName = profile?.CompanyName,
            BusinessType = profile?.BusinessType,
            BusinessPhone = profile?.BusinessPhone,
            BusinessEmail = profile is not null && !string.Equals(profile.BusinessEmail, user.Email, StringComparison.OrdinalIgnoreCase)
                ? profile.BusinessEmail
                : null,
            IntendedProductGroups = profile?.IntendedProductGroups,
            AddressTitle = defaultAddress?.Title,
            RecipientName = defaultAddress?.RecipientName ?? (string.IsNullOrWhiteSpace(user.FullName) ? null : user.FullName),
            City = defaultAddress?.City,
            District = defaultAddress?.District,
            Neighborhood = defaultAddress?.Neighborhood,
            StreetLine = defaultAddress?.StreetLine,
            BuildingNumber = defaultAddress?.BuildingNumber,
            ApartmentOrOfficeNo = defaultAddress?.ApartmentOrOfficeNo,
            PostalCode = defaultAddress?.PostalCode,
            FullAddress = defaultAddress?.FullAddress,
            Directions = defaultAddress?.Directions
        };

        return View(vm);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteRegistration(CompleteRegistrationViewModel model, IFormFile? profilePhoto, string submitAction = "complete")
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var isSellerIntent = string.Equals(user.RegistrationIntent, "Seller", StringComparison.OrdinalIgnoreCase);
        var isDraft = string.Equals(submitAction, "draft", StringComparison.OrdinalIgnoreCase);

        model.Intent = isSellerIntent ? "Seller" : "Buyer";
        model.Email = user.Email ?? string.Empty;
        model.ExistingProfilePhotoFileName = user.ProfilePhotoFileName;
        model.OnboardingStatus = user.OnboardingStatus;

        if (!isDraft)
        {
            ValidateCompleteOnboarding(model, isSellerIntent);
        }

        // Validate optional profile photo before saving anything
        if (profilePhoto is not null && profilePhoto.Length > 0)
        {
            var photoResult = await _fileStorage.SaveProfilePhotoAsync(profilePhoto);
            if (!photoResult.Success)
            {
                ModelState.AddModelError(string.Empty, photoResult.Error ?? "Profil fotoğrafı yüklenemedi.");
                return View(model);
            }

            if (!string.IsNullOrEmpty(user.ProfilePhotoFileName))
            {
                _fileStorage.DeleteProfilePhoto(user.ProfilePhotoFileName);
            }
            user.ProfilePhotoFileName = photoResult.StoredFileName;
            model.ExistingProfilePhotoFileName = photoResult.StoredFileName;
        }
        else if (model.RemoveProfilePhoto && !string.IsNullOrEmpty(user.ProfilePhotoFileName))
        {
            _fileStorage.DeleteProfilePhoto(user.ProfilePhotoFileName);
            user.ProfilePhotoFileName = null;
            model.ExistingProfilePhotoFileName = null;
        }

        if (!ModelState.IsValid)
            return View(model);

        // Save personal info (prefilled & editable)
        var firstName = (model.FirstName ?? string.Empty).Trim();
        var lastName = (model.LastName ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(firstName)) user.FirstName = firstName;
        if (!string.IsNullOrWhiteSpace(lastName)) user.LastName = lastName;
        var fullName = $"{user.FirstName} {user.LastName}".Trim();
        if (!string.IsNullOrWhiteSpace(fullName)) user.FullName = fullName;
        user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? user.PhoneNumber : model.PhoneNumber.Trim();

        // Upsert BusinessProfile if business info is started or completing
        var hasBusinessInput = !string.IsNullOrWhiteSpace(model.CompanyName)
            || !string.IsNullOrWhiteSpace(model.BusinessType)
            || !string.IsNullOrWhiteSpace(model.BusinessPhone)
            || !string.IsNullOrWhiteSpace(model.IntendedProductGroups);

        BusinessProfile? profile = await _db.BusinessProfiles
            .Include(b => b.Addresses)
            .Include(b => b.SellerApplications)
            .FirstOrDefaultAsync(b => b.UserId == user.Id);

        var summaryAddress = BuildAddressSummary(model);
        var effectivePhone = string.IsNullOrWhiteSpace(model.BusinessPhone)
            ? (user.PhoneNumber ?? model.PhoneNumber?.Trim() ?? string.Empty)
            : model.BusinessPhone.Trim();
        var effectiveRecipientName = string.IsNullOrWhiteSpace(model.RecipientName)
            ? user.FullName
            : model.RecipientName.Trim();

        if (!isDraft || hasBusinessInput)
        {
            var bizEmail = string.IsNullOrWhiteSpace(model.BusinessEmail)
                ? (user.Email ?? string.Empty)
                : model.BusinessEmail.Trim();

            if (profile is null)
            {
                profile = new BusinessProfile
                {
                    UserId = user.Id,
                    CompanyName = model.CompanyName?.Trim() ?? string.Empty,
                    BusinessType = model.BusinessType?.Trim() ?? string.Empty,
                    ContactPersonName = string.IsNullOrWhiteSpace(user.FullName) ? (user.Email ?? string.Empty) : user.FullName,
                    BusinessEmail = bizEmail,
                    BusinessPhone = effectivePhone,
                    MainAddress = summaryAddress,
                    TaxNumber = null, // Optional legacy column, intentionally not collected during onboarding
                    IntendedProductGroups = isSellerIntent ? model.IntendedProductGroups?.Trim() : null,
                    VerificationStatus = (isDraft || isSellerIntent) ? VerificationStatus.Pending : VerificationStatus.Approved,
                    VerificationReviewedAtUtc = (isDraft || isSellerIntent) ? null : DateTime.UtcNow,
                    CreatedAtUtc = DateTime.UtcNow
                };
                _db.BusinessProfiles.Add(profile);
                await _db.SaveChangesAsync();
            }
            else
            {
                profile.CompanyName = model.CompanyName?.Trim() ?? profile.CompanyName;
                profile.BusinessType = model.BusinessType?.Trim() ?? profile.BusinessType;
                profile.ContactPersonName = string.IsNullOrWhiteSpace(user.FullName) ? profile.ContactPersonName : user.FullName;
                profile.BusinessEmail = bizEmail;
                profile.BusinessPhone = effectivePhone;
                if (!string.IsNullOrWhiteSpace(summaryAddress))
                    profile.MainAddress = summaryAddress;
                if (isSellerIntent)
                    profile.IntendedProductGroups = model.IntendedProductGroups?.Trim();
                profile.UpdatedAtUtc = DateTime.UtcNow;

                if (!isDraft && !isSellerIntent && profile.VerificationStatus == VerificationStatus.Pending)
                {
                    profile.VerificationStatus = VerificationStatus.Approved;
                    profile.VerificationReviewedAtUtc = DateTime.UtcNow;
                }
                await _db.SaveChangesAsync();
            }

            // Upsert primary default BusinessAddress (avoid duplicates on repeated draft saves)
            var hasAddressInput = !string.IsNullOrWhiteSpace(model.AddressTitle)
                || !string.IsNullOrWhiteSpace(model.City)
                || !string.IsNullOrWhiteSpace(model.District)
                || !string.IsNullOrWhiteSpace(model.StreetLine)
                || !string.IsNullOrWhiteSpace(model.PostalCode);

            if (!isDraft || hasAddressInput)
            {
                var defaultAddr = profile.Addresses.FirstOrDefault(a => a.IsDefault && a.IsActive)
                    ?? profile.Addresses.FirstOrDefault(a => a.IsActive);

                var city = model.City?.Trim() ?? string.Empty;
                var district = model.District?.Trim() ?? string.Empty;
                var streetLine = model.StreetLine?.Trim() ?? string.Empty;
                var postalCode = model.PostalCode?.Trim() ?? string.Empty;
                var normKey = CurrencyHelper.NormalizeAddressKey(city, district, streetLine, postalCode);

                if (defaultAddr is null)
                {
                    _db.BusinessAddresses.Add(new BusinessAddress
                    {
                        BusinessProfileId = profile.Id,
                        Title = string.IsNullOrWhiteSpace(model.AddressTitle) ? "Ana Adres" : model.AddressTitle.Trim(),
                        RecipientName = effectiveRecipientName,
                        RecipientPhone = effectivePhone,
                        City = city,
                        District = district,
                        Neighborhood = model.Neighborhood?.Trim(),
                        StreetLine = streetLine,
                        BuildingNumber = model.BuildingNumber?.Trim(),
                        ApartmentOrOfficeNo = model.ApartmentOrOfficeNo?.Trim(),
                        PostalCode = postalCode,
                        FullAddress = model.FullAddress?.Trim(),
                        Directions = model.Directions?.Trim(),
                        NormalizedKey = normKey,
                        IsDefault = true,
                        IsActive = true,
                        CreatedAtUtc = DateTime.UtcNow
                    });
                }
                else
                {
                    defaultAddr.Title = string.IsNullOrWhiteSpace(model.AddressTitle) ? defaultAddr.Title : model.AddressTitle.Trim();
                    defaultAddr.RecipientName = effectiveRecipientName;
                    defaultAddr.RecipientPhone = effectivePhone;
                    defaultAddr.City = city;
                    defaultAddr.District = district;
                    defaultAddr.Neighborhood = model.Neighborhood?.Trim();
                    defaultAddr.StreetLine = streetLine;
                    defaultAddr.BuildingNumber = model.BuildingNumber?.Trim();
                    defaultAddr.ApartmentOrOfficeNo = model.ApartmentOrOfficeNo?.Trim();
                    defaultAddr.PostalCode = postalCode;
                    defaultAddr.FullAddress = model.FullAddress?.Trim();
                    defaultAddr.Directions = model.Directions?.Trim();
                    defaultAddr.NormalizedKey = normKey;
                    defaultAddr.IsDefault = true;
                }
                await _db.SaveChangesAsync();
            }
        }

        if (isDraft)
        {
            user.OnboardingStatus = OnboardingStatus.InProgress;
            await _userManager.UpdateAsync(user);
            TempData["SuccessMessage"] = "Bilgileriniz taslak olarak kaydedildi. Kaldığınız yerden istediğiniz zaman devam edebilirsiniz.";
            return RedirectToAction(nameof(CompleteRegistration));
        }

        // Buyers remain self-service active; Sellers require Admin approval in Admin Panel
        // so applications and approval decisions are genuinely reviewed and recorded in AdminActionLog.
        if (isSellerIntent && profile is not null)
        {
            var existingApp = profile.SellerApplications
                .OrderByDescending(a => a.CreatedAtUtc)
                .FirstOrDefault();

            if (existingApp is null)
            {
                _db.SellerApplications.Add(new SellerApplication
                {
                    BusinessProfileId = profile.Id,
                    ApplicationNote = string.IsNullOrWhiteSpace(model.IntendedProductGroups)
                        ? "Satıcı başvurusu kayıt sırasında gönderildi."
                        : $"Satmak istediği ürünler: {model.IntendedProductGroups.Trim()}",
                    Status = Enums.SellerApplicationStatus.Pending,
                    CreatedAtUtc = DateTime.UtcNow
                });
                await _db.SaveChangesAsync();
            }
            else if (existingApp.Status != Enums.SellerApplicationStatus.Approved)
            {
                existingApp.Status = Enums.SellerApplicationStatus.Pending;
                existingApp.ReviewedAtUtc = null;
                await _db.SaveChangesAsync();
            }
        }

        user.OnboardingStatus = OnboardingStatus.Completed;
        user.OnboardingCompletedAtUtc = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);
        await _signInManager.RefreshSignInAsync(user);

        if (isSellerIntent)
        {
            TempData["SuccessMessage"] = "Profiliniz tamamlandı ve satıcı başvurunuz yönetici onayına gönderildi.";
            return RedirectToAction(nameof(SellerApplicationStatus));
        }

        TempData["SuccessMessage"] = "Profiliniz tamamlandı! Kampanyaları inceleyip hemen katılabilirsiniz.";
        return RedirectToAction("Index", "Campaign");
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> SellerApplicationStatus()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var profile = await _db.BusinessProfiles
            .AsNoTracking()
            .Include(b => b.SellerApplications)
            .FirstOrDefaultAsync(b => b.UserId == user.Id);

        if (profile is null)
            return RedirectToAction(nameof(CompleteRegistration));

        ViewBag.IsSellerRole = User.IsInRole("Seller");
        return View(profile);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    private void ValidateCompleteOnboarding(CompleteRegistrationViewModel model, bool isSellerIntent)
    {
        if (string.IsNullOrWhiteSpace(model.FirstName))
            ModelState.AddModelError(nameof(model.FirstName), "Ad zorunludur.");
        if (string.IsNullOrWhiteSpace(model.LastName))
            ModelState.AddModelError(nameof(model.LastName), "Soyad zorunludur.");
        if (string.IsNullOrWhiteSpace(model.PhoneNumber))
            ModelState.AddModelError(nameof(model.PhoneNumber), "Telefon numarası zorunludur.");
        if (string.IsNullOrWhiteSpace(model.CompanyName))
            ModelState.AddModelError(nameof(model.CompanyName), "İşletme adı zorunludur.");
        if (string.IsNullOrWhiteSpace(model.BusinessType))
            ModelState.AddModelError(nameof(model.BusinessType), "Faaliyet alanı zorunludur.");
        if (string.IsNullOrWhiteSpace(model.AddressTitle))
            ModelState.AddModelError(nameof(model.AddressTitle), "Adres başlığı zorunludur.");
        if (string.IsNullOrWhiteSpace(model.City))
            ModelState.AddModelError(nameof(model.City), "İl zorunludur.");
        if (string.IsNullOrWhiteSpace(model.District))
            ModelState.AddModelError(nameof(model.District), "İlçe zorunludur.");
        if (string.IsNullOrWhiteSpace(model.Neighborhood))
            ModelState.AddModelError(nameof(model.Neighborhood), "Mahalle zorunludur.");
        if (string.IsNullOrWhiteSpace(model.StreetLine))
            ModelState.AddModelError(nameof(model.StreetLine), "Cadde / Sokak zorunludur.");
        if (string.IsNullOrWhiteSpace(model.BuildingNumber))
            ModelState.AddModelError(nameof(model.BuildingNumber), "Bina No zorunludur.");
        if (string.IsNullOrWhiteSpace(model.PostalCode))
            ModelState.AddModelError(nameof(model.PostalCode), "Posta kodu zorunludur.");

        if (isSellerIntent && string.IsNullOrWhiteSpace(model.IntendedProductGroups))
            ModelState.AddModelError(nameof(model.IntendedProductGroups), "Lütfen satmak istediğiniz ürün gruplarını belirtiniz.");
    }

    [HttpGet]
    public async Task<IActionResult> ForgotPassword()
    {
        var adminEmail = await (from ur in _db.UserRoles.AsNoTracking()
                                join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
                                join u in _db.Users.AsNoTracking() on ur.UserId equals u.Id
                                where r.Name == "Admin" && u.Email != null
                                orderby u.CreatedAtUtc
                                select u.Email).FirstOrDefaultAsync() ?? "gavin.ragazzo@gmail.com";
        ViewBag.AdminEmail = adminEmail;
        return View();
    }

    private static string BuildAddressSummary(CompleteRegistrationViewModel m)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(m.Neighborhood)) parts.Add(m.Neighborhood.Trim());
        if (!string.IsNullOrWhiteSpace(m.StreetLine)) parts.Add(m.StreetLine.Trim());
        if (!string.IsNullOrWhiteSpace(m.BuildingNumber)) parts.Add($"No:{m.BuildingNumber.Trim()}");
        if (!string.IsNullOrWhiteSpace(m.ApartmentOrOfficeNo)) parts.Add($"Daire:{m.ApartmentOrOfficeNo.Trim()}");
        if (!string.IsNullOrWhiteSpace(m.District) || !string.IsNullOrWhiteSpace(m.City))
            parts.Add($"{m.District?.Trim()} / {m.City?.Trim()}".Trim(' ', '/'));
        if (!string.IsNullOrWhiteSpace(m.PostalCode)) parts.Add(m.PostalCode.Trim());
        return string.Join(", ", parts);
    }

    private static (string First, string Last) SplitFullName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return (string.Empty, string.Empty);
        var parts = fullName.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 1 ? (parts[0], string.Empty) : (parts[0], parts[1]);
    }
}
