using BatchBuy.Data;
using BatchBuy.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.ViewComponents;

public class HeaderCartViewComponent : ViewComponent
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _db;

    public HeaderCartViewComponent(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        int cartCount = 0;
        if (User.Identity?.IsAuthenticated == true)
        {
            var uid = _userManager.GetUserId(HttpContext.User);
            if (!string.IsNullOrEmpty(uid))
            {
                cartCount = await _db.CartItems
                    .AsNoTracking()
                    .CountAsync(ci => ci.BusinessProfile.UserId == uid);
            }
        }

        return View(cartCount);
    }
}
