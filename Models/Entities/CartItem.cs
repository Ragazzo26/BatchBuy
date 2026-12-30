namespace BatchBuy.Models;

public class CartItem
{
    public int Id { get; set; }
    public int BusinessProfileId { get; set; }
    public BusinessProfile BusinessProfile { get; set; } = null!;

    public int CampaignId { get; set; }
    public Campaign Campaign { get; set; } = null!;

    public int DeliveryAddressId { get; set; }
    public BusinessAddress DeliveryAddress { get; set; } = null!;

    public int Quantity { get; set; }
    public bool PayImmediately { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}
