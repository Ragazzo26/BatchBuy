using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Services;

public record AdminActionResult(bool Found, bool Succeeded, string? Message);
public record ToggleFeaturedAjaxResult(bool Found, bool IsFeatured, string Label);

/// <summary>
/// Centralizes administrator governance workflows: business verification review,
/// seller application approval, platform moderation, and taxonomy management.
/// </summary>
public class AdminGovernanceService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AuditLogService _audit;
    private readonly CampaignLifecycleService _lifecycleService;

    public AdminGovernanceService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        AuditLogService audit,
        CampaignLifecycleService lifecycleService)
    {
        _db = db;
        _userManager = userManager;
        _audit = audit;
        _lifecycleService = lifecycleService;
    }

    public async Task<AdminActionResult> ReviewVerificationAsync(
        int businessProfileId,
        VerificationStatus status,
        string? reason,
        ApplicationUser admin)
    {
        var biz = await _db.BusinessProfiles.FirstOrDefaultAsync(b => b.Id == businessProfileId);
        if (biz is null) return new AdminActionResult(false, false, null);

        var trimmedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (biz.VerificationStatus == VerificationStatus.Approved)
            return new AdminActionResult(true, true, "Bu işletme zaten onaylanmış.");
        if (biz.VerificationStatus == status && biz.VerificationReviewNote == trimmedReason)
            return new AdminActionResult(true, true, "Doğrulama durumu zaten güncel.");

        biz.VerificationStatus = status;
        biz.VerificationReviewNote = trimmedReason;
        biz.VerificationReviewedByUserId = admin.Id;
        biz.VerificationReviewedAtUtc = DateTime.UtcNow;

        var notifMessage = trimmedReason is null
            ? $"Doğrulama durumunuz: {status.ToTurkishLabel()}."
            : $"Doğrulama durumunuz: {status.ToTurkishLabel()}. Not: {trimmedReason}";
        await AddNotificationIfNotDuplicateAsync(
            biz.UserId,
            NotificationType.VerificationUpdated,
            "İşletme Doğrulama Durumu Güncellendi",
            notifMessage,
            "/Business/Profile");

        await _db.SaveChangesAsync();
        await _audit.LogAsync(admin.Id, admin.Email!, "BusinessProfile", biz.Id.ToString(), $"Verification:{status}", trimmedReason);

        return new AdminActionResult(true, true, "İşletme doğrulama kararı kaydedildi.");
    }

    public async Task<AdminActionResult> ReviewSellerApplicationAsync(
        int applicationId,
        SellerApplicationStatus status,
        string? reason,
        ApplicationUser admin)
    {
        var app = await _db.SellerApplications
            .Include(a => a.BusinessProfile)
            .ThenInclude(b => b.User)
            .FirstOrDefaultAsync(a => a.Id == applicationId);
        if (app is null) return new AdminActionResult(false, false, null);

        var trimmedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (app.Status == SellerApplicationStatus.Approved)
            return new AdminActionResult(true, true, "Bu satıcı başvurusu zaten onaylanmış.");
        if (app.Status == status && app.ReviewNote == trimmedReason)
            return new AdminActionResult(true, true, "Satıcı başvuru durumu zaten güncel.");

        app.Status = status;
        app.ReviewNote = trimmedReason;
        app.ReviewedByUserId = admin.Id;
        app.ReviewedAtUtc = DateTime.UtcNow;

        if (status == SellerApplicationStatus.Approved)
        {
            if (!await _userManager.IsInRoleAsync(app.BusinessProfile.User, "Seller"))
                await _userManager.AddToRoleAsync(app.BusinessProfile.User, "Seller");

            if (app.BusinessProfile.VerificationStatus != VerificationStatus.Approved)
            {
                app.BusinessProfile.VerificationStatus = VerificationStatus.Approved;
                app.BusinessProfile.VerificationReviewedByUserId = admin.Id;
                app.BusinessProfile.VerificationReviewedAtUtc = DateTime.UtcNow;
            }
        }

        var notifMessage = trimmedReason is null
            ? $"Satıcı başvurunuz: {status.ToTurkishLabel()}."
            : $"Satıcı başvurunuz: {status.ToTurkishLabel()}. Not: {trimmedReason}";
        await AddNotificationIfNotDuplicateAsync(
            app.BusinessProfile.UserId,
            NotificationType.VerificationUpdated,
            "Satıcı Başvurusu Güncellendi",
            notifMessage,
            "/Business/Profile");

        await _db.SaveChangesAsync();
        await _audit.LogAsync(admin.Id, admin.Email!, "SellerApplication", app.Id.ToString(), $"Review:{status}", trimmedReason);

        return new AdminActionResult(true, true, "Satıcı başvuru kararı kaydedildi.");
    }

    public async Task<ToggleFeaturedAjaxResult> ToggleFeaturedAsync(int campaignId)
    {
        var campaign = await _db.Campaigns.FindAsync(campaignId);
        if (campaign is null) return new ToggleFeaturedAjaxResult(false, false, string.Empty);

        campaign.IsFeatured = !campaign.IsFeatured;
        await _db.SaveChangesAsync();
        return new ToggleFeaturedAjaxResult(true, campaign.IsFeatured, campaign.IsFeatured ? "Öne Çıkan" : "Normal");
    }

    public async Task<AdminActionResult> ToggleProductActiveAsync(int productId, bool? makeActive, string? reason, ApplicationUser admin)
    {
        var product = await _db.Products.FindAsync(productId);
        if (product is null) return new AdminActionResult(false, false, null);

        var targetActive = makeActive ?? !product.IsActive;
        if (product.IsActive == targetActive)
            return new AdminActionResult(true, true, product.IsActive ? "Ürün zaten aktif." : "Ürün zaten pasif.");

        var trimmedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        product.IsActive = targetActive;
        product.DeactivationReason = product.IsActive ? null : trimmedReason;
        product.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.LogAsync(admin.Id, admin.Email!, "Product", product.Id.ToString(), product.IsActive ? "Reactivate" : "Deactivate", trimmedReason);
        return new AdminActionResult(true, true, product.IsActive ? "Ürün yeniden aktifleştirildi." : "Ürün pasif duruma alındı.");
    }

    public async Task<AdminActionResult> ToggleUserActiveAsync(string userId, bool? makeActive, string? reason, ApplicationUser admin)
    {
        var target = await _userManager.FindByIdAsync(userId);
        if (target is null) return new AdminActionResult(false, false, null);

        if (target.Id == admin.Id)
            return new AdminActionResult(true, false, "Kendi yönetici hesabınızı pasif yapamazsınız.");

        var targetActive = makeActive ?? !target.IsActive;
        if (target.IsActive == targetActive)
            return new AdminActionResult(true, true, target.IsActive ? "Hesap zaten aktif." : "Hesap zaten pasif.");

        var trimmedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        target.IsActive = targetActive;
        target.SuspensionReason = target.IsActive ? null : trimmedReason;
        target.SuspendedAtUtc = target.IsActive ? null : DateTime.UtcNow;
        await _userManager.UpdateSecurityStampAsync(target);
        await _userManager.UpdateAsync(target);

        await _audit.LogAsync(admin.Id, admin.Email!, "ApplicationUser", target.Id, target.IsActive ? "Reactivate" : "Deactivate", trimmedReason);
        return new AdminActionResult(true, true, target.IsActive ? "Hesap yeniden aktifleştirildi." : "Hesap pasif duruma alındı.");
    }

    public async Task<AdminActionResult> AddCategoryAsync(string name, string? slug, int? parentCategoryId, string? iconClass, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            return new AdminActionResult(true, false, "Kategori adı zorunludur.");

        var cleanName = name.Trim();
        var cleanSlug = string.IsNullOrWhiteSpace(slug)
            ? ProductService.GenerateSlug(cleanName)
            : ProductService.GenerateSlug(slug);

        var exists = await _db.ProductCategories.AnyAsync(c =>
            c.Slug == cleanSlug || c.Name.ToLower() == cleanName.ToLower());
        if (exists)
            return new AdminActionResult(true, false, $"'{cleanName}' kategorisi zaten mevcut.");

        if (parentCategoryId.HasValue && !await _db.ProductCategories.AnyAsync(c => c.Id == parentCategoryId.Value && c.ParentCategoryId == null))
            return new AdminActionResult(true, false, "Seçilen üst kategori bulunamadı.");

        _db.ProductCategories.Add(new ProductCategory
        {
            ParentCategoryId = parentCategoryId,
            Name = cleanName,
            Slug = cleanSlug,
            IconClass = string.IsNullOrWhiteSpace(iconClass) ? "bi-box-seam" : iconClass.Trim(),
            Description = description?.Trim(),
            IsActive = true,
            DisplayOrder = await _db.ProductCategories.CountAsync(c => c.ParentCategoryId == parentCategoryId) + 1
        });

        try
        {
            await _db.SaveChangesAsync();
            return new AdminActionResult(true, true, $"'{cleanName}' kategorisi eklendi.");
        }
        catch (DbUpdateException)
        {
            return new AdminActionResult(true, false, "Bu kategori zaten kayıtlı.");
        }
    }

    public async Task<AdminActionResult> ToggleCategoryActiveAsync(int categoryId, bool? makeActive)
    {
        var category = await _db.ProductCategories.FindAsync(categoryId);
        if (category is null) return new AdminActionResult(false, false, null);

        var targetActive = makeActive ?? !category.IsActive;
        if (category.IsActive == targetActive)
            return new AdminActionResult(true, true, category.IsActive ? $"'{category.Name}' kategorisi zaten aktif." : $"'{category.Name}' kategorisi zaten pasif.");

        category.IsActive = targetActive;
        await _db.SaveChangesAsync();
        return new AdminActionResult(true, true, category.IsActive
            ? $"'{category.Name}' kategorisi aktifleştirildi."
            : $"'{category.Name}' kategorisi pasif duruma alındı. Mevcut ürünler korunur.");
    }

    public async Task<AdminActionResult> AddUnitAsync(string name, string symbol)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(symbol))
            return new AdminActionResult(true, false, "Birim adı ve sembolü zorunludur.");

        var cleanName = name.Trim();
        var cleanSymbol = symbol.Trim().ToLowerInvariant();
        var exists = await _db.MeasurementUnits.AnyAsync(u =>
            u.Symbol.ToLower() == cleanSymbol || u.Name.ToLower() == cleanName.ToLower());
        if (exists)
            return new AdminActionResult(true, false, $"'{cleanName} ({cleanSymbol})' birimi zaten mevcut.");

        _db.MeasurementUnits.Add(new MeasurementUnit
        {
            Name = cleanName,
            Symbol = cleanSymbol,
            IsActive = true
        });
        try
        {
            await _db.SaveChangesAsync();
            return new AdminActionResult(true, true, $"'{cleanName} ({cleanSymbol})' ölçü birimi eklendi.");
        }
        catch (DbUpdateException)
        {
            return new AdminActionResult(true, false, "Bu ölçü birimi zaten kayıtlı.");
        }
    }

    public async Task<AdminActionResult> ToggleUnitActiveAsync(int unitId, bool? makeActive)
    {
        var unit = await _db.MeasurementUnits.FindAsync(unitId);
        if (unit is null) return new AdminActionResult(false, false, null);

        var targetActive = makeActive ?? !unit.IsActive;
        if (unit.IsActive == targetActive)
            return new AdminActionResult(true, true, unit.IsActive ? $"'{unit.Name}' birimi zaten aktif." : $"'{unit.Name}' birimi zaten pasif.");

        unit.IsActive = targetActive;
        await _db.SaveChangesAsync();
        return new AdminActionResult(true, true, unit.IsActive
            ? $"'{unit.Name}' birimi aktifleştirildi."
            : $"'{unit.Name}' birimi pasif duruma alındı. Mevcut ürünler korunur.");
    }

    public async Task<AdminActionResult> DevShiftCampaignHoursAsync(int campaignId, int shiftHoursBack, string reason, ApplicationUser admin)
    {
        if (shiftHoursBack <= 0 || shiftHoursBack > 240)
            return new AdminActionResult(true, false, "Geçerli bir saat değeri giriniz (1–240).");

        var campaign = await _db.Campaigns.FindAsync(campaignId);
        if (campaign is null) return new AdminActionResult(false, false, null);

        campaign.StartTimeUtc = campaign.StartTimeUtc.AddHours(-shiftHoursBack);
        await _db.SaveChangesAsync();

        await _lifecycleService.ProcessCampaignAsync(campaign.Id);
        await _audit.LogAsync(admin.Id, admin.Email!, "Campaign", campaign.Id.ToString(), $"DevTimeShift:-{shiftHoursBack}h",
            string.IsNullOrWhiteSpace(reason) ? "Geliştirme zaman kaydırma testi" : reason.Trim());

        return new AdminActionResult(true, true, $"[DEV] Kampanya #{campaign.Id} başlangıç zamanı {shiftHoursBack} saat geri alındı ve yaşam döngüsü çalıştırıldı.");
    }

    private async Task AddNotificationIfNotDuplicateAsync(string userId, NotificationType type, string title, string message, string targetUrl)
    {
        var dupSince = DateTime.UtcNow.AddSeconds(-30);
        var hasDuplicate = await _db.Notifications.AnyAsync(n =>
            n.UserId == userId &&
            n.Type == type &&
            n.Title == title &&
            n.Message == message &&
            n.CreatedAtUtc >= dupSince);

        if (!hasDuplicate)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = userId,
                Type = type,
                Title = title,
                Message = message,
                TargetUrl = targetUrl,
                CreatedAtUtc = DateTime.UtcNow
            });
        }
    }
}
