using System.Net;
using System.Text;
using Aiursoft.AnduinOSHome.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace Aiursoft.AnduinOSHome.Tests.UnitTests;

[TestClass]
public class DistroWatchRatingServiceTests
{
    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => handler(request, cancellationToken);
    }

    [TestMethod]
    public void ParseRating_RealDistroWatchHtmlWithInlineTags_ExtractsScoreAndReviewCount()
    {
        const string html = """
            <td>Average rating<br /><div style="font-size: 64px; text-align: left">9.0</div>from <b>53</b> review(s)<br /></td>
            """;

        var rating = DistroWatchRatingService.ParseRating(html);

        Assert.IsNotNull(rating);
        Assert.AreEqual(9.0m, rating.Score);
        Assert.AreEqual("9.0", rating.FormattedScore);
        Assert.AreEqual(53, rating.ReviewCount);
    }

    [TestMethod]
    public void ParseRating_IntegerScoreAndCommaSeparatedReviewCount_Succeeds()
    {
        const string html = "Average rating<br /><div>9</div>from <b>1,234</b> review(s)<br />";

        var rating = DistroWatchRatingService.ParseRating(html);

        Assert.IsNotNull(rating);
        Assert.AreEqual(9m, rating.Score);
        Assert.AreEqual("9.0", rating.FormattedScore);
        Assert.AreEqual(1234, rating.ReviewCount);
    }

    [TestMethod]
    public void ParseRating_ValidDistroWatchHtml_ExtractsScoreAndReviewCount()
    {
        const string html = """
            <html><body>
            <div>Average rating 9.0 from 53 reviews.</div>
            </body></html>
            """;

        var rating = DistroWatchRatingService.ParseRating(html);

        Assert.IsNotNull(rating);
        Assert.AreEqual(9.0m, rating.Score);
        Assert.AreEqual("9.0", rating.FormattedScore);
        Assert.AreEqual(53, rating.ReviewCount);
    }

    [TestMethod]
    public void ParseRating_SingleReviewAndExtraWhitespace_Succeeds()
    {
        var rating = DistroWatchRatingService.ParseRating("  average   rating  8.7  from   1   review ");

        Assert.IsNotNull(rating);
        Assert.AreEqual(8.7m, rating.Score);
        Assert.AreEqual("8.7", rating.FormattedScore);
        Assert.AreEqual(1, rating.ReviewCount);
    }

    [TestMethod]
    public void ParseRating_InvalidOrOutOfRange_ReturnsNull()
    {
        Assert.IsNull(DistroWatchRatingService.ParseRating(null));
        Assert.IsNull(DistroWatchRatingService.ParseRating(string.Empty));
        Assert.IsNull(DistroWatchRatingService.ParseRating("No rating available"));
        Assert.IsNull(DistroWatchRatingService.ParseRating("Average rating 10.5 from 10 reviews"));
        Assert.IsNull(DistroWatchRatingService.ParseRating("Average rating 9.0 from 0 reviews"));
    }

    [TestMethod]
    public async Task RefreshAsync_Success_PopulatesMemoryCache()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        Uri? requestedUri = null;
        string? userAgent = null;
        using var http = new HttpClient(new StubHttpMessageHandler((req, _) =>
        {
            requestedUri = req.RequestUri;
            userAgent = req.Headers.UserAgent.ToString();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("<p>Average rating 9.2 from 61 reviews</p>", Encoding.UTF8, "text/html")
            });
        }));
        http.DefaultRequestHeaders.UserAgent.ParseAdd("AnduinOSHome/1.0");

        var service = new DistroWatchRatingService(http, cache, NullLogger<DistroWatchRatingService>.Instance);
        Assert.IsNull(service.GetCachedRating());

        var result = await service.RefreshAsync();

        Assert.IsNotNull(result);
        Assert.AreEqual(DistroWatchRatingService.RatingsUrl, requestedUri?.ToString());
        Assert.AreEqual("AnduinOSHome/1.0", userAgent);
        Assert.AreEqual("9.2", result.FormattedScore);
        Assert.AreEqual(61, result.ReviewCount);
        Assert.AreEqual(result, service.GetCachedRating());
    }

    [TestMethod]
    public async Task RefreshAsync_HttpFailureOrException_FailsGracefullyWithoutThrowingAndPreservesCache()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        using var failingHttp = new HttpClient(new StubHttpMessageHandler((_, _) =>
            throw new HttpRequestException("Simulated network outage")));

        var service = new DistroWatchRatingService(failingHttp, cache, NullLogger<DistroWatchRatingService>.Instance);

        // Cold cache remains null on failure
        Assert.IsNull(await service.RefreshAsync());
        Assert.IsNull(service.GetCachedRating());

        // Existing cached rating is preserved when a subsequent refresh fails
        var existing = new DistroWatchRating(9.0m, 53, DateTime.UtcNow);
        service.SetCachedRating(existing);
        Assert.IsNull(await service.RefreshAsync());
        Assert.AreEqual(existing, service.GetCachedRating());

        // Non-200 HTTP status also degrades gracefully
        using var status503Http = new HttpClient(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable))));
        var service503 = new DistroWatchRatingService(status503Http, cache, NullLogger<DistroWatchRatingService>.Instance);
        Assert.IsNull(await service503.RefreshAsync());
        Assert.AreEqual(existing, service503.GetCachedRating());
    }
}
