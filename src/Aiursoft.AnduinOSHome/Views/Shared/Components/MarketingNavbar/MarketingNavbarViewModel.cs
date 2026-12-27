namespace Aiursoft.AnduinOSHome.Views.Shared.Components.MarketingNavbar;

public class MarketingNavbarViewModel
{
    public string ProjectName { get; set; } = "AnduinOS Home";
    public string LogoUrl { get; set; } = "/logo.svg";
    public string ActiveNavItem { get; set; } = string.Empty;

    public bool IsActive(string navItem) =>
        string.Equals(ActiveNavItem, navItem, StringComparison.OrdinalIgnoreCase);
}
