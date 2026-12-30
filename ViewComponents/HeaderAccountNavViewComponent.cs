using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using BatchBuy.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.ViewComponents;

public record HeaderAccountNavModel(
    bool IsAuthenticated,
    bool IsAdmin,
    bool IsSeller,
    int SellerPendingOrdersCount,
    int UnreadCount,
    string? AvatarUrl);

public class HeaderAccountNavViewComponent : ViewComponent
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly NotificationService _notificationService;
    private readonly ApplicationDbContext _db;

    public HeaderAccountNavViewComponent(
        UserManager<ApplicationUser> userManager,
        NotificationService notificationService,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _notificationService = notificationService;
        _db = db;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return View(new HeaderAccountNavModel(false, false, false, 0, 0, null));
        }

        var uid = _userManager.GetUserId(HttpContext.User);
        if (string.IsNullOrEmpty(uid))
        {
            return View(new HeaderAccountNavModel(false, false, false, 0, 0, null));
        }

        var unreadCount = await _notificationService.GetUnreadCountAsync(uid);
        var isSeller = HttpContext.User.IsInRole("Seller");
        int sellerPendingOrdersCount = 0;
        if (isSeller)
        {
            sellerPendingOrdersCount = await _db.CampaignOrders
                .AsNoTracking()
                .CountAsync(o => o.Campaign.SellerBusinessProfile.UserId == uid && o.Status == OrderStatus.Paid);
        }

        var photoName = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == uid)
            .Select(u => u.ProfilePhotoFileName)
            .FirstOrDefaultAsync();

        var avatarUrl = ImageHelper.GetProfilePhotoUrl(photoName);
        var isAdmin = HttpContext.User.IsInRole("Admin");

        return View(new HeaderAccountNavModel(true, isAdmin, isSeller, sellerPendingOrdersCount, unreadCount, avatarUrl));
    }
}
