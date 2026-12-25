using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using BatchBuy.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AuditLogService _audit;
    private readonly DisputeRefundService _disputeRefundService;
    private readonly CampaignLifecycleService _lifecycleService;
    private readonly IWebHostEnvironment _env;

    public AdminController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        AuditLogService audit,
        DisputeRefundService disputeRefundService,
        CampaignLifecycleService lifecycleService,
        IWebHostEnvironment env)
    {
        _db = db;
        _userManager = userManager;
        _audit = audit;
        _disputeRefundService = disputeRefundService;
        _lifecycleService = lifecycleService;
        _env = env;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewBag.PendingVerifications = await _db.BusinessProfiles.CountAsync(b => b.VerificationStatus == VerificationStatus.Pending);
        ViewBag.PendingSellerApps = await _db.SellerApplications.CountAsync(a => a.Status == SellerApplicationStatus.Pending);
        ViewBag.ActiveCampaigns = await _db.Campaigns.CountAsync(c => c.Status == CampaignStatus.Active);
        ViewBag.OpenDisputes = await _db.Disputes.CountAsync(d => d.Status == DisputeStatus.Open || d.Status == DisputeStatus.UnderReview);
        ViewBag.ReleasePendingCount = await _db.Payments.CountAsync(p => p.Status == PaymentStatus.ReleasePending);
        ViewBag.CorporateInquiriesCount = await _db.CorporateInquiries.CountAsync();
        ViewBag.IsDevelopment = _env.IsDevelopment();

        ViewBag.Verifications = await _db.BusinessProfiles
            .Include(b => b.User)
            .Include(b => b.VerificationDocuments)
            .OrderByDescending(b => b.VerificationStatus == VerificationStatus.Pending)
            .ThenByDescending(b => b.CreatedAtUtc)
            .ToListAsync();

        ViewBag.SellerApplications = await _db.SellerApplications
            .Include(a => a.BusinessProfile).ThenInclude(b => b.User)
            .Include(a => a.BusinessProfile).ThenInclude(b => b.VerificationDocuments)
            .OrderByDescending(a => a.Status == SellerApplicationStatus.Pending)
            .ThenByDescending(a => a.CreatedAtUtc)
            .ToListAsync();

        ViewBag.Campaigns = await _db.Campaigns
            .Include(c => c.Product)
            .Include(c => c.SellerBusinessProfile)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync();

        ViewBag.PendingPayments = await _db.Payments
            .Include(p => p.CampaignOrder).ThenInclude(o => o.Campaign)
            .Include(p => p.CampaignOrder).ThenInclude(o => o.BusinessProfile)
            .Include(p => p.CampaignOrder).ThenInclude(o => o.CashbackTransaction)
            .Include(p => p.CampaignOrder).ThenInclude(o => o.RefundTransactions)
            .Where(p => p.Status == PaymentStatus.ReleasePending)
            .OrderByDescending(p => p.AttemptedAtUtc)
            .ToListAsync();

        ViewBag.Disputes = await _db.Disputes
            .Include(d => d.CampaignOrder).ThenInclude(o => o.Campaign)
            .Include(d => d.CampaignOrder).ThenInclude(o => o.BusinessProfile)
            .Include(d => d.SellerResponse)
            .Include(d => d.Attachments)
            .OrderByDescending(d => d.Status == DisputeStatus.Open || d.Status == DisputeStatus.UnderReview)
            .ThenByDescending(d => d.CreatedAtUtc)
            .ToListAsync();

        ViewBag.Products = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.SellerBusinessProfile)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync();

        ViewBag.Categories = await _db.ProductCategories
            .Include(c => c.ParentCategory)
            .OrderBy(c => c.ParentCategoryId.HasValue)
            .ThenBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync();
        ViewBag.Units = await _db.MeasurementUnits.OrderBy(u => u.Name).ToListAsync();
        ViewBag.Inquiries = await _db.CorporateInquiries.OrderByDescending(i => i.CreatedAtUtc).Take(30).ToListAsync();
        ViewBag.AuditLogs = await _db.AdminActionLogs.OrderByDescending(l => l.CreatedAtUtc).Take(50).ToListAsync();
        ViewBag.Users = await _userManager.Users.Include(u => u.BusinessProfile).OrderBy(u => u.Email).ToListAsync();

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewVerification(int businessProfileId, VerificationStatus status, string? reason)
    {
        var biz = await _db.BusinessProfiles.FirstOrDefaultAsync(b => b.Id == businessProfileId);
        var admin = await _userManager.GetUserAsync(User);
        if (biz is null || admin is null) return NotFound();

        var trimmedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (biz.VerificationStatus == status && biz.VerificationReviewNote == trimmedReason)
        {
            TempData["SuccessMessage"] = "Doğrulama durumu zaten güncel.";
            return RedirectToAction(nameof(Index));
        }
        biz.VerificationStatus = status;
        biz.VerificationReviewNote = trimmedReason;
        biz.VerificationReviewedByUserId = admin.Id;
        biz.VerificationReviewedAtUtc = DateTime.UtcNow;

        _db.Notifications.Add(new Notification
        {
            UserId = biz.UserId,
            Type = NotificationType.VerificationUpdated,
            Title = "İşletme Doğrulama Durumu Güncellendi",
            Message = trimmedReason is null
                ? $"Doğrulama durumunuz: {status.ToTurkishLabel()}."
                : $"Doğrulama durumunuz: {status.ToTurkishLabel()}. Not: {trimmedReason}",
            TargetUrl = "/Business/Profile",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        await _audit.LogAsync(admin.Id, admin.Email!, "BusinessProfile", biz.Id.ToString(), $"Verification:{status}", trimmedReason);

        TempData["SuccessMessage"] = "İşletme doğrulama kararı kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewSellerApplication(int applicationId, SellerApplicationStatus status, string? reason)
    {
        var app = await _db.SellerApplications.Include(a => a.BusinessProfile).ThenInclude(b => b.User).FirstOrDefaultAsync(a => a.Id == applicationId);
        var admin = await _userManager.GetUserAsync(User);
        if (app is null || admin is null) return NotFound();

        var trimmedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (app.Status == status && app.ReviewNote == trimmedReason)
        {
            TempData["SuccessMessage"] = "Satıcı başvuru durumu zaten güncel.";
            return RedirectToAction(nameof(Index));
        }
        app.Status = status;
        app.ReviewNote = trimmedReason;
        app.ReviewedByUserId = admin.Id;
        app.ReviewedAtUtc = DateTime.UtcNow;

        if (status == SellerApplicationStatus.Approved)
        {
            if (!await _userManager.IsInRoleAsync(app.BusinessProfile.User, "Seller"))
            {
                await _userManager.AddToRoleAsync(app.BusinessProfile.User, "Seller");
            }
            if (app.BusinessProfile.VerificationStatus != VerificationStatus.Approved)
            {
                app.BusinessProfile.VerificationStatus = VerificationStatus.Approved;
                app.BusinessProfile.VerificationReviewedByUserId = admin.Id;
                app.BusinessProfile.VerificationReviewedAtUtc = DateTime.UtcNow;
            }
        }

        _db.Notifications.Add(new Notification
        {
            UserId = app.BusinessProfile.UserId,
            Type = NotificationType.VerificationUpdated,
            Title = "Satıcı Başvurusu Güncellendi",
            Message = trimmedReason is null
                ? $"Satıcı başvurunuz: {status.ToTurkishLabel()}."
                : $"Satıcı başvurunuz: {status.ToTurkishLabel()}. Not: {trimmedReason}",
            TargetUrl = "/Business/Profile",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        await _audit.LogAsync(admin.Id, admin.Email!, "SellerApplication", app.Id.ToString(), $"Review:{status}", trimmedReason);

        TempData["SuccessMessage"] = "Satıcı başvuru kararı kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFeatured(int campaignId)
    {
        var campaign = await _db.Campaigns.FindAsync(campaignId);
        if (campaign is null) return NotFound();
        campaign.IsFeatured = !campaign.IsFeatured;
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = campaign.IsFeatured ? "Kampanya öne çıkarıldı." : "Kampanya öne çıkanlardan kaldırıldı.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFeaturedAjax(int campaignId)
    {
        var campaign = await _db.Campaigns.FindAsync(campaignId);
        if (campaign is null)
            return NotFound(new { success = false, message = "Kampanya bulunamadı." });

        campaign.IsFeatured = !campaign.IsFeatured;
        await _db.SaveChangesAsync();

        return Json(new
        {
            success = true,
            isFeatured = campaign.IsFeatured,
            label = campaign.IsFeatured ? "Öne Çıkan" : "Normal"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelCampaign(int campaignId, string? reason)
    {
        var admin = await _userManager.GetUserAsync(User);
        if (admin is null) return Challenge();

        var result = await _disputeRefundService.CancelCampaignByAdminOrSellerAsync(
            campaignId, admin.Id, admin.Email!, isAdmin: true, sellerBusinessProfileId: null, reason);

        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReleasePayment(int paymentId, string? reason)
    {
        var admin = await _userManager.GetUserAsync(User);
        if (admin is null) return Challenge();

        var result = await _disputeRefundService.ReleaseSellerPaymentAsync(paymentId, admin.Id, admin.Email!, reason);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveDispute(int disputeId, DisputeStatus resolution, decimal? partialRefundAmount, string? reason)
    {
        var admin = await _userManager.GetUserAsync(User);
        if (admin is null) return Challenge();

        var result = await _disputeRefundService.ResolveDisputeAsync(disputeId, admin.Id, admin.Email!, resolution, partialRefundAmount, reason);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleProductActive(int productId, bool? makeActive, string? reason)
    {
        var admin = await _userManager.GetUserAsync(User);
        var product = await _db.Products.FindAsync(productId);
        if (admin is null || product is null) return NotFound();

        var targetActive = makeActive ?? !product.IsActive;
        if (product.IsActive == targetActive)
        {
            TempData["SuccessMessage"] = product.IsActive ? "Ürün zaten aktif." : "Ürün zaten pasif.";
            return RedirectToAction(nameof(Index));
        }

        var trimmedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        product.IsActive = targetActive;
        product.DeactivationReason = product.IsActive ? null : trimmedReason;
        product.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.LogAsync(admin.Id, admin.Email!, "Product", product.Id.ToString(), product.IsActive ? "Reactivate" : "Deactivate", trimmedReason);
        TempData["SuccessMessage"] = product.IsActive ? "Ürün yeniden aktifleştirildi." : "Ürün pasif duruma alındı.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserActive(string userId, bool? makeActive, string? reason)
    {
        var admin = await _userManager.GetUserAsync(User);
        var target = await _userManager.FindByIdAsync(userId);
        if (admin is null || target is null) return NotFound();

        if (target.Id == admin.Id)
        {
            TempData["ErrorMessage"] = "Kendi yönetici hesabınızı pasif yapamazsınız.";
            return RedirectToAction(nameof(Index));
        }

        var targetActive = makeActive ?? !target.IsActive;
        if (target.IsActive == targetActive)
        {
            TempData["SuccessMessage"] = target.IsActive ? "Hesap zaten aktif." : "Hesap zaten pasif.";
            return RedirectToAction(nameof(Index));
        }

        var trimmedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        target.IsActive = targetActive;
        target.SuspensionReason = target.IsActive ? null : trimmedReason;
        target.SuspendedAtUtc = target.IsActive ? null : DateTime.UtcNow;
        await _userManager.UpdateSecurityStampAsync(target);
        await _userManager.UpdateAsync(target);

        await _audit.LogAsync(admin.Id, admin.Email!, "ApplicationUser", target.Id, target.IsActive ? "Reactivate" : "Deactivate", trimmedReason);
        TempData["SuccessMessage"] = target.IsActive ? "Hesap yeniden aktifleştirildi." : "Hesap pasif duruma alındı.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCategory(string name, string? slug, int? parentCategoryId, string? iconClass, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["ErrorMessage"] = "Kategori adı zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        var cleanName = name.Trim();
        var cleanSlug = string.IsNullOrWhiteSpace(slug)
            ? SellerController.GenerateSlug(cleanName)
            : SellerController.GenerateSlug(slug);

        var exists = await _db.ProductCategories.AnyAsync(c =>
            c.Slug == cleanSlug || c.Name.ToLower() == cleanName.ToLower());
        if (exists)
        {
            TempData["ErrorMessage"] = $"'{cleanName}' kategorisi zaten mevcut.";
            return RedirectToAction(nameof(Index));
        }

        if (parentCategoryId.HasValue && !await _db.ProductCategories.AnyAsync(c => c.Id == parentCategoryId.Value && c.ParentCategoryId == null))
        {
            TempData["ErrorMessage"] = "Seçilen üst kategori bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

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
            TempData["SuccessMessage"] = $"'{cleanName}' kategorisi eklendi.";
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] = "Bu kategori zaten kayıtlı.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCategoryActive(int categoryId, bool? makeActive)
    {
        var category = await _db.ProductCategories.FindAsync(categoryId);
        if (category is null) return NotFound();

        var targetActive = makeActive ?? !category.IsActive;
        if (category.IsActive == targetActive)
        {
            TempData["SuccessMessage"] = category.IsActive ? $"'{category.Name}' kategorisi zaten aktif." : $"'{category.Name}' kategorisi zaten pasif.";
            return RedirectToAction(nameof(Index));
        }

        category.IsActive = targetActive;
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = category.IsActive
            ? $"'{category.Name}' kategorisi aktifleştirildi."
            : $"'{category.Name}' kategorisi pasif duruma alındı. Mevcut ürünler korunur.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddUnit(string name, string symbol)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(symbol))
        {
            TempData["ErrorMessage"] = "Birim adı ve sembolü zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        var cleanName = name.Trim();
        var cleanSymbol = symbol.Trim().ToLowerInvariant();
        var exists = await _db.MeasurementUnits.AnyAsync(u =>
            u.Symbol.ToLower() == cleanSymbol || u.Name.ToLower() == cleanName.ToLower());
        if (exists)
        {
            TempData["ErrorMessage"] = $"'{cleanName} ({cleanSymbol})' birimi zaten mevcut.";
            return RedirectToAction(nameof(Index));
        }

        _db.MeasurementUnits.Add(new MeasurementUnit
        {
            Name = cleanName,
            Symbol = cleanSymbol,
            IsActive = true
        });
        try
        {
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = $"'{cleanName} ({cleanSymbol})' ölçü birimi eklendi.";
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] = "Bu ölçü birimi zaten kayıtlı.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUnitActive(int unitId, bool? makeActive)
    {
        var unit = await _db.MeasurementUnits.FindAsync(unitId);
        if (unit is null) return NotFound();

        var targetActive = makeActive ?? !unit.IsActive;
        if (unit.IsActive == targetActive)
        {
            TempData["SuccessMessage"] = unit.IsActive ? $"'{unit.Name}' birimi zaten aktif." : $"'{unit.Name}' birimi zaten pasif.";
            return RedirectToAction(nameof(Index));
        }

        unit.IsActive = targetActive;
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = unit.IsActive
            ? $"'{unit.Name}' birimi aktifleştirildi."
            : $"'{unit.Name}' birimi pasif duruma alındı. Mevcut ürünler korunur.";
        return RedirectToAction(nameof(Index));
    }

    // Development-only time-shift helper for demonstrating Day 2, expiry, settlement & auto-completion
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DevShiftCampaignHours(int campaignId, int shiftHoursBack, string reason)
    {
        if (!_env.IsDevelopment())
            return NotFound();

        if (shiftHoursBack <= 0 || shiftHoursBack > 240)
        {
            TempData["ErrorMessage"] = "Geçerli bir saat değeri giriniz (1–240).";
            return RedirectToAction(nameof(Index));
        }

        var admin = await _userManager.GetUserAsync(User);
        var campaign = await _db.Campaigns.FindAsync(campaignId);
        if (admin is null || campaign is null) return NotFound();

        campaign.StartTimeUtc = campaign.StartTimeUtc.AddHours(-shiftHoursBack);
        await _db.SaveChangesAsync();

        await _lifecycleService.ProcessCampaignAsync(campaign.Id);
        await _audit.LogAsync(admin.Id, admin.Email!, "Campaign", campaign.Id.ToString(), $"DevTimeShift:-{shiftHoursBack}h", string.IsNullOrWhiteSpace(reason) ? "Geliştirme zaman kaydırma testi" : reason.Trim());

        TempData["SuccessMessage"] = $"[DEV] Kampanya #{campaign.Id} başlangıç zamanı {shiftHoursBack} saat geri alındı ve yaşam döngüsü çalıştırıldı.";
        return RedirectToAction(nameof(Index));
    }
}
