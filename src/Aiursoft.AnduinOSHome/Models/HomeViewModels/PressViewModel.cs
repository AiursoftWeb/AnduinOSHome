using System.Globalization;
using Aiursoft.AnduinOSHome.Configuration;
using Aiursoft.AnduinOSHome.Services;
using Aiursoft.UiStack.Layout;

namespace Aiursoft.AnduinOSHome.Models.HomeViewModels;

public class PressViewModel : UiStackLayoutViewModel
{
    public PressViewModel()
    {
        PageTitle = "Press Kit";
    }

    public required IReadOnlyDictionary<string, ReleaseArtifact> ResoluteArtifacts { get; init; }
    public required IReadOnlyDictionary<string, ReleaseArtifact> StonkingArtifacts { get; init; }

    public bool PreviewEnabled { get; init; }
    public string PreviewActivationCode { get; init; } = string.Empty;
    public int PreviewDurationDays { get; init; } = 30;
    public DateOnly? PreviewEndsOn { get; init; }
    public string PreviewFeedbackUrl { get; init; } = string.Empty;
    public DistroWatchRating? DistroWatchRating { get; init; }

    public string? FormattedPreviewEndsOn => ProPreviewOptions.FormatEndsOn(PreviewEndsOn, CultureInfo.CurrentUICulture);
}
