using Microsoft.AspNetCore.Identity;

namespace BatchBuy.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public string? SuspensionReason { get; set; }
    public DateTime? SuspendedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public BusinessProfile? BusinessProfile { get; set; }
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
