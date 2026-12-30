using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using BatchBuy.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Services;

/// <summary>
/// Centralizes EF Core campaign listing queries and CampaignCardViewModel projections
/// so Homepage, Campaign Listing, and Seller Storefront stay consistent with dynamic discounts.
/// </summary>
public class CampaignQueryService
{
    private readonly ApplicationDbContext _db;
    private readonly DiscountService _discountService;

    public CampaignQueryService(ApplicationDbContext db, DiscountService discountService)
    {
        _db = db;
        _discountService = discountService;
    }

    public static bool IsPaidOrderStatus(OrderStatus status) =>
        status is OrderStatus.Paid
            or OrderStatus.Processing
            or OrderStatus.Packed
            or OrderStatus.Shipped
            or OrderStatus.Delivered
            or OrderStatus.Completed
            or OrderStatus.Disputed;

    public IQueryable<Campaign> QueryCampaignsWithDetails()
    {
        return _db.Campaigns
            .AsNoTracking()
            .Include(c => c.Product).ThenInclude(p => p.Category)
            .Include(c => c.Product).ThenInclude(p => p.Images)
            .Include(c => c.SellerBusinessProfile).ThenInclude(s => s.User)
            .Include(c => c.MeasurementUnit)
            .Include(c => c.DiscountTiers)
            .Include(c => c.Orders);
    }

    public CampaignCardViewModel MapToCard(Campaign c, DateTime nowUtc)
    {
        var paidOrders = c.Orders
            .Where(o => IsPaidOrderStatus(o.Status))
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
            Phase = _discountService.GetCampaignPhase(c, nowUtc),
            StartTimeUtc = c.StartTimeUtc,
            EndTimeUtc = c.EndTimeUtc,
            IsProductActive = c.Product.IsActive,
            IsSellerActive = c.SellerBusinessProfile.User.IsActive
        };
    }

    public List<CampaignCardViewModel> MapToCards(IEnumerable<Campaign> campaigns, DateTime nowUtc) =>
        campaigns.Select(c => MapToCard(c, nowUtc)).ToList();
}
