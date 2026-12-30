using System.Diagnostics;
using System.Security.Claims;
using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using BatchBuy.Services;
using BatchBuy.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly CampaignQueryService _campaignQuery;
    private readonly CampaignLifecycleService _lifecycleService;

    public HomeController(
        ApplicationDbContext db,
        CampaignQueryService campaignQuery,
        CampaignLifecycleService lifecycleService)
    {
        _db = db;
        _campaignQuery = campaignQuery;
        _lifecycleService = lifecycleService;
    }

    public async Task<IActionResult> Index()
    {
        await _lifecycleService.ProcessAllAsync();

        var now = DateTime.UtcNow;
        var categories = await _db.ProductCategories
            .AsNoTracking()
            .Where(c => c.IsActive && c.ParentCategoryId == null)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync();

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var activeCampaignsQuery = _campaignQuery.QueryCampaignsWithDetails()
            .Where(c => c.Status == CampaignStatus.Active);

        if (!string.IsNullOrEmpty(currentUserId))
            activeCampaignsQuery = activeCampaignsQuery.Where(c => c.SellerBusinessProfile.UserId != currentUserId);

        var activeCampaigns = await activeCampaignsQuery.ToListAsync();

        var cards = _campaignQuery.MapToCards(activeCampaigns, now);

        var vm = new HomeIndexViewModel
        {
            Categories = categories,
            FeaturedCampaigns = _campaignQuery.MapToCards(
                activeCampaigns.OrderByDescending(c => c.IsFeatured).ThenByDescending(c => c.CreatedAtUtc).Take(4), now),
            ClosingSoonCampaigns = cards.Where(c => c.EndTimeUtc <= now.AddHours(48)).OrderBy(c => c.EndTimeUtc).Take(4).ToList(),
            PopularCampaigns = cards.OrderByDescending(c => c.PaidBuyerCount).ThenByDescending(c => c.PaidVolume).Take(4).ToList()
        };

        return View(vm);
    }

    public async Task<IActionResult> Categories()
    {
        var categories = await _db.ProductCategories
            .AsNoTracking()
            .Where(c => c.IsActive && c.ParentCategoryId == null)
            .Include(c => c.Products)
            .Include(c => c.SubCategories.Where(sc => sc.IsActive))
                .ThenInclude(sc => sc.Products)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync();
        return View(categories);
    }

    public IActionResult HowItWorks() => View();

    [HttpGet]
    public IActionResult Corporate() => View(new CorporateInquiryViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Corporate(CorporateInquiryViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        _db.CorporateInquiries.Add(new CorporateInquiry
        {
            CompanyName = model.CompanyName.Trim(),
            ContactName = model.ContactName.Trim(),
            Email = model.Email.Trim(),
            Phone = model.Phone.Trim(),
            ProductInterest = model.ProductInterest.Trim(),
            EstimatedVolume = model.EstimatedVolume.Trim(),
            Message = model.Message.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = "Kurumsal talebiniz başarıyla alındı ve yönetici paneline iletildi.";
        return RedirectToAction(nameof(Corporate));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
