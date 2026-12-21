using System.Globalization;
using Aiursoft.AnduinOSHome.Configuration;
using Aiursoft.UiStack.Layout;

namespace Aiursoft.AnduinOSHome.Models.HomeViewModels;

public class ThankYouViewModel : UiStackLayoutViewModel
{
    public ThankYouViewModel()
    {
        PageTitle = "Thank you for downloading AnduinOS!";
    }

    public string DownloadUrl { get; init; } = string.Empty;
    public string IsoUrl { get; init; } = string.Empty;
    public string ChecksumUrl { get; init; } = string.Empty;
    public string IsoFileName { get; init; } = string.Empty;
    public string ReleaseVersion { get; init; } = string.Empty;
    public string IsoSize { get; init; } = string.Empty;
    public bool IsTorrent { get; init; }

    public bool PreviewEnabled { get; init; }
    public string PreviewActivationCode { get; init; } = string.Empty;
    public int PreviewDurationDays { get; init; } = 30;
    public DateOnly? PreviewEndsOn { get; init; }

    public string? FormattedPreviewEndsOn => ProPreviewOptions.FormatEndsOn(PreviewEndsOn, CultureInfo.CurrentUICulture);
}
