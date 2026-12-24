using BatchBuy.Data;
using BatchBuy.Enums;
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
        return View(new RegisterBuyerViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("sensitive")]
    public async Task<IActionResult> RegisterBuyer(RegisterBuyerViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim();
        var fullName = $"{model.FirstName.Trim()} {model.LastName.Trim()}".Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim(),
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
            return View(model);
        }

        // Public Buyer registration grants only the Buyer role.
        // BusinessProfile is intentionally not required until reservation/payment.
        await _userManager.AddToRoleAsync(user, "Buyer");

        await _signInManager.SignInAsync(user, isPersistent: false);
        TempData["SuccessMessage"] = "Alıcı hesabınız oluşturuldu! Kampanyaları hemen inceleyebilirsiniz. Rezervasyon veya ödeme öncesinde İşletme Profilim sayfasından işletme bilgilerinizi tamamlayabilirsiniz.";
        return RedirectToAction("Index", "Campaign");
    }

    [HttpGet]
    public IActionResult RegisterSeller()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View(new RegisterSellerViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("sensitive")]
    public async Task<IActionResult> RegisterSeller(RegisterSellerViewModel model, IFormFile? supportingDocument)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim();
        var fullName = $"{model.FirstName.Trim()} {model.LastName.Trim()}".Trim();
        var contactName = string.IsNullOrWhiteSpace(model.ContactPersonName)
            ? fullName
            : model.ContactPersonName.Trim();
        var businessEmail = string.IsNullOrWhiteSpace(model.BusinessEmail)
            ? email
            : model.BusinessEmail.Trim();

        // Validate optional supporting document before creating account records
        if (supportingDocument is not null && supportingDocument.Length > 0)
        {
            var ext = Path.GetExtension(supportingDocument.FileName).ToLowerInvariant();
            if (supportingDocument.Length > FileStorageService.MaxPrivateDocumentBytes)
            {
                ModelState.AddModelError(string.Empty, "Destekleyici belge en fazla 10 MB olabilir.");
                return View(model);
            }
            if (ext is not (".pdf" or ".jpg" or ".jpeg" or ".png"))
            {
                ModelState.AddModelError(string.Empty, "Destekleyici belge yalnızca PDF, JPG veya PNG formatında olabilir.");
                return View(model);
            }
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            PhoneNumber = model.BusinessPhone.Trim(),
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
            return View(model);
        }

        // Enforce server-side: public registration never grants Admin or Seller immediately.
        await _userManager.AddToRoleAsync(user, "Buyer");

        var profile = new BusinessProfile
        {
            UserId = user.Id,
            CompanyName = model.CompanyName.Trim(),
            BusinessType = model.BusinessType.Trim(),
            ContactPersonName = contactName,
            BusinessEmail = businessEmail,
            BusinessPhone = model.BusinessPhone.Trim(),
            MainAddress = model.MainAddress.Trim(),
            TaxNumber = model.TaxNumber.Trim(),
            VerificationStatus = VerificationStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.BusinessProfiles.Add(profile);
        await _db.SaveChangesAsync();

        var noteParts = new List<string>
        {
            $"Ürün Grupları: {model.ProductGroups.Trim()}",
            model.SellerApplicationNote.Trim()
        };
        if (!string.IsNullOrWhiteSpace(model.AdditionalInfo))
        {
            noteParts.Add($"Ek Bilgi: {model.AdditionalInfo.Trim()}");
        }

        _db.SellerApplications.Add(new SellerApplication
        {
            BusinessProfileId = profile.Id,
            ApplicationNote = string.Join("\n", noteParts),
            Status = Enums.SellerApplicationStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        });

        if (supportingDocument is not null && supportingDocument.Length > 0)
        {
            var saved = await _fileStorage.SavePrivateDocumentAsync(supportingDocument);
            if (saved.Success)
            {
                _db.VerificationDocuments.Add(new VerificationDocument
                {
                    BusinessProfileId = profile.Id,
                    OriginalFileName = Path.GetFileName(supportingDocument.FileName),
                    StoredFileName = saved.StoredFileName!,
                    ContentType = saved.ContentType!,
                    FileSizeBytes = saved.FileSize,
                    Description = "Satıcı kayıt başvurusu destekleyici belgesi",
                    UploadedAtUtc = DateTime.UtcNow
                });
            }
            else
            {
                TempData["ErrorMessage"] = $"Hesabınız ve başvurunuz oluşturuldu, ancak belge yüklenemedi: {saved.Error} Belgeyi İşletme Profilim sayfasından tekrar yükleyebilirsiniz.";
            }
        }

        await _db.SaveChangesAsync();

        await _signInManager.SignInAsync(user, isPersistent: false);
        TempData["SuccessMessage"] = "Satıcı başvurunuz ve işletme kaydınız alındı! İşletme doğrulaması ve satıcı başvurusu yönetici tarafından ayrı ayrı incelenecektir.";
        return RedirectToAction(nameof(SellerApplicationStatus));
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
            return RedirectToAction("Profile", "Business");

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
}
