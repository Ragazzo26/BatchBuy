using BatchBuy.Models;
using Microsoft.AspNetCore.Identity;

namespace BatchBuy.Services;

public class PasswordService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public PasswordService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<(bool Succeeded, string? ErrorMessage)> ChangePasswordAsync(
        ApplicationUser user,
        string currentPassword,
        string newPassword,
        string confirmNewPassword)
    {
        if (string.IsNullOrWhiteSpace(currentPassword) || string.IsNullOrWhiteSpace(newPassword))
        {
            return (false, "Mevcut şifre ve yeni şifre zorunludur.");
        }

        if (newPassword != confirmNewPassword)
        {
            return (false, "Yeni şifre ve şifre tekrarı eşleşmiyor.");
        }

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
        {
            return (false, FormatIdentityErrors(result.Errors));
        }

        return (true, null);
    }

    public static string FormatIdentityErrors(IEnumerable<IdentityError> errors)
    {
        return string.Join(" ", errors.Select(e => e.Code switch
        {
            "PasswordMismatch" => "Mevcut şifreniz hatalı.",
            "PasswordTooShort" => "Yeni şifre yeterince uzun değil.",
            _ => e.Description
        }));
    }
}
