using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Models;
using BatchBuy.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Services;

public record AuthSignInOutcome(bool Succeeded, bool RequiresOnboarding, string? ErrorMessage);
public record AuthRegisterOutcome(bool Succeeded, IReadOnlyList<string> Errors);

public class AuthenticationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _db;

    public AuthenticationService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
    }

    public async Task<AuthSignInOutcome> SignInAsync(LoginViewModel model)
    {
        var email = model.Email.Trim();
        var user = await _userManager.FindByEmailAsync(email);
        if (user is not null && !user.IsActive)
        {
            return new AuthSignInOutcome(false, false, "Hesabınız yönetici tarafından askıya alınmıştır. Giriş yapılamaz.");
        }

        var result = await _signInManager.PasswordSignInAsync(
            email,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            var requiresOnboarding = user is not null
                && !await _userManager.IsInRoleAsync(user, "Admin")
                && user.OnboardingStatus != OnboardingStatus.Completed;
            return new AuthSignInOutcome(true, requiresOnboarding, null);
        }

        if (result.IsLockedOut)
        {
            return new AuthSignInOutcome(false, false, "Çok fazla başarısız deneme nedeniyle hesabınız geçici olarak kilitlendi.");
        }

        return new AuthSignInOutcome(false, false, "E-posta veya şifre hatalı.");
    }

    public async Task<AuthRegisterOutcome> RegisterQuickAsync(QuickRegisterViewModel model, string intent)
    {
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
            return new AuthRegisterOutcome(false, createResult.Errors.Select(e => e.Description).ToList());
        }

        // Enforce server-side: public registration never grants Admin or Seller immediately.
        await _userManager.AddToRoleAsync(user, "Buyer");
        await _signInManager.SignInAsync(user, isPersistent: false);

        return new AuthRegisterOutcome(true, Array.Empty<string>());
    }

    public Task SignOutAsync() => _signInManager.SignOutAsync();

    public async Task<string> GetPrimaryAdminEmailAsync()
    {
        return await (from ur in _db.UserRoles.AsNoTracking()
                      join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
                      join u in _db.Users.AsNoTracking() on ur.UserId equals u.Id
                      where r.Name == "Admin" && u.Email != null
                      orderby u.CreatedAtUtc
                      select u.Email).FirstOrDefaultAsync() ?? "gavin.ragazzo@gmail.com";
    }
}
