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
public class BuyerController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly OrderPaymentService _orderPaymentService;
    private readonly CampaignLifecycleService _lifecycleService;
    private readonly FileStorageService _fileStorage;

    public BuyerController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        OrderPaymentService orderPaymentService,
        CampaignLifecycleService lifecycleService,
        FileStorageService fileStorage)
    {
        _db = db;
        _userManager = userManager;
        _orderPaymentService = orderPaymentService;
        _lifecycleService = lifecycleService;
        _fileStorage = fileStorage;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var biz = await GetCurrentBusinessAsync();
        if (biz is null) return RedirectToAction("Profile", "Business");

        var orders = await _db.CampaignOrders
            .Include(o => o.Campaign).ThenInclude(c => c.Product).ThenInclude(p => p.Images)
            .Include(o => o.Campaign).ThenInclude(c => c.MeasurementUnit)
            .Include(o => o.Campaign).ThenInclude(c => c.SellerBusinessProfile)
            .Include(o => o.Payments)
            .Include(o => o.CashbackTransaction)
            .Include(o => o.RefundTransactions)
            .Include(o => o.Shipment)
            .Include(o => o.Invoice)
            .Include(o => o.Dispute).ThenInclude(d => d!.SellerResponse)
            .Where(o => o.BusinessProfileId == biz.Id)
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync();

        foreach (var campaignId in orders.Select(o => o.CampaignId).Distinct())
        {
            await _lifecycleService.ProcessCampaignAsync(campaignId);
        }

        ViewBag.Business = biz;
        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> OrderDetails(int id)
    {
        var biz = await GetCurrentBusinessAsync();
        if (biz is null) return RedirectToAction("Profile", "Business");

        var order = await _db.CampaignOrders
            .Include(o => o.Campaign).ThenInclude(c => c.Product).ThenInclude(p => p.Images)
            .Include(o => o.Campaign).ThenInclude(c => c.MeasurementUnit)
            .Include(o => o.Campaign).ThenInclude(c => c.SellerBusinessProfile)
            .Include(o => o.Payments)
            .Include(o => o.CashbackTransaction)
            .Include(o => o.RefundTransactions)
            .Include(o => o.Shipment)
            .Include(o => o.Invoice)
            .Include(o => o.Dispute).ThenInclude(d => d!.SellerResponse)
            .Include(o => o.StatusHistory)
            .FirstOrDefaultAsync(o => o.Id == id && o.BusinessProfileId == biz.Id);

        if (order is null) return NotFound();
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateBookingQuantity(int orderId, int newQuantity)
    {
        var biz = await GetCurrentBusinessAsync();
        if (biz is null) return Challenge();

        var result = await _orderPaymentService.UpdateUnpaidBookingQuantityAsync(orderId, biz.Id, newQuantity);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelBooking(int orderId)
    {
        var biz = await GetCurrentBusinessAsync();
        if (biz is null) return Challenge();

        var result = await _orderPaymentService.CancelUnpaidBookingAsync(orderId, biz.Id);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmDelivery(int orderId)
    {
        var biz = await GetCurrentBusinessAsync();
        if (biz is null) return Challenge();

        var order = await _db.CampaignOrders
            .Include(o => o.CashbackTransaction)
            .Include(o => o.Payments)
            .Include(o => o.Dispute)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.BusinessProfileId == biz.Id);

        if (order is null) return NotFound();
        if (order.Status != OrderStatus.Shipped)
        {
            TempData["ErrorMessage"] = "Yalnızca kargoya verilmiş siparişler için teslimat onayı verilebilir.";
            return RedirectToAction(nameof(Index));
        }

        if (order.Dispute is not null)
        {
            TempData["ErrorMessage"] = "Açık itiraz bulunan sipariş için teslimat onayı verilemez.";
            return RedirectToAction(nameof(Index));
        }

        var now = DateTime.UtcNow;
        var prev = order.Status;
        order.DeliveredAtUtc = now;
        order.Status = OrderStatus.Completed;
        order.CompletedAtUtc = now;
        order.UpdatedAtUtc = now;

        _db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            CampaignOrderId = order.Id,
            PreviousStatus = prev,
            NewStatus = OrderStatus.Completed,
            ChangedByUserId = _userManager.GetUserId(User)!,
            ActorRole = "Buyer",
            Note = "Alıcı teslimatı onayladı; sipariş tamamlandı.",
            CreatedAtUtc = now
        });

        if (order.CashbackTransaction is { Status: CashbackStatus.Pending } cb)
        {
            cb.Status = CashbackStatus.Completed;
            cb.CompletedAtUtc = now;
        }

        var held = order.Payments.FirstOrDefault(p => p.Status == PaymentStatus.PaidAndHeld);
        if (held is not null)
        {
            var completedCb = order.CashbackTransaction?.Status == CashbackStatus.Completed ? order.CashbackTransaction.Amount : 0m;
            var net = Math.Max(0m, Helpers.CurrencyHelper.RoundMoney(order.InitialAmountPaid - completedCb));
            held.Status = PaymentStatus.ReleasedToSeller;
            held.ReleasedAmount = net;
            held.ReleasedAtUtc = now;
            held.ReleasedByUserId = _userManager.GetUserId(User);
        }

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = $"#{order.Id} numaralı sipariş teslim alındı olarak onaylandı ve tamamlandı.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OpenDispute(int orderId, string reason, string description, IFormFile? attachment)
    {
        var biz = await GetCurrentBusinessAsync();
        if (biz is null) return Challenge();

        if (string.IsNullOrWhiteSpace(reason) || string.IsNullOrWhiteSpace(description))
        {
            TempData["ErrorMessage"] = "İtiraz nedeni ve açıklaması zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        var order = await _db.CampaignOrders
            .Include(o => o.Campaign).ThenInclude(c => c.SellerBusinessProfile)
            .Include(o => o.Dispute)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.BusinessProfileId == biz.Id);

        if (order is null) return NotFound();
        if (order.Dispute is not null)
        {
            TempData["ErrorMessage"] = "Bu sipariş için zaten bir itiraz kaydı oluşturulmuş.";
            return RedirectToAction(nameof(Index));
        }

        var now = DateTime.UtcNow;
        bool eligibleShipped = order.Status == OrderStatus.Shipped;
        bool eligibleDelayed = order.Status is OrderStatus.Paid or OrderStatus.Processing
            && order.Campaign.Status == CampaignStatus.Settled
            && order.Campaign.SettledAtUtc.HasValue
            && order.Campaign.SettledAtUtc.Value.AddDays(7) <= now;

        if (!eligibleShipped && !eligibleDelayed)
        {
            TempData["ErrorMessage"] = "İtiraz yalnızca kargolanmış siparişlerde veya sonuçlanmadan 7 gün geçmesine rağmen kargolanmamış siparişlerde açılabilir.";
            return RedirectToAction(nameof(Index));
        }

        var userId = _userManager.GetUserId(User)!;
        var dispute = new Dispute
        {
            CampaignOrderId = order.Id,
            OpenedByUserId = userId,
            Reason = reason.Trim(),
            Description = description.Trim(),
            Status = DisputeStatus.Open,
            CreatedAtUtc = now
        };

        if (attachment is not null && attachment.Length > 0)
        {
            var saved = await _fileStorage.SavePrivateDocumentAsync(attachment);
            if (!saved.Success)
            {
                TempData["ErrorMessage"] = saved.Error;
                return RedirectToAction(nameof(Index));
            }
            dispute.Attachments.Add(new DisputeAttachment
            {
                UploadedByUserId = userId,
                OriginalFileName = Path.GetFileName(attachment.FileName),
                StoredFileName = saved.StoredFileName!,
                ContentType = saved.ContentType!,
                FileSizeBytes = saved.FileSize,
                UploadedAtUtc = now
            });
        }

        order.Status = OrderStatus.Disputed;
        order.UpdatedAtUtc = now;
        _db.Disputes.Add(dispute);

        _db.Notifications.Add(new Notification
        {
            UserId = order.Campaign.SellerBusinessProfile.UserId,
            Type = NotificationType.DisputeUpdated,
            Title = "Yeni Sipariş İtirazı",
            Message = $"#{order.Id} numaralı sipariş için alıcı tarafından itiraz açıldı: {reason.Trim()}",
            TargetUrl = "/Seller/Orders",
            CreatedAtUtc = now
        });

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "İtirazınız yönetici incelemesine iletildi. Ödeme güvenli olarak bekletilmeye devam eder.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<BusinessProfile?> GetCurrentBusinessAsync()
    {
        var uid = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(uid)) return null;
        return await _db.BusinessProfiles.FirstOrDefaultAsync(b => b.UserId == uid);
    }
}
