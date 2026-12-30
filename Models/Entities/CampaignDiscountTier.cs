namespace BatchBuy.Models;

public class CampaignDiscountTier
{
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public Campaign Campaign { get; set; } = null!;

    public int RequiredVolume { get; set; }
    public decimal DiscountPercentage { get; set; }
}
