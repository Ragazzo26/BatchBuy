using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Models;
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

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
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
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("sensitive")]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        // Enforce server-side: public registration never grants Admin or Seller immediately
        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = model.FullName.Trim(),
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

        await _userManager.AddToRoleAsync(user, "Buyer");

        var profile = new BusinessProfile
        {
            UserId = user.Id,
            CompanyName = model.CompanyName.Trim(),
            BusinessType = model.BusinessType.Trim(),
            ContactPersonName = model.FullName.Trim(),
            BusinessEmail = email,
            BusinessPhone = model.BusinessPhone.Trim(),
            MainAddress = model.MainAddress.Trim(),
            TaxNumber = model.TaxNumber.Trim(),
            VerificationStatus = VerificationStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.BusinessProfiles.Add(profile);
        await _db.SaveChangesAsync();

        if (model.AccountIntent == "BuyerAndSeller")
        {
            _db.SellerApplications.Add(new SellerApplication
            {
                BusinessProfileId = profile.Id,
                ApplicationNote = string.IsNullOrWhiteSpace(model.SellerApplicationNote)
                    ? "Kayıt sırasında satıcı olmak için başvuruda bulunuldu."
                    : model.SellerApplicationNote.Trim(),
                Status = SellerApplicationStatus.Pending,
                CreatedAtUtc = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        TempData["SuccessMessage"] = "Hesabınız oluşturuldu! İşletme profilinizi tamamlayarak doğrulama sürecini başlatabilirsiniz.";
        return RedirectToAction("Profile", "Business");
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
