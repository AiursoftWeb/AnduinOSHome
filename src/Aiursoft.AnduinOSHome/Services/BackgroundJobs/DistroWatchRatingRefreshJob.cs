using Aiursoft.Canon.BackgroundJobs;

namespace Aiursoft.AnduinOSHome.Services.BackgroundJobs;

public class DistroWatchRatingRefreshJob(
    DistroWatchRatingService ratingService) : IBackgroundJob
{
    public string Name => "DistroWatch Rating Refresh";

    public string Description =>
        "Fetches and caches the live AnduinOS community rating from DistroWatch every 6 hours " +
        "without blocking homepage or press page rendering.";

    public async Task ExecuteAsync()
    {
        await ratingService.RefreshAsync();
    }
}
