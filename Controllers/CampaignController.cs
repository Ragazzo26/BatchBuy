using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using BatchBuy.Services;
using BatchBuy.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Controllers;

public class CampaignController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly DiscountService _discountService;
    private readonly CampaignLifecycleService _lifecycleService;
    private readonly UserManager<ApplicationUser> _userManager;

    public CampaignController(
        ApplicationDbContext db,
        DiscountService discountService,
        CampaignLifecycleService lifecycleService,
        UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _discountService = discountService;
        _lifecycleService = lifecycleService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, int? categoryId, int? supplierId, string sort = "endingSoon")
    {
        await _lifecycleService.ProcessAllAsync();

        var now = DateTime.UtcNow;
        var categories = await _db.ProductCategories
            .AsNoTracking()
            .Include(c => c.ParentCategory)
            .Where(c => c.IsActive)
            .OrderBy(c => c.ParentCategory != null ? c.ParentCategory.DisplayOrder : c.DisplayOrder)
            .ThenBy(c => c.ParentCategoryId.HasValue)
            .ThenBy(c => c.Name)
            .ToListAsync();
        var currentUserId = _userManager.GetUserId(User);
        var suppliersQuery = _db.Campaigns
            .AsNoTracking()
            .Where(c => c.Status == CampaignStatus.Active || c.Status == CampaignStatus.Scheduled);
        if (!string.IsNullOrEmpty(currentUserId))
            suppliersQuery = suppliersQuery.Where(c => c.SellerBusinessProfile.UserId != currentUserId);

        var suppliers = await suppliersQuery
            .Select(c => new { c.SellerBusinessProfileId, c.SellerBusinessProfile.CompanyName })
            .Distinct()
            .OrderBy(x => x.CompanyName)
            .ToListAsync();

        var query = _db.Campaigns
            .AsNoTracking()
            .Include(c => c.Product).ThenInclude(p => p.Category)
            .Include(c => c.Product).ThenInclude(p => p.Images)
            .Include(c => c.SellerBusinessProfile).ThenInclude(s => s.User)
            .Include(c => c.MeasurementUnit)
            .Include(c => c.DiscountTiers)
            .Include(c => c.Orders)
            .Where(c => c.Status == CampaignStatus.Active || c.Status == CampaignStatus.Scheduled);

        if (!string.IsNullOrEmpty(currentUserId))
            query = query.Where(c => c.SellerBusinessProfile.UserId != currentUserId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c =>
                c.Title.Contains(term) ||
                c.Product.Name.Contains(term) ||
                c.SellerBusinessProfile.CompanyName.Contains(term));
        }

        if (categoryId.HasValue)
            query = query.Where(c => c.Product.CategoryId == categoryId.Value || c.Product.Category.ParentCategoryId == categoryId.Value);

        if (supplierId.HasValue)
            query = query.Where(c => c.SellerBusinessProfileId == supplierId.Value);

        var all = await query.ToListAsync();

        var activeCards = all.Where(c => c.Status == CampaignStatus.Active).Select(c => MapToCard(c, now)).ToList();
        var scheduledCards = all.Where(c => c.Status == CampaignStatus.Scheduled).Select(c => MapToCard(c, now)).OrderBy(c => c.StartTimeUtc).ToList();

        activeCards = sort switch
        {
            "newest" => activeCards.OrderByDescending(c => c.StartTimeUtc).ToList(),
            "priceAsc" => activeCards.OrderBy(c => c.BaseDiscountPrice).ToList(),
            "popular" => activeCards.OrderByDescending(c => c.PaidBuyerCount).ThenByDescending(c => c.PaidVolume).ToList(),
            _ => activeCards.OrderBy(c => c.EndTimeUtc).ToList()
        };

        var vm = new CampaignListViewModel
        {
            Search = search,
            CategoryId = categoryId,
            SupplierId = supplierId,
            Sort = sort,
            Categories = categories,
            Suppliers = suppliers.Select(s => (s.SellerBusinessProfileId, s.CompanyName)).ToList(),
            ActiveCampaigns = activeCards,
            ScheduledCampaigns = scheduledCards
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        await _lifecycleService.ProcessCampaignAsync(id);

        var campaign = await _db.Campaigns
            .Include(c => c.Product).ThenInclude(p => p.Category)
            .Include(c => c.Product).ThenInclude(p => p.Images)
            .Include(c => c.SellerBusinessProfile).ThenInclude(s => s.User)
            .Include(c => c.MeasurementUnit)
            .Include(c => c.DiscountTiers)
            .Include(c => c.Orders)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (campaign is null)
            return NotFound();

        if (campaign.Status == CampaignStatus.Draft)
        {
            var userId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && campaign.SellerBusinessProfile.UserId != userId)
                return NotFound();
        }

        var now = DateTime.UtcNow;
        var paidOrders = campaign.Orders
            .Where(o => o.Status is OrderStatus.Paid or OrderStatus.Processing or OrderStatus.Shipped or OrderStatus.Delivered or OrderStatus.Completed or OrderStatus.Disputed)
            .ToList();

        var paidVolume = paidOrders.Sum(o => o.Quantity);
        var highestVolume = _discountService.GetHighestTierVolume(campaign.DiscountTiers);
        var highestDiscount = _discountService.GetHighestTierDiscount(campaign.BaseDiscount, campaign.DiscountTiers);
        var progress = _discountService.CalculateProgressPercent(paidVolume, highestVolume);

        BusinessProfile? currentBiz = null;
        if (User.Identity?.IsAuthenticated == true)
        {
            var uid = _userManager.GetUserId(User);
            currentBiz = await _db.BusinessProfiles
                .Include(b => b.Addresses)
                .FirstOrDefaultAsync(b => b.UserId == uid);
        }

        var existingOrder = currentBiz is not null
            ? campaign.Orders.FirstOrDefault(o => o.BusinessProfileId == currentBiz.Id && (o.Status == OrderStatus.Reserved || o.Status == OrderStatus.AwaitingPayment))
            : null;
        var previousOrderCount = currentBiz is not null
            ? campaign.Orders.Count(o => o.BusinessProfileId == currentBiz.Id && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Expired && o.Status != OrderStatus.Reserved && o.Status != OrderStatus.AwaitingPayment)
            : 0;
        var currentDiscount = _discountService.DetermineFinalDiscount(campaign.BaseDiscount, paidVolume, campaign.DiscountTiers);

        ViewBag.Phase = _discountService.GetCampaignPhase(campaign, now);
        ViewBag.PaidVolume = paidVolume;
        ViewBag.HighestVolume = highestVolume;
        ViewBag.HighestDiscount = highestDiscount;
        ViewBag.CurrentDiscount = currentDiscount;
        ViewBag.ProgressPercent = progress;
        ViewBag.ProgressCss = _discountService.GetProgressBarCssClass(progress);
        ViewBag.PaidBuyerCount = paidOrders.Select(o => o.BusinessProfileId).Distinct().Count();
        ViewBag.PreviousOrderCount = previousOrderCount;
        ViewBag.StockRemaining = Math.Max(0, campaign.AvailableStock - paidVolume);
        ViewBag.MaxValidSinglePurchase = _discountService.GetMaxValidSinglePurchase(Math.Max(0, campaign.AvailableStock - paidVolume), campaign.MinPurchaseQuantity);
        ViewBag.CurrentBusiness = currentBiz;
        ViewBag.ExistingOrder = existingOrder;
        ViewBag.IsOwnCampaign = currentBiz is not null && currentBiz.Id == campaign.SellerBusinessProfileId;

        return View(campaign);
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
