using BatchBuy.Services;
using Microsoft.AspNetCore.Mvc;

namespace BatchBuy.ViewComponents;

public class FooterContactViewComponent : ViewComponent
{
    private readonly AuthenticationService _authService;

    public FooterContactViewComponent(AuthenticationService authService)
    {
        _authService = authService;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var adminEmail = await _authService.GetPrimaryAdminEmailAsync();
        return View("Default", adminEmail);
    }
}
