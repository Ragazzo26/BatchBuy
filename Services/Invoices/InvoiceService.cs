using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Services;

public class InvoiceService
{
    private readonly ApplicationDbContext _db;

    public InvoiceService(ApplicationDbContext db)
    {
        _db = db;
    }

    public string BuildInvoiceNumber(int orderId, DateTime issuedAtUtc)
    {
        var istanbul = TurkeyTimeHelper.UtcToIstanbul(issuedAtUtc);
        return $"INV-{istanbul:yyyy}-{orderId:D6}";
    }

    public Invoice CreateSnapshot(
        CampaignOrder order,
        Campaign campaign,
        BusinessProfile buyer,
        BusinessProfile seller,
        decimal appliedDiscountPercentage,
        decimal totalAmount,
        DateTime issuedAtUtc,
        string paymentStatusLabel,
        string orderStatusLabel)
    {
        var originalUnitPrice = CurrencyHelper.RoundMoney(campaign.CampaignUnitPrice);
        var discount = CurrencyHelper.RoundMoney(appliedDiscountPercentage);
        var finalUnitPrice = CurrencyHelper.CalculateAmount(1, originalUnitPrice, discount);
        var subtotal = CurrencyHelper.RoundMoney(order.Quantity * originalUnitPrice);
        var total = CurrencyHelper.RoundMoney(totalAmount);

        return new Invoice
        {
            InvoiceNumber = BuildInvoiceNumber(order.Id, issuedAtUtc),
            CampaignOrderId = order.Id,
            IssuedAtUtc = issuedAtUtc,

            BuyerCompanyName = buyer.CompanyName,
            BuyerEmail = buyer.BusinessEmail,
            BuyerPhone = buyer.BusinessPhone,
            DeliveryAddressSnapshot = order.DeliveryAddressSnapshot,

            SellerCompanyName = seller.CompanyName,
            SellerEmail = seller.BusinessEmail,
            SellerPhone = seller.BusinessPhone,

            CampaignTitle = campaign.Title,
            ProductName = campaign.Product.Name,
            ProductImageUrl = ImageHelper.GetPrimaryProductImageUrl(campaign.Product),
            UnitSymbol = campaign.MeasurementUnit?.Symbol ?? "adet",

            Quantity = order.Quantity,
            OriginalUnitPrice = originalUnitPrice,
            AppliedDiscountPercentage = discount,
            FinalUnitPrice = finalUnitPrice,
            Subtotal = subtotal,
            TotalAmount = total,

            PaymentStatusSnapshot = paymentStatusLabel,
            OrderStatusSnapshot = orderStatusLabel
        };
    }

    public async Task<Invoice?> GetOrCreateForOrderAsync(int orderId, CancellationToken ct = default)
    {
        var existing = await _db.Invoices
            .Include(i => i.CampaignOrder)
            .FirstOrDefaultAsync(i => i.CampaignOrderId == orderId, ct);

        if (existing is not null)
            return existing;

        var order = await _db.CampaignOrders
            .Include(o => o.BusinessProfile)
            .Include(o => o.Campaign).ThenInclude(c => c.Product).ThenInclude(p => p.Images)
            .Include(o => o.Campaign).ThenInclude(c => c.MeasurementUnit)
            .Include(o => o.Campaign).ThenInclude(c => c.SellerBusinessProfile)
            .Include(o => o.Payments)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct);

        if (order is null)
            return null;

        if (order.Status is OrderStatus.Reserved or OrderStatus.AwaitingPayment or OrderStatus.Expired)
            return null;

        var appliedDiscount = order.FinalDiscountPercentage ?? order.BaseDiscountSnapshot;
        var issuedAt = order.PaidAtUtc ?? order.CreatedAtUtc;
        var payment = order.Payments
            .OrderByDescending(p => p.PaidAtUtc ?? p.AttemptedAtUtc)
            .FirstOrDefault();

        var invoice = CreateSnapshot(
            order,
            order.Campaign,
            order.BusinessProfile,
            order.Campaign.SellerBusinessProfile,
            appliedDiscount,
            order.InitialAmountPaid > 0 ? order.InitialAmountPaid : order.InitialAmountExpected,
            issuedAt,
            payment?.Status.ToTurkishLabel() ?? "Ödendi",
            order.Status.ToTurkishLabel());

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync(ct);
        return invoice;
    }
}
