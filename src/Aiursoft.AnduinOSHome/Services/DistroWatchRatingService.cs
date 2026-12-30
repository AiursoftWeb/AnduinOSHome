using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;

namespace Aiursoft.AnduinOSHome.Services;

public sealed record DistroWatchRating(decimal Score, int ReviewCount, DateTime FetchedAtUtc)
{
    public string FormattedScore => Score.ToString("0.0", CultureInfo.InvariantCulture);
}

public sealed partial class DistroWatchRatingService(
    HttpClient httpClient,
    IMemoryCache cache,
    ILogger<DistroWatchRatingService> logger)
{
    public const string RatingsUrl = "https://distrowatch.com/dwres.php?resource=ratings&distro=anduin";
    public const string CacheKey = "DistroWatch:AnduinOS:Rating";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);

    [GeneratedRegex(@"Average\s+rating(?:<[^>]+>|\s)+(\d+(?:\.\d+)?)(?:<[^>]+>|\s)+from(?:<[^>]+>|\s)+([\d,]+)(?:<[^>]+>|\s)+review", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RatingRegex();

    public DistroWatchRating? GetCachedRating()
    {
        return cache.TryGetValue<DistroWatchRating>(CacheKey, out var rating) ? rating : null;
    }

    public void SetCachedRating(DistroWatchRating rating)
    {
        cache.Set(CacheKey, rating, CacheDuration);
    }

    public static DistroWatchRating? ParseRating(string? html, DateTime? fetchedAtUtc = null)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var match = RatingRegex().Match(html);
        if (!match.Success)
        {
            return null;
        }

        var normalizedReviewCount = match.Groups[2].Value.Replace(",", string.Empty, StringComparison.Ordinal);
        if (!decimal.TryParse(match.Groups[1].Value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var score) ||
            !int.TryParse(normalizedReviewCount, NumberStyles.Integer, CultureInfo.InvariantCulture, out var reviewCount))
        {
            return null;
        }

        if (score is < 0m or > 10m || reviewCount <= 0)
        {
            return null;
        }

        return new DistroWatchRating(score, reviewCount, fetchedAtUtc ?? DateTime.UtcNow);
    }

    public async Task<DistroWatchRating?> RefreshAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await httpClient.GetAsync(RatingsUrl, HttpCompletionOption.ResponseContentRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "DistroWatch rating fetch returned HTTP {StatusCode}. Keeping existing cache state.",
                    (int)response.StatusCode);
                return null;
            }

            var html = await response.Content.ReadAsStringAsync(cancellationToken);
            var parsed = ParseRating(html);
            if (parsed is null)
            {
                logger.LogWarning("DistroWatch rating page did not contain a recognizable rating pattern.");
                return null;
            }

            SetCachedRating(parsed);
            logger.LogInformation(
                "Cached live DistroWatch rating: {Score}/10 from {Reviews} reviews.",
                parsed.FormattedScore,
                parsed.ReviewCount);
            return parsed;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to refresh DistroWatch rating. Falling back gracefully.");
            return null;
        }
    }
}
