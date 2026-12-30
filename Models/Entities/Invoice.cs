namespace BatchBuy.Models;

public class Invoice
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public int CampaignOrderId { get; set; }
    public CampaignOrder CampaignOrder { get; set; } = null!;

    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;

    // Immutable Buyer snapshot
    public string BuyerCompanyName { get; set; } = string.Empty;
    public string BuyerEmail { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;
    public string DeliveryAddressSnapshot { get; set; } = string.Empty;

    // Immutable Seller snapshot
    public string SellerCompanyName { get; set; } = string.Empty;
    public string SellerEmail { get; set; } = string.Empty;
    public string SellerPhone { get; set; } = string.Empty;

    // Immutable Product / Campaign snapshot
    public string CampaignTitle { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string? ProductImageUrl { get; set; }
    public string UnitSymbol { get; set; } = string.Empty;

    // Immutable Pricing snapshot
    public int Quantity { get; set; }
    public decimal OriginalUnitPrice { get; set; }
    public decimal AppliedDiscountPercentage { get; set; }
    public decimal FinalUnitPrice { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TotalAmount { get; set; }

    public string PaymentStatusSnapshot { get; set; } = string.Empty;
    public string OrderStatusSnapshot { get; set; } = string.Empty;
}
