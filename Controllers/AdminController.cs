using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using BatchBuy.Services;
using BatchBuy.ViewModels;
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
    private readonly AdminGovernanceService _governance;
    private readonly DevCampaignToolsService _devTools;
    private readonly DisputeRefundService _disputeRefundService;
    private readonly IWebHostEnvironment _env;

    public AdminController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        AdminGovernanceService governance,
        DevCampaignToolsService devTools,
        DisputeRefundService disputeRefundService,
        IWebHostEnvironment env)
    {
        _db = db;
        _userManager = userManager;
        _governance = governance;
        _devTools = devTools;
        _disputeRefundService = disputeRefundService;
        _env = env;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var approvedSellerBusinessIds = await _db.SellerApplications
            .Where(a => a.Status == SellerApplicationStatus.Approved)
            .Select(a => a.BusinessProfileId)
            .Distinct()
            .ToListAsync();

        var sellerUserIds = await _db.BusinessProfiles
            .Where(b => approvedSellerBusinessIds.Contains(b.Id))
            .Select(b => b.UserId)
            .Distinct()
            .ToListAsync();

        var allUsers = await _userManager.Users
            .Include(u => u.BusinessProfile)
            .OrderBy(u => u.Email)
            .ToListAsync();

        var buyerUsers = allUsers
            .Where(u => !sellerUserIds.Contains(u.Id) && !string.Equals(u.Email, User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var pendingVerifications = await _db.BusinessProfiles
            .Include(b => b.User)
            .Include(b => b.VerificationDocuments)
            .Where(b => b.VerificationStatus != VerificationStatus.Approved)
            .OrderByDescending(b => b.CreatedAtUtc)
            .ToListAsync();

        var pendingSellerApps = await _db.SellerApplications
            .Include(a => a.BusinessProfile).ThenInclude(b => b.User)
            .Include(a => a.BusinessProfile).ThenInclude(b => b.VerificationDocuments)
            .Where(a => a.Status != SellerApplicationStatus.Approved)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync();

        var sellerBusinesses = await _db.BusinessProfiles
            .Include(b => b.User)
            .Include(b => b.Products)
            .Include(b => b.Campaigns)
            .Where(b => approvedSellerBusinessIds.Contains(b.Id))
            .OrderBy(b => b.CompanyName)
            .ToListAsync();

        var orderStats = await _db.CampaignOrders
            .Where(o => approvedSellerBusinessIds.Contains(o.Campaign.SellerBusinessProfileId))
            .Select(o => new
            {
                SellerId = o.Campaign.SellerBusinessProfileId,
                o.Quantity,
                o.InitialAmountPaid,
                HasPaid = o.Payments.Any(p => p.Status == PaymentStatus.PaidAndHeld || p.Status == PaymentStatus.ReleasePending || p.Status == PaymentStatus.ReleasedToSeller),
                IsReleasePending = o.Payments.Any(p => p.Status == PaymentStatus.ReleasePending),
                HasOpenDispute = o.Dispute != null && (o.Dispute.Status == DisputeStatus.Open || o.Dispute.Status == DisputeStatus.UnderReview)
            })
            .ToListAsync();

        var sellerSummaries = sellerBusinesses.Select(b =>
        {
            var stats = orderStats.Where(s => s.SellerId == b.Id).ToList();
            return new AdminSellerSummaryViewModel
            {
                BusinessProfileId = b.Id,
                UserId = b.UserId,
                CompanyName = b.CompanyName,
                BusinessType = b.BusinessType,
                Email = b.User.Email ?? b.BusinessEmail,
                Phone = b.BusinessPhone,
                UserIsActive = b.User.IsActive,
                VerificationStatus = b.VerificationStatus,
                ProductCount = b.Products.Count,
                ActiveCampaignCount = b.Campaigns.Count(c => c.Status == CampaignStatus.Active),
                TotalCampaignCount = b.Campaigns.Count,
                TotalStock = b.Campaigns.Sum(c => c.AvailableStock),
                SoldQuantity = b.Campaigns.Sum(c => c.TotalPaidQuantity),
                TotalRevenue = stats.Where(s => s.HasPaid).Sum(s => s.InitialAmountPaid),
                PendingReleaseCount = stats.Count(s => s.IsReleasePending),
                OpenDisputeCount = stats.Count(s => s.HasOpenDispute),
                CreatedAtUtc = b.CreatedAtUtc
            };
        }).ToList();

        ViewBag.TotalSellers = sellerSummaries.Count;
        ViewBag.TotalBuyers = buyerUsers.Count;
        ViewBag.ActiveCampaigns = await _db.Campaigns.CountAsync(c => c.Status == CampaignStatus.Active);
        ViewBag.PendingApplicationsCount = pendingVerifications.Count + pendingSellerApps.Count;
        ViewBag.PendingVerifications = pendingVerifications;
        ViewBag.PendingSellerApps = pendingSellerApps;
        ViewBag.SellerSummaries = sellerSummaries;
        ViewBag.BuyerUsers = buyerUsers;
        ViewBag.Categories = await _db.ProductCategories
            .Include(c => c.ParentCategory)
            .OrderBy(c => c.ParentCategoryId.HasValue)
            .ThenBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync();
        ViewBag.Units = await _db.MeasurementUnits.OrderBy(u => u.Name).ToListAsync();
        ViewBag.Inquiries = await _db.CorporateInquiries.OrderByDescending(i => i.CreatedAtUtc).Take(30).ToListAsync();
        ViewBag.AuditLogs = await _db.AdminActionLogs.OrderByDescending(l => l.CreatedAtUtc).Take(50).ToListAsync();
        ViewBag.IsDevelopment = _env.IsDevelopment();

        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Seller(int id, string tab = "ozet")
    {
        var business = await _db.BusinessProfiles
            .Include(b => b.User)
            .Include(b => b.Addresses)
            .Include(b => b.VerificationDocuments)
            .Include(b => b.SellerApplications)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (business is null) return NotFound();

        var products = await _db.Products
            .Include(p => p.Category).ThenInclude(c => c.ParentCategory)
            .Include(p => p.MeasurementUnit)
            .Include(p => p.Images)
            .Where(p => p.SellerBusinessProfileId == id)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync();

        var campaigns = await _db.Campaigns
            .Include(c => c.Product).ThenInclude(p => p.Images)
            .Include(c => c.MeasurementUnit)
            .Where(c => c.SellerBusinessProfileId == id)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync();

        var orders = await _db.CampaignOrders
            .Include(o => o.Campaign)
            .Include(o => o.BusinessProfile)
            .Include(o => o.Payments)
            .Include(o => o.CashbackTransaction)
            .Include(o => o.RefundTransactions)
            .Where(o => o.Campaign.SellerBusinessProfileId == id)
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync();

        var pendingPayments = await _db.Payments
            .Include(p => p.CampaignOrder).ThenInclude(o => o.Campaign)
            .Include(p => p.CampaignOrder).ThenInclude(o => o.BusinessProfile)
            .Include(p => p.CampaignOrder).ThenInclude(o => o.CashbackTransaction)
            .Include(p => p.CampaignOrder).ThenInclude(o => o.RefundTransactions)
            .Where(p => p.CampaignOrder.Campaign.SellerBusinessProfileId == id && p.Status == PaymentStatus.ReleasePending)
            .OrderByDescending(p => p.AttemptedAtUtc)
            .ToListAsync();

        var disputes = await _db.Disputes
            .Include(d => d.CampaignOrder).ThenInclude(o => o.Campaign)
            .Include(d => d.CampaignOrder).ThenInclude(o => o.BusinessProfile)
            .Include(d => d.SellerResponse)
            .Include(d => d.Attachments)
            .Where(d => d.CampaignOrder.Campaign.SellerBusinessProfileId == id)
            .OrderByDescending(d => d.Status == DisputeStatus.Open || d.Status == DisputeStatus.UnderReview)
            .ThenByDescending(d => d.CreatedAtUtc)
            .ToListAsync();

        var productIdStrings = products.Select(p => p.Id.ToString()).ToHashSet();
        var campaignIdStrings = campaigns.Select(c => c.Id.ToString()).ToHashSet();
        var appIdStrings = business.SellerApplications.Select(a => a.Id.ToString()).ToHashSet();
        var paymentIdStrings = orders.SelectMany(o => o.Payments).Select(p => p.Id.ToString()).ToHashSet();
        var disputeIdStrings = disputes.Select(d => d.Id.ToString()).ToHashSet();
        var bizIdString = business.Id.ToString();

        var recentLogs = await _db.AdminActionLogs
            .OrderByDescending(l => l.CreatedAtUtc)
            .Take(200)
            .ToListAsync();

        var sellerLogs = recentLogs.Where(l =>
            (l.TargetType == "BusinessProfile" && l.TargetId == bizIdString) ||
            (l.TargetType == "ApplicationUser" && l.TargetId == business.UserId) ||
            (l.TargetType == "SellerApplication" && appIdStrings.Contains(l.TargetId)) ||
            (l.TargetType == "Product" && productIdStrings.Contains(l.TargetId)) ||
            (l.TargetType == "Campaign" && campaignIdStrings.Contains(l.TargetId)) ||
            (l.TargetType == "Payment" && paymentIdStrings.Contains(l.TargetId)) ||
            (l.TargetType == "Dispute" && disputeIdStrings.Contains(l.TargetId)))
            .ToList();

        var allowedTabs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "ozet", "kampanyalar", "urunler", "satislar", "sikayetler", "gecmis" };
        var activeTab = allowedTabs.Contains(tab) ? tab.ToLowerInvariant() : "ozet";

        var vm = new AdminSellerDetailViewModel
        {
            Business = business,
            ActiveTab = activeTab,
            IsDevelopment = _env.IsDevelopment(),
            ActiveCampaignCount = campaigns.Count(c => c.Status == CampaignStatus.Active),
            TotalSoldQuantity = campaigns.Sum(c => c.TotalPaidQuantity),
            TotalRevenue = orders
                .Where(o => o.Payments.Any(p => p.Status == PaymentStatus.PaidAndHeld || p.Status == PaymentStatus.ReleasePending || p.Status == PaymentStatus.ReleasedToSeller))
                .Sum(o => o.InitialAmountPaid),
            PendingReleaseCount = pendingPayments.Count,
            OpenDisputeCount = disputes.Count(d => d.Status == DisputeStatus.Open || d.Status == DisputeStatus.UnderReview),
            Products = products,
            Campaigns = campaigns,
            Orders = orders,
            PendingPayments = pendingPayments,
            Disputes = disputes,
            AuditLogs = sellerLogs
        };

        return View(vm);
    }

    private IActionResult RedirectBack(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewVerification(int businessProfileId, VerificationStatus status, string? reason)
    {
        var admin = await _userManager.GetUserAsync(User);
        if (admin is null) return NotFound();

        var result = await _governance.ReviewVerificationAsync(businessProfileId, status, reason, admin);
        if (!result.Found) return NotFound();

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewSellerApplication(int applicationId, SellerApplicationStatus status, string? reason)
    {
        var admin = await _userManager.GetUserAsync(User);
        if (admin is null) return NotFound();

        var result = await _governance.ReviewSellerApplicationAsync(applicationId, status, reason, admin);
        if (!result.Found) return NotFound();

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFeatured(int campaignId)
    {
        var result = await _governance.ToggleFeaturedAsync(campaignId);
        if (!result.Found) return NotFound();

        TempData["SuccessMessage"] = result.IsFeatured ? "Kampanya öne çıkarıldı." : "Kampanya öne çıkanlardan kaldırıldı.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFeaturedAjax(int campaignId)
    {
        var result = await _governance.ToggleFeaturedAsync(campaignId);
        if (!result.Found)
            return NotFound(new { success = false, message = "Kampanya bulunamadı." });

        return Json(new
        {
            success = true,
            isFeatured = result.IsFeatured,
            label = result.Label
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelCampaign(int campaignId, string? reason, string? returnUrl)
    {
        var admin = await _userManager.GetUserAsync(User);
        if (admin is null) return Challenge();

        var result = await _disputeRefundService.CancelCampaignByAdminOrSellerAsync(
            campaignId, admin.Id, admin.Email!, isAdmin: true, sellerBusinessProfileId: null, reason);

        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectBack(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReleasePayment(int paymentId, string? reason, string? returnUrl)
    {
        var admin = await _userManager.GetUserAsync(User);
        if (admin is null) return Challenge();

        var result = await _disputeRefundService.ReleaseSellerPaymentAsync(paymentId, admin.Id, admin.Email!, reason);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectBack(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveDispute(int disputeId, DisputeStatus resolution, decimal? partialRefundAmount, string? reason, string? returnUrl)
    {
        var admin = await _userManager.GetUserAsync(User);
        if (admin is null) return Challenge();

        var result = await _disputeRefundService.ResolveDisputeAsync(disputeId, admin.Id, admin.Email!, resolution, partialRefundAmount, reason);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectBack(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleProductActive(int productId, bool? makeActive, string? reason, string? returnUrl)
    {
        var admin = await _userManager.GetUserAsync(User);
        if (admin is null) return NotFound();

        var result = await _governance.ToggleProductActiveAsync(productId, makeActive, reason, admin);
        if (!result.Found) return NotFound();

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectBack(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserActive(string userId, bool? makeActive, string? reason, string? returnUrl)
    {
        var admin = await _userManager.GetUserAsync(User);
        if (admin is null) return NotFound();

        var result = await _governance.ToggleUserActiveAsync(userId, makeActive, reason, admin);
        if (!result.Found) return NotFound();

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectBack(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCategory(string name, string? slug, int? parentCategoryId, string? iconClass, string? description)
    {
        var result = await _governance.AddCategoryAsync(name, slug, parentCategoryId, iconClass, description);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCategoryActive(int categoryId, bool? makeActive)
    {
        var result = await _governance.ToggleCategoryActiveAsync(categoryId, makeActive);
        if (!result.Found) return NotFound();

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddUnit(string name, string symbol)
    {
        var result = await _governance.AddUnitAsync(name, symbol);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUnitActive(int unitId, bool? makeActive)
    {
        var result = await _governance.ToggleUnitActiveAsync(unitId, makeActive);
        if (!result.Found) return NotFound();

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // Development-only time-shift helper for demonstrating Day 2, expiry, settlement & auto-completion
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DevShiftCampaignHours(int campaignId, int shiftHoursBack, string reason, string? returnUrl)
    {
        if (!_env.IsDevelopment())
            return NotFound();

        var admin = await _userManager.GetUserAsync(User);
        if (admin is null) return NotFound();

        var result = await _devTools.ShiftCampaignHoursBackAsync(campaignId, shiftHoursBack, reason, admin);
        if (!result.Found) return NotFound();

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectBack(returnUrl);
    }
}
