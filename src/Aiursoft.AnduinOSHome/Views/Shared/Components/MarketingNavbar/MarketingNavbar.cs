using Aiursoft.AnduinOSHome.Configuration;
using Aiursoft.AnduinOSHome.Services;
using Aiursoft.AnduinOSHome.Services.FileStorage;
using Microsoft.AspNetCore.Mvc;

namespace Aiursoft.AnduinOSHome.Views.Shared.Components.MarketingNavbar;

public class MarketingNavbar(
    GlobalSettingsService globalSettingsService,
    StorageService storageService) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(MarketingNavbarViewModel? model = null)
    {
        model ??= new MarketingNavbarViewModel();
        model.ProjectName = await globalSettingsService.GetSettingValueAsync(SettingsMap.ProjectName);
        var logoPath = await globalSettingsService.GetSettingValueAsync(SettingsMap.ProjectLogo);
        if (!string.IsNullOrWhiteSpace(logoPath))
        {
            model.LogoUrl = storageService.RelativePathToInternetUrl(logoPath, HttpContext);
        }

        if (string.IsNullOrWhiteSpace(model.ActiveNavItem))
        {
            model.ActiveNavItem = ResolveActiveNavItem();
        }

        return View(model);
    }

    private string ResolveActiveNavItem()
    {
        var controller = ViewContext.RouteData.Values["controller"]?.ToString();
        var action = ViewContext.RouteData.Values["action"]?.ToString();

        if (string.Equals(controller, "Hardware", StringComparison.OrdinalIgnoreCase))
        {
            return "Hardware";
        }

        if (string.Equals(controller, "OfflineUpdates", StringComparison.OrdinalIgnoreCase))
        {
            return "Pro";
        }

        if (string.Equals(controller, "Home", StringComparison.OrdinalIgnoreCase))
        {
            if (string.Equals(action, "Pro", StringComparison.OrdinalIgnoreCase))
            {
                return "Pro";
            }

            if (string.Equals(action, "UnderTheHood", StringComparison.OrdinalIgnoreCase))
            {
                return "UnderTheHood";
            }
        }

        return string.Empty;
    }
}
