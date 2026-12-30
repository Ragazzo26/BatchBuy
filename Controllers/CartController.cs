using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Models;
using BatchBuy.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Controllers;

[Authorize]
public class CartController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly DiscountService _discountService;
    private readonly CampaignLifecycleService _lifecycleService;
    private readonly OrderPaymentService _orderPaymentService;

    public CartController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        DiscountService discountService,
        CampaignLifecycleService lifecycleService,
        OrderPaymentService orderPaymentService)
    {
        _db = db;
        _userManager = userManager;
        _discountService = discountService;
        _lifecycleService = lifecycleService;
        _orderPaymentService = orderPaymentService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var biz = await GetCurrentBusinessAsync();
        if (biz is null)
        {
            ViewBag.DiscountService = _discountService;
            ViewBag.Business = null;
            return View(new List<CartItem>());
        }

        var items = await _db.CartItems
            .Include(ci => ci.Campaign).ThenInclude(c => c.Product).ThenInclude(p => p.Images)
            .Include(ci => ci.Campaign).ThenInclude(c => c.MeasurementUnit)
            .Include(ci => ci.Campaign).ThenInclude(c => c.SellerBusinessProfile)
            .Include(ci => ci.Campaign).ThenInclude(c => c.DiscountTiers)
            .Include(ci => ci.DeliveryAddress)
            .Where(ci => ci.BusinessProfileId == biz.Id)
            .OrderByDescending(ci => ci.CreatedAtUtc)
            .ToListAsync();

        foreach (var item in items)
        {
            await _lifecycleService.ProcessCampaignAsync(item.CampaignId);
        }

        ViewBag.DiscountService = _discountService;
        ViewBag.Business = biz;
        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int campaignId, int quantity, int deliveryAddressId, bool payImmediately = false, string submitMode = "cart")
    {
        var biz = await GetCurrentBusinessAsync();
        if (biz is null)
        {
            TempData["ErrorMessage"] = "Rezervasyon veya ödeme yapmadan önce İşletme Bilgilerini Tamamla sayfasından işletme profilinizi oluşturmalısınız.";
            return RedirectToAction("Profile", "Business");
        }

        await _lifecycleService.ProcessCampaignAsync(campaignId);
        var campaign = await _db.Campaigns
            .Include(c => c.Product)
            .Include(c => c.SellerBusinessProfile).ThenInclude(s => s.User)
            .FirstOrDefaultAsync(c => c.Id == campaignId);

        if (campaign is null || campaign.Status != CampaignStatus.Active)
        {
            TempData["ErrorMessage"] = "Kampanya şu anda aktif değil.";
            return RedirectToAction("Details", "Campaign", new { id = campaignId });
        }

        if (campaign.SellerBusinessProfileId == biz.Id)
        {
            TempData["ErrorMessage"] = "Kendi kampanyanızı sepete ekleyemezsiniz.";
            return RedirectToAction("Details", "Campaign", new { id = campaignId });
        }

        // Only block if there is an unpaid pending reservation/order; repeat purchases after paid orders are allowed
        var existingOrder = await _db.CampaignOrders.AnyAsync(o =>
            o.CampaignId == campaignId &&
            o.BusinessProfileId == biz.Id &&
            (o.Status == OrderStatus.Reserved || o.Status == OrderStatus.AwaitingPayment));

        if (existingOrder)
        {
            TempData["ErrorMessage"] = "Bu kampanyada zaten bekleyen bir rezervasyonunuz bulunuyor. Ödemeyi Alıcı Paneli üzerinden tamamlayın.";
            return RedirectToAction("Index", "Buyer");
        }

        var address = await _db.BusinessAddresses.FirstOrDefaultAsync(a => a.Id == deliveryAddressId && a.BusinessProfileId == biz.Id && a.IsActive);
        if (address is null)
        {
            TempData["ErrorMessage"] = "Lütfen geçerli bir teslimat adresi seçiniz.";
            return RedirectToAction("Details", "Campaign", new { id = campaignId });
        }

        if (!_discountService.IsValidQuantityIncrement(quantity, campaign.MinPurchaseQuantity))
        {
            TempData["ErrorMessage"] = $"Adet en az {campaign.MinPurchaseQuantity} olmalı ve {campaign.MinPurchaseQuantity} katları olmalıdır.";
            return RedirectToAction("Details", "Campaign", new { id = campaignId });
        }

        var phase = _discountService.GetCampaignPhase(campaign, DateTime.UtcNow);
        if (phase != CampaignPhase.Day1)
            payImmediately = true;

        // Direct actions remove unnecessary detour through Sepetim
        if (string.Equals(submitMode, "payNow", StringComparison.OrdinalIgnoreCase))
        {
            var payResult = await _orderPaymentService.CreateImmediateOrderForPaymentAsync(campaignId, biz.Id, address.Id, quantity);
            if (!payResult.Success)
            {
                TempData["ErrorMessage"] = payResult.Message;
                return RedirectToAction("Details", "Campaign", new { id = campaignId });
            }
            return RedirectToAction("Pay", "Checkout", new { orderId = payResult.EntityId });
        }

        if (string.Equals(submitMode, "reserveNow", StringComparison.OrdinalIgnoreCase))
        {
            var reserveResult = await _orderPaymentService.CreateUnpaidBookingAsync(campaignId, biz.Id, address.Id, quantity);
            if (!reserveResult.Success)
            {
                TempData["ErrorMessage"] = reserveResult.Message;
                return RedirectToAction("Details", "Campaign", new { id = campaignId });
            }
            TempData["SuccessMessage"] = reserveResult.Message;
            return RedirectToAction("Index", "Buyer");
        }

        var existingItem = await _db.CartItems.FirstOrDefaultAsync(ci => ci.BusinessProfileId == biz.Id && ci.CampaignId == campaignId);
        if (existingItem is not null)
        {
            existingItem.Quantity = quantity;
            existingItem.DeliveryAddressId = address.Id;
            existingItem.PayImmediately = payImmediately;
            existingItem.UpdatedAtUtc = DateTime.UtcNow;
        }
        else
        {
            _db.CartItems.Add(new CartItem
            {
                BusinessProfileId = biz.Id,
                CampaignId = campaignId,
                DeliveryAddressId = address.Id,
                Quantity = quantity,
                PayImmediately = payImmediately,
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Kampanya sepetinize eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id)
    {
        var biz = await GetCurrentBusinessAsync();
        if (biz is null) return Challenge();

        var item = await _db.CartItems.FirstOrDefaultAsync(ci => ci.Id == id && ci.BusinessProfileId == biz.Id);
        if (item is not null)
        {
            _db.CartItems.Remove(item);
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = "Ürün sepetten çıkarıldı.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckoutSelected(int[] selectedIds)
    {
        var biz = await GetCurrentBusinessAsync();
        if (biz is null) return Challenge();

        if (selectedIds is null || selectedIds.Length == 0)
        {
            TempData["ErrorMessage"] = "Ödeme yapmak için en az bir kampanya seçiniz.";
            return RedirectToAction(nameof(Index));
        }

        var distinctIds = selectedIds.Distinct().ToList();
        var items = await _db.CartItems
            .Include(ci => ci.Campaign)
            .Where(ci => ci.BusinessProfileId == biz.Id && distinctIds.Contains(ci.Id))
            .ToListAsync();

        if (items.Count == 0)
        {
            TempData["ErrorMessage"] = "Seçilen kampanyalar sepetinizde bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        var createdOrderIds = new List<int>();
        var errors = new List<string>();

        foreach (var item in items)
        {
            var result = await _orderPaymentService.CreateImmediateOrderForPaymentAsync(
                item.CampaignId, biz.Id, item.DeliveryAddressId, item.Quantity);
            if (result.Success && result.EntityId.HasValue)
            {
                createdOrderIds.Add(result.EntityId.Value);
            }
            else
            {
                errors.Add($"{item.Campaign.Title}: {result.Message}");
            }
        }

        if (createdOrderIds.Count == 0)
        {
            TempData["ErrorMessage"] = string.Join(" ", errors);
            return RedirectToAction(nameof(Index));
        }

        if (errors.Count > 0)
        {
            TempData["ErrorMessage"] = "Bazı kampanyalar eklenemedi: " + string.Join(" | ", errors);
        }

        if (createdOrderIds.Count == 1)
        {
            return RedirectToAction("Pay", "Checkout", new { orderId = createdOrderIds[0] });
        }

        return RedirectToAction("PayMultiple", "Checkout", new { orderIds = string.Join(",", createdOrderIds) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProcessItem(int id, bool payNow)
    {
        var biz = await GetCurrentBusinessAsync();
        if (biz is null) return Challenge();

        var item = await _db.CartItems.Include(ci => ci.Campaign).FirstOrDefaultAsync(ci => ci.Id == id && ci.BusinessProfileId == biz.Id);
        if (item is null) return NotFound();

        if (payNow)
        {
            var result = await _orderPaymentService.CreateImmediateOrderForPaymentAsync(item.CampaignId, biz.Id, item.DeliveryAddressId, item.Quantity);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = result.Message;
                return RedirectToAction(nameof(Index));
            }
            return RedirectToAction("Pay", "Checkout", new { orderId = result.EntityId });
        }
        else
        {
            var result = await _orderPaymentService.CreateUnpaidBookingAsync(item.CampaignId, biz.Id, item.DeliveryAddressId, item.Quantity);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = result.Message;
                return RedirectToAction(nameof(Index));
            }
            _db.CartItems.Remove(item);
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction("Index", "Buyer");
        }
    }

    private async Task<BusinessProfile?> GetCurrentBusinessAsync()
    {
        var uid = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(uid)) return null;
        return await _db.BusinessProfiles.Include(b => b.Addresses).FirstOrDefaultAsync(b => b.UserId == uid);
    }
}
