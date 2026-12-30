using BatchBuy.Data;
using BatchBuy.Models;
using BatchBuy.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Controllers;

[Authorize]
public class CheckoutController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly OrderPaymentService _orderPaymentService;
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;

    public CheckoutController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        OrderPaymentService orderPaymentService,
        IWebHostEnvironment env,
        IConfiguration config)
    {
        _db = db;
        _userManager = userManager;
        _orderPaymentService = orderPaymentService;
        _env = env;
        _config = config;
    }

    private bool IsTestPaymentAllowed()
        => _env.IsDevelopment() && _config.GetValue<bool>("Payments:AllowTestPayments");

    [HttpGet]
    public async Task<IActionResult> Pay(int orderId)
    {
        var uid = _userManager.GetUserId(User);
        var biz = await _db.BusinessProfiles.FirstOrDefaultAsync(b => b.UserId == uid);
        if (biz is null)
        {
            TempData["ErrorMessage"] = "Ödeme işleminden önce işletme bilgilerinizi tamamlamalısınız.";
            return RedirectToAction("Profile", "Business");
        }

        var order = await _db.CampaignOrders
            .Include(o => o.Campaign).ThenInclude(c => c.Product).ThenInclude(p => p.Images)
            .Include(o => o.Campaign).ThenInclude(c => c.MeasurementUnit)
            .Include(o => o.Campaign).ThenInclude(c => c.DiscountTiers)
            .Include(o => o.Campaign).ThenInclude(c => c.SellerBusinessProfile)
            .Include(o => o.Payments)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.BusinessProfileId == biz.Id);

        if (order is null) return NotFound();
        var activeDiscount = order.Campaign.BaseDiscount;
        var projectedVolume = order.Campaign.TotalPaidQuantity + order.Quantity;
        if (order.Campaign.DiscountTiers.Any())
        {
            var reached = order.Campaign.DiscountTiers
                .Where(t => projectedVolume >= t.RequiredVolume)
                .OrderByDescending(t => t.RequiredVolume)
                .FirstOrDefault();
            if (reached is not null)
                activeDiscount = Math.Max(activeDiscount, reached.DiscountPercentage);
        }
        ViewBag.ActiveDiscount = activeDiscount;
        ViewBag.TestPaymentsAllowed = IsTestPaymentAllowed();
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("sensitive")]
    public async Task<IActionResult> Simulate(int orderId, bool succeed)
    {
        // Hard server-side lock: never allow fake/test payments outside Development or when disabled
        if (!IsTestPaymentAllowed())
        {
            TempData["ErrorMessage"] = "Ödeme yöntemi şu anda kullanılamıyor.";
            return RedirectToAction(nameof(Pay), new { orderId });
        }

        var uid = _userManager.GetUserId(User);
        var biz = await _db.BusinessProfiles.FirstOrDefaultAsync(b => b.UserId == uid);
        if (biz is null)
        {
            TempData["ErrorMessage"] = "Ödeme işleminden önce işletme bilgilerinizi tamamlamalısınız.";
            return RedirectToAction("Profile", "Business");
        }

        var result = await _orderPaymentService.SimulatePaymentAsync(orderId, biz.Id, succeed);
        if (result.Success)
        {
            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction("OrderDetails", "Buyer", new { id = orderId });
        }
        else
        {
            TempData["ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Pay), new { orderId });
        }
    }

    [HttpGet]
    public async Task<IActionResult> PayMultiple(string orderIds)
    {
        var uid = _userManager.GetUserId(User);
        var biz = await _db.BusinessProfiles.FirstOrDefaultAsync(b => b.UserId == uid);
        if (biz is null)
        {
            TempData["ErrorMessage"] = "Ödeme işleminden önce işletme bilgilerinizi tamamlamalısınız.";
            return RedirectToAction("Profile", "Business");
        }

        var parsedIds = (orderIds ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var id) ? id : 0)
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        if (parsedIds.Count == 0)
            return RedirectToAction("Index", "Cart");

        var orders = await _db.CampaignOrders
            .Include(o => o.Campaign).ThenInclude(c => c.Product).ThenInclude(p => p.Images)
            .Include(o => o.Campaign).ThenInclude(c => c.MeasurementUnit)
            .Include(o => o.Campaign).ThenInclude(c => c.DiscountTiers)
            .Include(o => o.Campaign).ThenInclude(c => c.SellerBusinessProfile)
            .Include(o => o.Payments)
            .Where(o => parsedIds.Contains(o.Id) && o.BusinessProfileId == biz.Id)
            .OrderBy(o => o.Id)
            .ToListAsync();

        if (orders.Count == 0)
            return NotFound();

        var discounts = new Dictionary<int, decimal>();
        foreach (var order in orders)
        {
            var activeDiscount = order.Campaign.BaseDiscount;
            var projectedVolume = order.Campaign.TotalPaidQuantity + order.Quantity;
            if (order.Campaign.DiscountTiers.Any())
            {
                var reached = order.Campaign.DiscountTiers
                    .Where(t => projectedVolume >= t.RequiredVolume)
                    .OrderByDescending(t => t.RequiredVolume)
                    .FirstOrDefault();
                if (reached is not null)
                    activeDiscount = Math.Max(activeDiscount, reached.DiscountPercentage);
            }
            discounts[order.Id] = activeDiscount;
        }

        ViewBag.ActiveDiscounts = discounts;
        ViewBag.TestPaymentsAllowed = IsTestPaymentAllowed();
        return View(orders);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("sensitive")]
    public async Task<IActionResult> SimulateMultiple(int[] orderIds, bool succeed)
    {
        if (!IsTestPaymentAllowed())
        {
            TempData["ErrorMessage"] = "Ödeme yöntemi şu anda kullanılamıyor.";
            return RedirectToAction("Index", "Cart");
        }

        var uid = _userManager.GetUserId(User);
        var biz = await _db.BusinessProfiles.FirstOrDefaultAsync(b => b.UserId == uid);
        if (biz is null)
        {
            TempData["ErrorMessage"] = "Ödeme işleminden önce işletme bilgilerinizi tamamlamalısınız.";
            return RedirectToAction("Profile", "Business");
        }

        var distinctIds = (orderIds ?? Array.Empty<int>()).Where(id => id > 0).Distinct().ToList();
        if (distinctIds.Count == 0)
            return RedirectToAction("Index", "Cart");

        int okCount = 0;
        var failedMessages = new List<string>();

        // Process each selected order independently so a failure in one does not roll back others
        foreach (var orderId in distinctIds)
        {
            var result = await _orderPaymentService.SimulatePaymentAsync(orderId, biz.Id, succeed);
            if (result.Success)
            {
                okCount++;
            }
            else
            {
                failedMessages.Add($"#{orderId}: {result.Message}");
            }
        }

        if (succeed)
        {
            if (okCount > 0)
                TempData["SuccessMessage"] = $"{okCount} sipariş başarıyla onaylandı ve faturaları oluşturuldu.";
            if (failedMessages.Count > 0)
                TempData["ErrorMessage"] = "Tamamlanamayan siparişler: " + string.Join(" | ", failedMessages);
            return RedirectToAction("Profile", "Business", new { section = "siparislerim" });
        }
        else
        {
            TempData["ErrorMessage"] = $"{distinctIds.Count} sipariş iptal edildi ve sepetten kaldırıldı.";
            return RedirectToAction("Index", "Cart");
        }
    }
}
