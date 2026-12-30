using BatchBuy.Enums;
using BatchBuy.Models;

namespace BatchBuy.Services;

public class DiscountService
{
    public bool IsValidQuantityIncrement(int quantity, int minPurchaseQuantity)
    {
        if (minPurchaseQuantity <= 0 || quantity < minPurchaseQuantity)
            return false;
        return quantity % minPurchaseQuantity == 0;
    }

    public int GetMaxValidSinglePurchase(int stockRemaining, int minPurchaseQuantity)
    {
        if (minPurchaseQuantity <= 0 || stockRemaining < minPurchaseQuantity)
            return 0;
        return (stockRemaining / minPurchaseQuantity) * minPurchaseQuantity;
    }

    public List<string> ValidateTiers(decimal baseDiscount, IReadOnlyList<(int RequiredVolume, decimal DiscountPercentage)> tiers)
    {
        var errors = new List<string>();
        if (baseDiscount < 0 || baseDiscount >= 100)
        {
            errors.Add("Temel indirim oranı %0 ile %99,99 arasında olmalıdır.");
        }

        if (tiers.Count < 1 || tiers.Count > 5)
        {
            errors.Add("Kampanya için en az 1, en fazla 5 indirim kademesi tanımlanmalıdır.");
            return errors;
        }

        int prevVolume = 0;
        decimal prevDiscount = baseDiscount;

        for (int i = 0; i < tiers.Count; i++)
        {
            var (volume, discount) = tiers[i];
            if (volume <= 0)
                errors.Add($"{i + 1}. kademe hedef hacmi sıfırdan büyük olmalıdır.");
            else if (i > 0 && volume <= prevVolume)
                errors.Add("Kademe hedef hacimleri kesin artan sırada olmalıdır.");

            if (discount < baseDiscount)
                errors.Add($"{i + 1}. kademe indirim oranı temel indirim oranından (%{baseDiscount:N2}) düşük olamaz.");
            if (discount >= 100)
                errors.Add($"{i + 1}. kademe indirim oranı %100'den küçük olmalıdır.");
            if (i > 0 && discount < prevDiscount)
                errors.Add("Kademe indirim oranları azalan sırada olamaz.");

            prevVolume = volume;
            prevDiscount = discount;
        }

        return errors;
    }

    public decimal DetermineFinalDiscount(decimal baseDiscount, int totalPaidVolume, IEnumerable<CampaignDiscountTier> tiers)
    {
        var reached = tiers
            .Where(t => totalPaidVolume >= t.RequiredVolume)
            .OrderByDescending(t => t.RequiredVolume)
            .FirstOrDefault();

        if (reached is null)
            return baseDiscount;

        return Math.Max(baseDiscount, reached.DiscountPercentage);
    }

    public decimal GetCurrentActiveDiscount(Campaign campaign)
        => DetermineFinalDiscount(campaign.BaseDiscount, campaign.TotalPaidQuantity, campaign.DiscountTiers);

    public decimal GetHighestTierDiscount(decimal baseDiscount, IEnumerable<CampaignDiscountTier> tiers)
    {
        var maxTier = tiers.OrderByDescending(t => t.DiscountPercentage).FirstOrDefault();
        return maxTier is null ? baseDiscount : Math.Max(baseDiscount, maxTier.DiscountPercentage);
    }

    public int GetHighestTierVolume(IEnumerable<CampaignDiscountTier> tiers)
    {
        return tiers.Any() ? tiers.Max(t => t.RequiredVolume) : 0;
    }

    public int CalculateProgressPercent(int paidVolume, int highestTierVolume)
    {
        if (highestTierVolume <= 0 || paidVolume <= 0)
            return 0;
        var pct = (int)Math.Floor((decimal)paidVolume / highestTierVolume * 100m);
        return Math.Clamp(pct, 0, 100);
    }

    public string GetProgressBarCssClass(int percent) => percent switch
    {
        <= 24 => "bg-danger",
        <= 49 => "bb-progress-orange",
        <= 79 => "bg-warning",
        _ => "bg-success"
    };

    public CampaignPhase GetCampaignPhase(Campaign campaign, DateTime nowUtc)
    {
        if (nowUtc < campaign.StartTimeUtc)
            return CampaignPhase.NotStarted;
        if (nowUtc >= campaign.EndTimeUtc)
            return CampaignPhase.Ended;
        if (nowUtc >= campaign.FinalWindowStartUtc)
            return CampaignPhase.FinalWindow;
        if (nowUtc < campaign.Day2StartUtc)
            return CampaignPhase.Day1;
        if (nowUtc < campaign.BookingExpiryUtc)
            return CampaignPhase.Day2;
        return CampaignPhase.Immediate;
    }
}
