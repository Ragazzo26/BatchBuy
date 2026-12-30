using BatchBuy.Models;
using BatchBuy.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BatchBuy.Controllers;

public class StoreController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly StoreService _storeService;

    public StoreController(
        UserManager<ApplicationUser> userManager,
        StoreService storeService)
    {
        _userManager = userManager;
        _storeService = storeService;
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, string tab = "anasayfa", int? categoryId = null, string? q = null, string sort = "newest")
    {
        var currentUserId = _userManager.GetUserId(User);
        var vm = await _storeService.GetStoreDetailsAsync(
            id,
            currentUserId,
            isAdmin: User.IsInRole("Admin"),
            isAuthenticated: User.Identity?.IsAuthenticated == true,
            tab: tab,
            categoryId: categoryId,
            q: q,
            sort: sort);

        if (vm is null)
            return NotFound();

        return View(vm);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFollow(int sellerId, string? returnUrl)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var result = await _storeService.ToggleFollowAsync(sellerId, userId);
        if (!result.Found)
            return NotFound();

        if (result.IsSelf)
        {
            TempData["ErrorMessage"] = "Kendi mağazanızı takip edemezsiniz.";
            return RedirectToAction(nameof(Details), new { id = sellerId });
        }

        TempData["SuccessMessage"] = result.NowFollowing
            ? $"{result.SellerCompanyName} mağazası takip edildi."
            : $"{result.SellerCompanyName} takibi bırakıldı.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Details), new { id = sellerId });
    }
}
