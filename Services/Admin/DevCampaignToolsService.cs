using BatchBuy.Data;
using BatchBuy.Models;

namespace BatchBuy.Services;

/// <summary>
/// Development-only helper utilities for testing time-based campaign transitions.
/// Must only be invoked when IWebHostEnvironment.IsDevelopment() is true.
/// </summary>
public class DevCampaignToolsService
{
    private readonly ApplicationDbContext _db;
    private readonly CampaignLifecycleService _lifecycleService;
    private readonly AuditLogService _audit;

    public DevCampaignToolsService(
        ApplicationDbContext db,
        CampaignLifecycleService lifecycleService,
        AuditLogService audit)
    {
        _db = db;
        _lifecycleService = lifecycleService;
        _audit = audit;
    }

    public async Task<AdminActionResult> ShiftCampaignHoursBackAsync(
        int campaignId,
        int shiftHoursBack,
        string reason,
        ApplicationUser admin)
    {
        if (shiftHoursBack <= 0 || shiftHoursBack > 240)
            return new AdminActionResult(true, false, "Geçerli bir saat değeri giriniz (1–240).");

        var campaign = await _db.Campaigns.FindAsync(campaignId);
        if (campaign is null) return new AdminActionResult(false, false, null);

        campaign.StartTimeUtc = campaign.StartTimeUtc.AddHours(-shiftHoursBack);
        await _db.SaveChangesAsync();

        await _lifecycleService.ProcessCampaignAsync(campaign.Id);
        await _audit.LogAsync(
            admin.Id,
            admin.Email!,
            "Campaign",
            campaign.Id.ToString(),
            $"DevTimeShift:-{shiftHoursBack}h",
            string.IsNullOrWhiteSpace(reason) ? "Geliştirme zaman kaydırma testi" : reason.Trim());

        return new AdminActionResult(
            true,
            true,
            $"[DEV] Kampanya #{campaign.Id} başlangıç zamanı {shiftHoursBack} saat geri alındı ve yaşam döngüsü çalıştırıldı.");
    }
}
