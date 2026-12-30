using System.Globalization;
using Aiursoft.AnduinOSHome.Configuration;
using Aiursoft.AnduinOSHome.Services;
using Aiursoft.UiStack.Layout;

namespace Aiursoft.AnduinOSHome.Models.HomeViewModels;

public class IndexViewModel : UiStackLayoutViewModel
{
    public IndexViewModel()
    {
        PageTitle = "Familiar & Easy-to-Use Linux Desktop";
    }

    public required IReadOnlyDictionary<string, ReleaseArtifact> ResoluteArtifacts { get; init; }
    public required IReadOnlyDictionary<string, ReleaseArtifact> StonkingArtifacts { get; init; }

    public bool PreviewEnabled { get; init; }
    public string PreviewActivationCode { get; init; } = string.Empty;
    public int PreviewDurationDays { get; init; } = 30;
    public DateOnly? PreviewEndsOn { get; init; }
    public DistroWatchRating? DistroWatchRating { get; init; }

    public string? FormattedPreviewEndsOn => ProPreviewOptions.FormatEndsOn(PreviewEndsOn, CultureInfo.CurrentUICulture);
}
