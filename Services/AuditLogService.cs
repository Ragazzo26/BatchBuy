using BatchBuy.Data;
using BatchBuy.Models;

namespace BatchBuy.Services;

public class AuditLogService
{
    private readonly ApplicationDbContext _db;

    public AuditLogService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task LogAsync(
        string actorUserId,
        string actorEmail,
        string targetType,
        string targetId,
        string action,
        string reason,
        string? details = null)
    {
        _db.AdminActionLogs.Add(new AdminActionLog
        {
            ActorUserId = actorUserId,
            ActorEmail = actorEmail,
            TargetType = targetType,
            TargetId = targetId,
            Action = action,
            Reason = string.IsNullOrWhiteSpace(reason) ? "Belirtilmedi" : reason.Trim(),
            Details = details,
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}
