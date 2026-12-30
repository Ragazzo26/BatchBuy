using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using BatchBuy.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Services;

public record ToggleFollowResult(bool Found, bool IsSelf, bool NowFollowing, string? SellerCompanyName);

public class StoreService
{
    private readonly ApplicationDbContext _db;
    private readonly CampaignQueryService _campaignQuery;
    private readonly CampaignLifecycleService _lifecycleService;

    public StoreService(
        ApplicationDbContext db,
        CampaignQueryService campaignQuery,
        CampaignLifecycleService lifecycleService)
    {
        _db = db;
        _campaignQuery = campaignQuery;
        _lifecycleService = lifecycleService;
    }

    public async Task<StoreDetailsViewModel?> GetStoreDetailsAsync(
        int sellerId,
        string? currentUserId,
        bool isAdmin,
        bool isAuthenticated,
        string tab = "anasayfa",
        int? categoryId = null,
        string? q = null,
        string sort = "newest")
    {
        await _lifecycleService.ProcessAllAsync();

        var seller = await _db.BusinessProfiles
            .AsNoTracking()
            .Include(b => b.User)
            .Include(b => b.SellerApplications)
            .FirstOrDefaultAsync(b => b.Id == sellerId);

        if (seller is null)
            return null;

        bool isOwner = !string.IsNullOrEmpty(currentUserId) && seller.UserId == currentUserId;
        bool isVerifiedSeller = seller.VerificationStatus == VerificationStatus.Approved
            && seller.SellerApplications.Any(a => a.Status == SellerApplicationStatus.Approved);

        if (!isVerifiedSeller && !isOwner && !isAdmin)
            return null;

        var allowedTabs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "anasayfa", "urunler", "kampanyalar", "kategoriler", "degerlendirmeler", "hakkinda" };
        var activeTab = allowedTabs.Contains(tab) ? tab.ToLowerInvariant() : "anasayfa";

        var now = DateTime.UtcNow;

        var followerCount = await _db.StoreFollows
            .AsNoTracking()
            .CountAsync(f => f.SellerBusinessProfileId == seller.Id);

        var followingCount = await _db.StoreFollows
            .AsNoTracking()
            .CountAsync(f => f.FollowerUserId == seller.UserId);

        bool isFollowing = !string.IsNullOrEmpty(currentUserId) && !isOwner &&
            await _db.StoreFollows.AsNoTracking()
                .AnyAsync(f => f.FollowerUserId == currentUserId && f.SellerBusinessProfileId == seller.Id);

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

        var campaigns = await _campaignQuery.QueryCampaignsWithDetails()
            .Where(c => c.SellerBusinessProfileId == seller.Id && c.Status == CampaignStatus.Active && c.Product.IsActive)
            .OrderByDescending(c => c.IsFeatured)
            .ThenByDescending(c => c.CreatedAtUtc)
            .ToListAsync();

        var totalActiveProducts = await _db.Products
            .AsNoTracking()
            .CountAsync(p => p.SellerBusinessProfileId == seller.Id && p.IsActive);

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

        var cards = _campaignQuery.MapToCards(campaigns, now);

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

        return new StoreDetailsViewModel
        {
            Seller = seller,
            AvatarUrl = ImageHelper.GetProfilePhotoUrl(seller.User.ProfilePhotoFileName),
            IsOwner = isOwner,
            IsFollowing = isFollowing,
            IsAuthenticated = isAuthenticated,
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
    }

    public async Task<ToggleFollowResult> ToggleFollowAsync(int sellerId, string userId)
    {
        var seller = await _db.BusinessProfiles.FirstOrDefaultAsync(b => b.Id == sellerId);
        if (seller is null)
            return new ToggleFollowResult(false, false, false, null);

        if (seller.UserId == userId)
            return new ToggleFollowResult(true, true, false, seller.CompanyName);

        var existing = await _db.StoreFollows
            .FirstOrDefaultAsync(f => f.FollowerUserId == userId && f.SellerBusinessProfileId == sellerId);

        bool nowFollowing;
        if (existing is null)
        {
            _db.StoreFollows.Add(new StoreFollow
            {
                FollowerUserId = userId,
                SellerBusinessProfileId = sellerId,
                CreatedAtUtc = DateTime.UtcNow
            });
            nowFollowing = true;
        }
        else
        {
            _db.StoreFollows.Remove(existing);
            nowFollowing = false;
        }

        await _db.SaveChangesAsync();
        return new ToggleFollowResult(true, false, nowFollowing, seller.CompanyName);
    }
}
