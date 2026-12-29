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
    private readonly DiscountService _discountService;
    private readonly CampaignLifecycleService _lifecycleService;

    public HomeController(
        ApplicationDbContext db,
        DiscountService discountService,
        CampaignLifecycleService lifecycleService)
    {
        _db = db;
        _discountService = discountService;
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
        var activeCampaignsQuery = _db.Campaigns
            .AsNoTracking()
            .Include(c => c.Product).ThenInclude(p => p.Category)
            .Include(c => c.Product).ThenInclude(p => p.Images)
            .Include(c => c.SellerBusinessProfile).ThenInclude(s => s.User)
            .Include(c => c.MeasurementUnit)
            .Include(c => c.DiscountTiers)
            .Include(c => c.Orders)
            .Where(c => c.Status == CampaignStatus.Active);

        if (!string.IsNullOrEmpty(currentUserId))
            activeCampaignsQuery = activeCampaignsQuery.Where(c => c.SellerBusinessProfile.UserId != currentUserId);

        var activeCampaigns = await activeCampaignsQuery.ToListAsync();

        var cards = activeCampaigns.Select(c => MapToCard(c, now)).ToList();

        var vm = new HomeIndexViewModel
        {
            Categories = categories,
            FeaturedCampaigns = activeCampaigns.OrderByDescending(c => c.IsFeatured).ThenByDescending(c => c.CreatedAtUtc).Select(c => MapToCard(c, now)).Take(4).ToList(),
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

    private CampaignCardViewModel MapToCard(Campaign c, DateTime now)
    {
        var paidOrders = c.Orders
            .Where(o => o.Status is OrderStatus.Paid or OrderStatus.Processing or OrderStatus.Shipped or OrderStatus.Delivered or OrderStatus.Completed or OrderStatus.Disputed)
            .ToList();

        var paidVolume = paidOrders.Sum(o => o.Quantity);
        var highestVolume = _discountService.GetHighestTierVolume(c.DiscountTiers);
        var highestDiscount = _discountService.GetHighestTierDiscount(c.BaseDiscount, c.DiscountTiers);
        var progress = _discountService.CalculateProgressPercent(paidVolume, highestVolume);
        var primaryImg = ImageHelper.GetPrimaryProductImageUrl(c.Product);

        return new CampaignCardViewModel
        {
            Id = c.Id,
            Title = c.Title,
            ProductName = c.Product.Name,
            CategoryName = c.Product.Category.Name,
            SupplierName = c.SellerBusinessProfile.CompanyName,
            UnitSymbol = c.MeasurementUnit.Symbol,
            ImageUrl = primaryImg,
            ReferencePrice = c.Product.ReferenceUnitPrice,
            CampaignUnitPrice = c.CampaignUnitPrice,
            BaseDiscount = c.BaseDiscount,
            BaseDiscountPrice = CurrencyHelper.CalculateAmount(1, c.CampaignUnitPrice, c.BaseDiscount),
            HighestTierDiscount = highestDiscount,
            HighestTierPrice = CurrencyHelper.CalculateAmount(1, c.CampaignUnitPrice, highestDiscount),
            PaidVolume = paidVolume,
            HighestTierVolume = highestVolume,
            ProgressPercent = progress,
            ProgressCssClass = _discountService.GetProgressBarCssClass(progress),
            PaidBuyerCount = paidOrders.Select(o => o.BusinessProfileId).Distinct().Count(),
            StockRemaining = Math.Max(0, c.AvailableStock - paidVolume),
            MinPurchaseQuantity = c.MinPurchaseQuantity,
            Status = c.Status,
            Phase = _discountService.GetCampaignPhase(c, now),
            StartTimeUtc = c.StartTimeUtc,
            EndTimeUtc = c.EndTimeUtc,
            IsProductActive = c.Product.IsActive,
            IsSellerActive = c.SellerBusinessProfile.User.IsActive
        };
    }
}
