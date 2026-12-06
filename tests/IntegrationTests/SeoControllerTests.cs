using System.Net;
using System.Xml.Linq;
using Aiursoft.AnduinOSHome.Entities;

namespace Aiursoft.AnduinOSHome.Tests.IntegrationTests;

[TestClass]
public class SeoControllerTests : TestBase
{
    private static readonly XNamespace SitemapNs = "http://www.sitemaps.org/schemas/sitemap/0.9";

    [TestMethod]
    public async Task GetRobotsTxtAllowsPublicCrawlingAndAdvertisesSitemap()
    {
        var response = await Http.GetAsync("/robots.txt");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("text/plain", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("User-agent: *", body, StringComparison.Ordinal);
        Assert.Contains("Allow: /", body, StringComparison.Ordinal);
        Assert.Contains("Disallow: /Account/", body, StringComparison.Ordinal);
        Assert.Contains("Disallow: /Manage/", body, StringComparison.Ordinal);
        Assert.Contains("Sitemap: ", body, StringComparison.Ordinal);
        Assert.Contains("/sitemap.xml", body, StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task GetSitemapXmlIncludesPublicPagesAndPublishedHardwareOnly()
    {
        using (var scope = Server!.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AnduinOSHomeDbContext>();
            db.Set<Hardware>().AddRange(
                new Hardware
                {
                    Slug = "seo-published-laptop",
                    Brand = "TestBrand",
                    Model = "Published Laptop",
                    Architecture = "amd64",
                    Publication = HardwarePublication.Published,
                    UpdatedAt = new DateTime(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc)
                },
                new Hardware
                {
                    Slug = "seo-draft-laptop",
                    Brand = "TestBrand",
                    Model = "Draft Laptop",
                    Architecture = "amd64",
                    Publication = HardwarePublication.Draft
                },
                new Hardware
                {
                    Slug = "seo-archived-laptop",
                    Brand = "TestBrand",
                    Model = "Archived Laptop",
                    Architecture = "amd64",
                    Publication = HardwarePublication.Archived
                });
            await db.SaveChangesAsync();
        }

        var response = await Http.GetAsync("/sitemap.xml");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("application/xml", response.Content.Headers.ContentType?.MediaType);

        var xmlText = await response.Content.ReadAsStringAsync();
        var doc = XDocument.Parse(xmlText);
        var locs = doc.Descendants(SitemapNs + "loc").Select(e => e.Value).ToList();

        Assert.IsTrue(locs.Any(u => u.EndsWith("/", StringComparison.Ordinal)), "Root URL missing from sitemap.");
        Assert.IsTrue(locs.Any(u => u.EndsWith("/trust", StringComparison.Ordinal)), "/trust missing from sitemap.");
        Assert.IsTrue(locs.Any(u => u.EndsWith("/Compare.html", StringComparison.Ordinal)), "/Compare.html missing from sitemap.");
        Assert.IsTrue(locs.Any(u => u.EndsWith("/Hardware", StringComparison.Ordinal)), "/Hardware missing from sitemap.");
        Assert.IsTrue(locs.Any(u => u.EndsWith("/pro", StringComparison.Ordinal)), "/pro missing from sitemap.");
        Assert.IsTrue(locs.Any(u => u.EndsWith("/hardware/seo-published-laptop", StringComparison.Ordinal)), "Published hardware missing from sitemap.");
        Assert.IsFalse(locs.Any(u => u.Contains("seo-draft-laptop", StringComparison.Ordinal)), "Draft hardware must not appear in sitemap.");
        Assert.IsFalse(locs.Any(u => u.Contains("seo-archived-laptop", StringComparison.Ordinal)), "Archived hardware must not appear in sitemap.");
    }

    [TestMethod]
    public async Task GetTrustPageRendersTransparencyCommitmentsAndNavigationLinks()
    {
        var indexHtml = await (await Http.GetAsync("/")).Content.ReadAsStringAsync();
        Assert.Contains("href=\"/trust\"", indexHtml, StringComparison.Ordinal);

        var response = await Http.GetAsync("/trust");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        var decoded = WebUtility.HtmlDecode(html);

        Assert.Contains("<link rel=\"canonical\" href=\"https://www.anduinos.com/trust\">", html, StringComparison.Ordinal);
        Assert.Contains("100% Open Source & Auditable (GPLv3)", decoded, StringComparison.Ordinal);
        Assert.Contains("Zero OS Telemetry", decoded, StringComparison.Ordinal);
        Assert.Contains("Cryptographic Verification & Boot Chain", decoded, StringComparison.Ordinal);
        Assert.Contains("Exact Differences from Upstream Ubuntu", decoded, StringComparison.Ordinal);
        Assert.Contains("Neutral Global Infrastructure & Mirrors", decoded, StringComparison.Ordinal);
        Assert.Contains("AIURSOFT LIMITED", decoded, StringComparison.Ordinal);
        Assert.Contains("79541265", decoded, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-2", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Community Edition", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("AnduinOS Community", decoded, StringComparison.Ordinal);
    }
}
