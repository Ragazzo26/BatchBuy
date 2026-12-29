using BatchBuy.Data;
using BatchBuy.Models;
using BatchBuy.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Controllers;

[Authorize]
public class InvoiceController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly InvoiceService _invoiceService;

    public InvoiceController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        InvoiceService invoiceService)
    {
        _db = db;
        _userManager = userManager;
        _invoiceService = invoiceService;
    }

    [HttpGet]
    public async Task<IActionResult> Details(int orderId)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var order = await _db.CampaignOrders
            .AsNoTracking()
            .Include(o => o.BusinessProfile)
            .Include(o => o.Campaign).ThenInclude(c => c.SellerBusinessProfile)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order is null)
            return NotFound();

        bool isBuyer = order.BusinessProfile.UserId == userId;
        bool isSeller = order.Campaign.SellerBusinessProfile.UserId == userId;
        bool isAdmin = User.IsInRole("Admin");

        if (!isBuyer && !isSeller && !isAdmin)
            return Forbid();

        var invoice = await _invoiceService.GetOrCreateForOrderAsync(orderId);
        if (invoice is null)
        {
            TempData["ErrorMessage"] = "Bu sipariş için henüz fatura oluşturulmamıştır.";
            return RedirectToAction("OrderDetails", "Buyer", new { id = orderId });
        }

        ViewBag.LiveOrderStatus = order.Status;
        return View(invoice);
    }
}
