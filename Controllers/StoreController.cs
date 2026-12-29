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

public class StoreController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly DiscountService _discountService;
    private readonly CampaignLifecycleService _lifecycleService;

    public StoreController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        DiscountService discountService,
        CampaignLifecycleService lifecycleService)
    {
        _db = db;
        _userManager = userManager;
        _discountService = discountService;
        _lifecycleService = lifecycleService;
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, string tab = "anasayfa", int? categoryId = null, string? q = null, string sort = "newest")
    {
        await _lifecycleService.ProcessAllAsync();

        var seller = await _db.BusinessProfiles
            .AsNoTracking()
            .Include(b => b.User)
            .Include(b => b.SellerApplications)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (seller is null)
            return NotFound();

        var currentUserId = _userManager.GetUserId(User);
        bool isOwner = !string.IsNullOrEmpty(currentUserId) && seller.UserId == currentUserId;
        bool isAdmin = User.IsInRole("Admin");
        bool isVerifiedSeller = seller.VerificationStatus == VerificationStatus.Approved
            && seller.SellerApplications.Any(a => a.Status == SellerApplicationStatus.Approved);

        if (!isVerifiedSeller && !isOwner && !isAdmin)
            return NotFound();

        var allowedTabs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "anasayfa", "urunler", "kampanyalar", "kategoriler", "degerlendirmeler", "hakkinda" };
        var activeTab = allowedTabs.Contains(tab) ? tab.ToLowerInvariant() : "anasayfa";

        var now = DateTime.UtcNow;

        // Real DB follower & following counts
        var followerCount = await _db.StoreFollows
            .AsNoTracking()
            .CountAsync(f => f.SellerBusinessProfileId == seller.Id);

        var followingCount = await _db.StoreFollows
            .AsNoTracking()
            .CountAsync(f => f.FollowerUserId == seller.UserId);

        bool isFollowing = !string.IsNullOrEmpty(currentUserId) && !isOwner &&
            await _db.StoreFollows.AsNoTracking()
                .AnyAsync(f => f.FollowerUserId == currentUserId && f.SellerBusinessProfileId == seller.Id);

        // Real DB chat response rate (null when there are no conversations yet)
        var sellerConvIds = await _db.Conversations
            .AsNoTracking()
            .Where(c => c.SellerBusinessProfileId == seller.Id)
            .Select(c => c.Id)
            .ToListAsync();

        int? responseRate = null;
        if (sellerConvIds.Count > 0)
        {
            var repliedCount = await _db.ChatMessages
                .AsNoTracking()
                .Where(m => sellerConvIds.Contains(m.ConversationId) && m.SenderUserId == seller.UserId)
                .Select(m => m.ConversationId)
                .Distinct()
                .CountAsync();
            responseRate = (int)Math.Round((decimal)repliedCount / sellerConvIds.Count * 100m, MidpointRounding.AwayFromZero);
        }

        // Load seller's active campaigns & active products
        var campaigns = await _db.Campaigns
            .AsNoTracking()
            .Include(c => c.Product).ThenInclude(p => p.Category)
            .Include(c => c.Product).ThenInclude(p => p.Images)
            .Include(c => c.SellerBusinessProfile).ThenInclude(s => s.User)
            .Include(c => c.MeasurementUnit)
            .Include(c => c.DiscountTiers)
            .Include(c => c.Orders)
            .Where(c => c.SellerBusinessProfileId == seller.Id && c.Status == CampaignStatus.Active && c.Product.IsActive)
            .OrderByDescending(c => c.IsFeatured)
            .ThenByDescending(c => c.CreatedAtUtc)
            .ToListAsync();

        var totalActiveProducts = await _db.Products
            .AsNoTracking()
            .CountAsync(p => p.SellerBusinessProfileId == seller.Id && p.IsActive);

        // Dynamic categories from seller's actual active products
        var categories = await _db.Products
            .AsNoTracking()
            .Where(p => p.SellerBusinessProfileId == seller.Id && p.IsActive)
            .GroupBy(p => new { p.CategoryId, p.Category.Name, p.Category.Slug })
            .Select(g => new StoreCategoryCountViewModel
            {
                CategoryId = g.Key.CategoryId,
                Name = g.Key.Name,
                Slug = g.Key.Slug,
                ProductCount = g.Count()
            })
            .OrderBy(c => c.Name)
            .ToListAsync();

        var cards = campaigns.Select(c => MapToCard(c, now)).ToList();

        // Filter/sort for "Tüm Ürünler"
        IEnumerable<CampaignCardViewModel> filteredProducts = cards;
        if (categoryId.HasValue)
        {
            var catProductIds = await _db.Products
                .AsNoTracking()
                .Where(p => p.SellerBusinessProfileId == seller.Id && p.CategoryId == categoryId.Value)
                .Select(p => p.Id)
                .ToListAsync();
            var matchedCampaignIds = campaigns.Where(c => catProductIds.Contains(c.ProductId)).Select(c => c.Id).ToHashSet();
            filteredProducts = filteredProducts.Where(c => matchedCampaignIds.Contains(c.Id));
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            filteredProducts = filteredProducts.Where(c =>
                c.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.ProductName.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        filteredProducts = (sort?.ToLowerInvariant()) switch
        {
            "oldest" => filteredProducts.OrderBy(c => c.StartTimeUtc),
            "priceasc" => filteredProducts.OrderBy(c => c.BaseDiscountPrice),
            "pricedesc" => filteredProducts.OrderByDescending(c => c.BaseDiscountPrice),
            _ => filteredProducts.OrderByDescending(c => c.StartTimeUtc)
        };

        var vm = new StoreDetailsViewModel
        {
            Seller = seller,
            AvatarUrl = ImageHelper.GetProfilePhotoUrl(seller.User.ProfilePhotoFileName),
            IsOwner = isOwner,
            IsFollowing = isFollowing,
            IsAuthenticated = User.Identity?.IsAuthenticated == true,
            IsVerifiedSeller = isVerifiedSeller,
            ActiveTab = activeTab,
            CategoryId = categoryId,
            Search = q ?? string.Empty,
            Sort = string.IsNullOrWhiteSpace(sort) ? "newest" : sort.ToLowerInvariant(),
            TotalActiveProducts = totalActiveProducts,
            FollowerCount = followerCount,
            FollowingCount = followingCount,
            ChatResponseRatePercent = responseRate,
            ActiveCampaignCount = campaigns.Count,
            JoinedAtUtc = seller.CreatedAtUtc,
            Categories = categories,
            FeaturedCampaigns = cards.Take(4).ToList(),
            ActiveCampaigns = cards,
            PopularCampaigns = cards.OrderByDescending(c => c.PaidVolume).ThenByDescending(c => c.PaidBuyerCount).Take(4).ToList(),
            NewestProducts = cards.OrderByDescending(c => c.StartTimeUtc).Take(8).ToList(),
            AllProducts = filteredProducts.ToList()
        };

        return View(vm);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFollow(int sellerId, string? returnUrl)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var seller = await _db.BusinessProfiles.FirstOrDefaultAsync(b => b.Id == sellerId);
        if (seller is null)
            return NotFound();

        if (seller.UserId == userId)
        {
            TempData["ErrorMessage"] = "Kendi mağazanızı takip edemezsiniz.";
            return RedirectToAction(nameof(Details), new { id = sellerId });
        }

        var existing = await _db.StoreFollows
            .FirstOrDefaultAsync(f => f.FollowerUserId == userId && f.SellerBusinessProfileId == sellerId);

        if (existing is null)
        {
            _db.StoreFollows.Add(new StoreFollow
            {
                FollowerUserId = userId,
                SellerBusinessProfileId = sellerId,
                CreatedAtUtc = DateTime.UtcNow
            });
            TempData["SuccessMessage"] = $"{seller.CompanyName} mağazası takip edildi.";
        }
        else
        {
            _db.StoreFollows.Remove(existing);
            TempData["SuccessMessage"] = $"{seller.CompanyName} takibi bırakıldı.";
        }

        await _db.SaveChangesAsync();

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Details), new { id = sellerId });
    }

    private CampaignCardViewModel MapToCard(Campaign c, DateTime now)
    {
        var paidOrders = c.Orders
            .Where(o => o.Status is OrderStatus.Paid or OrderStatus.Processing or OrderStatus.Packed or OrderStatus.Shipped or OrderStatus.Delivered or OrderStatus.Completed or OrderStatus.Disputed)
            .ToList();
        var paidVolume = paidOrders.Sum(o => o.Quantity);
        var highestVolume = _discountService.GetHighestTierVolume(c.DiscountTiers);
        var highestDiscount = _discountService.GetHighestTierDiscount(c.BaseDiscount, c.DiscountTiers);
        var activeDiscount = _discountService.DetermineFinalDiscount(c.BaseDiscount, paidVolume, c.DiscountTiers);
        var progress = _discountService.CalculateProgressPercent(paidVolume, highestVolume);

        return new CampaignCardViewModel
        {
            Id = c.Id,
            Title = c.Title,
            ProductName = c.Product.Name,
            CategoryName = c.Product.Category.Name,
            SupplierName = c.SellerBusinessProfile.CompanyName,
            UnitSymbol = c.MeasurementUnit.Symbol,
            ImageUrl = ImageHelper.GetPrimaryProductImageUrl(c.Product),
            ReferencePrice = c.Product.ReferenceUnitPrice,
            CampaignUnitPrice = c.CampaignUnitPrice,
            BaseDiscount = activeDiscount,
            BaseDiscountPrice = CurrencyHelper.CalculateAmount(1, c.CampaignUnitPrice, activeDiscount),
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
