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
        if (order.Campaign.DiscountTiers.Any())
        {
            var reached = order.Campaign.DiscountTiers
                .Where(t => order.Campaign.TotalPaidQuantity >= t.RequiredVolume)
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
}
