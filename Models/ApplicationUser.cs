using BatchBuy.Enums;
using Microsoft.AspNetCore.Identity;

namespace BatchBuy.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? ProfilePhotoFileName { get; set; }
    public string? RegistrationIntent { get; set; } // "Buyer" or "Seller"
    public OnboardingStatus OnboardingStatus { get; set; } = OnboardingStatus.NotStarted;
    public DateTime? OnboardingCompletedAtUtc { get; set; }

    public bool IsActive { get; set; } = true;
    public string? SuspensionReason { get; set; }
    public DateTime? SuspendedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public BusinessProfile? BusinessProfile { get; set; }
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
