using BatchBuy.Data;
using BatchBuy.Models;
using BatchBuy.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Controllers;

[Authorize]
public class CheckoutController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly OrderPaymentService _orderPaymentService;

    public CheckoutController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        OrderPaymentService orderPaymentService)
    {
        _db = db;
        _userManager = userManager;
        _orderPaymentService = orderPaymentService;
    }

    [HttpGet]
    public async Task<IActionResult> Pay(int orderId)
    {
        var uid = _userManager.GetUserId(User);
        var biz = await _db.BusinessProfiles.FirstOrDefaultAsync(b => b.UserId == uid);
        if (biz is null) return Challenge();

        var order = await _db.CampaignOrders
            .Include(o => o.Campaign).ThenInclude(c => c.Product).ThenInclude(p => p.Images)
            .Include(o => o.Campaign).ThenInclude(c => c.MeasurementUnit)
            .Include(o => o.Campaign).ThenInclude(c => c.SellerBusinessProfile)
            .Include(o => o.Payments)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.BusinessProfileId == biz.Id);

        if (order is null) return NotFound();
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Simulate(int orderId, bool succeed)
    {
        var uid = _userManager.GetUserId(User);
        var biz = await _db.BusinessProfiles.FirstOrDefaultAsync(b => b.UserId == uid);
        if (biz is null) return Challenge();

        var result = await _orderPaymentService.SimulatePaymentAsync(orderId, biz.Id, succeed);
        if (result.Success)
        {
            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction("Index", "Buyer");
        }
        else
        {
            TempData["ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Pay), new { orderId });
        }
    }
}
