using Aiursoft.AnduinOSHome.Configuration;
using Aiursoft.UiStack.Layout;

namespace Aiursoft.AnduinOSHome.Models.HomeViewModels;

public class IndexViewModel : UiStackLayoutViewModel
{
    public IndexViewModel()
    {
        PageTitle = "Free Windows 11-Like Ubuntu Linux (No Snap)";
    }

    public required IReadOnlyDictionary<string, ReleaseArtifact> ResoluteArtifacts { get; init; }
    public required IReadOnlyDictionary<string, ReleaseArtifact> StonkingArtifacts { get; init; }
}
