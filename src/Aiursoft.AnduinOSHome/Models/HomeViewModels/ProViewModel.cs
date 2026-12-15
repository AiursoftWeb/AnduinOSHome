using Aiursoft.UiStack.Layout;

namespace Aiursoft.AnduinOSHome.Models.HomeViewModels;

public class ProViewModel : UiStackLayoutViewModel
{
    public ProViewModel()
    {
        PageTitle = "AnduinOS 2 Pro";
    }

    public bool PreviewEnabled { get; init; }

    public string PreviewActivationCode { get; init; } = string.Empty;

    public int PreviewDurationDays { get; init; } = 30;

    public string PreviewFeedbackUrl { get; init; } = string.Empty;
}
