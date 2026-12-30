using System.Globalization;
using System.Net;
using System.Xml.Linq;
using Aiursoft.AnduinOSHome.Entities;
using Microsoft.Extensions.Localization;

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
        Assert.Contains("Disallow: /Culture/", body, StringComparison.Ordinal);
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
        Assert.IsTrue(locs.Any(u => u.EndsWith("/under-the-hood", StringComparison.Ordinal)), "/under-the-hood missing from sitemap.");
        Assert.IsFalse(locs.Any(u => u.EndsWith("/recovery", StringComparison.Ordinal)), "/recovery should not be in sitemap.");
        Assert.IsTrue(locs.Any(u => u.EndsWith("/trust", StringComparison.Ordinal)), "/trust missing from sitemap.");
        Assert.IsTrue(locs.Any(u => u.EndsWith("/Compare.html", StringComparison.Ordinal)), "/Compare.html missing from sitemap.");
        Assert.IsTrue(locs.Any(u => u.EndsWith("/Hardware", StringComparison.Ordinal)), "/Hardware missing from sitemap.");
        Assert.IsTrue(locs.Any(u => u.EndsWith("/pro", StringComparison.Ordinal)), "/pro missing from sitemap.");
        Assert.IsTrue(locs.Any(u => u.EndsWith("/pro/offline-update-package", StringComparison.Ordinal)), "/pro/offline-update-package missing from sitemap.");
        Assert.IsTrue(locs.Any(u => u.EndsWith("/hardware/seo-published-laptop", StringComparison.Ordinal)), "Published hardware missing from sitemap.");
        Assert.IsFalse(locs.Any(u => u.Contains("seo-draft-laptop", StringComparison.Ordinal)), "Draft hardware must not appear in sitemap.");
        Assert.IsFalse(locs.Any(u => u.Contains("seo-archived-laptop", StringComparison.Ordinal)), "Archived hardware must not appear in sitemap.");
    }

    [TestMethod]
    public async Task GetLlmsTxtProvidesAuthoritativeIndexForAiAndSearchCrawlers()
    {
        var response = await Http.GetAsync("/llms.txt");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("text/plain", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("# AnduinOS", body, StringComparison.Ordinal);
        Assert.Contains("AnduinOS 2.0.7 LTS", body, StringComparison.Ordinal);
        Assert.Contains("AnduinOS 2.1.1", body, StringComparison.Ordinal);
        Assert.Contains("/press", body, StringComparison.Ordinal);
        Assert.Contains("/HistoryBuilds.html", body, StringComparison.Ordinal);
        Assert.Contains("https://docs.anduinos.com/Differences-From-Ubuntu.html", body, StringComparison.Ordinal);
        Assert.Contains("https://docs.anduinos.com/Install/Dual-Boot-With-Windows.html", body, StringComparison.Ordinal);
        Assert.Contains("safety-gated guided NTFS shrink starting in AnduinOS 2.0.8 / 2.1.2", body, StringComparison.Ordinal);
        Assert.DoesNotContain("without auto-shrinking Windows partitions", body, StringComparison.Ordinal);
        Assert.Contains("https://docs.anduinos.com/Skills/System-Management/Btrfs-Backup-and-Recovery.html", body, StringComparison.Ordinal);
        Assert.Contains("leadership@aiursoft.com", body, StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task GetTrustPageRendersTransparencyCommitmentsAndNavigationLinks()
    {
        var indexHtml = await (await Http.GetAsync("/")).Content.ReadAsStringAsync();
        Assert.Contains("href=\"/trust\"", indexHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/Compare.html\"", indexHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/Hardware\"", indexHtml, StringComparison.Ordinal);

        var response = await Http.GetAsync("/trust");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        var decoded = WebUtility.HtmlDecode(html);

        Assert.Contains("<link rel=\"canonical\" href=\"https://www.anduinos.com/trust\">", html, StringComparison.Ordinal);
        Assert.Contains("<meta property=\"og:title\" content=\"Security &amp; Transparency | AnduinOS\">", html, StringComparison.Ordinal);
        Assert.Contains("Open Source Code", decoded, StringComparison.Ordinal);
        Assert.Contains("Privacy & Telemetry", decoded, StringComparison.Ordinal);
        Assert.Contains("Verification & Secure Boot", decoded, StringComparison.Ordinal);
        Assert.Contains("What Changes from Ubuntu", decoded, StringComparison.Ordinal);
        Assert.Contains("Downloads & Mirrors", decoded, StringComparison.Ordinal);
        Assert.Contains("Governance & Contact", decoded, StringComparison.Ordinal);
        Assert.Contains("AIURSOFT LIMITED", decoded, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-2", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Instead of asking you to take our word for it", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("never silently forced", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Community Edition", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("AnduinOS Community", decoded, StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task PublicPagesRenderCanonicalDescriptionHeadingAndThankYouNoIndex()
    {
        var compareHtml = await Http.GetStringAsync("/Compare.html");
        Assert.Contains("<h1>", compareHtml, StringComparison.Ordinal);
        Assert.Contains("<link rel=\"canonical\" href=\"https://www.anduinos.com/Compare.html\">", compareHtml, StringComparison.Ordinal);
        Assert.Contains("<meta property=\"og:title\" content=\"Compare AnduinOS vs Zorin OS, Linux Mint &amp; Ubuntu\">", compareHtml, StringComparison.Ordinal);
        Assert.Contains("<meta name=\"description\"", compareHtml, StringComparison.Ordinal);

        var hardwareIndexHtml = await Http.GetStringAsync("/Hardware");
        Assert.Contains("<link rel=\"canonical\" href=\"https://www.anduinos.com/Hardware\">", hardwareIndexHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("<meta name=\"robots\" content=\"noindex, follow\">", hardwareIndexHtml, StringComparison.Ordinal);

        foreach (var filteredPath in new[]
                 {
                     "/Hardware?search=thinkpad",
                     "/Hardware?deviceType=Laptop",
                     "/Hardware?architecture=amd64",
                     "/Hardware?teamOnly=true",
                     "/Hardware?page=2"
                 })
        {
            var filteredHtml = await Http.GetStringAsync(filteredPath);
            Assert.Contains("<meta name=\"robots\" content=\"noindex, follow\">", filteredHtml, StringComparison.Ordinal);
            Assert.Contains("<link rel=\"canonical\" href=\"https://www.anduinos.com/Hardware\">", filteredHtml, StringComparison.Ordinal);
        }

        var thankYouHtml = await Http.GetStringAsync("/thankyou.html?download=amd64&version=2.0.6");
        Assert.Contains("<meta name=\"robots\" content=\"noindex, follow\">", thankYouHtml, StringComparison.Ordinal);
        Assert.Contains("<link rel=\"canonical\" href=\"https://www.anduinos.com/thankyou.html\">", thankYouHtml, StringComparison.Ordinal);
        Assert.Contains("<meta name=\"description\"", thankYouHtml, StringComparison.Ordinal);

        foreach (var path in new[] { "/privacy.html", "/terms.html", "/refund.html", "/pro/offline-update-package" })
        {
            var html = await Http.GetStringAsync(path);
            Assert.Contains($"<link rel=\"canonical\" href=\"https://www.anduinos.com{path}\">", html, StringComparison.Ordinal);
            Assert.Contains("<meta name=\"description\"", html, StringComparison.Ordinal);
        }

        using (var scope = Server!.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AnduinOSHomeDbContext>();
            db.Set<Hardware>().Add(new Hardware
            {
                Slug = "seo-meta-thinkpad",
                Brand = "Lenovo",
                Model = "ThinkPad X1",
                Architecture = "amd64",
                Publication = HardwarePublication.Published,
                Translations =
                [
                    new HardwareTranslation
                    {
                        Culture = "en",
                        Description = "Tested Linux laptop running AnduinOS smoothly."
                    }
                ]
            });
            await db.SaveChangesAsync();
        }

        var hardwareHtml = await Http.GetStringAsync("/hardware/seo-meta-thinkpad");
        Assert.Contains("<link rel=\"canonical\" href=\"https://www.anduinos.com/hardware/seo-meta-thinkpad\" />", hardwareHtml, StringComparison.Ordinal);
        Assert.Contains("<meta name=\"description\" content=\"Tested Linux laptop running AnduinOS smoothly.\" />", hardwareHtml, StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task PublicPagesResolveLocalizedTitleAndViewResourcesUnderNonEnglishCulture()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/trust");
        request.Headers.AcceptLanguage.ParseAdd("zh-CN,zh;q=0.9");
        var response = await Http.SendAsync(request);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Contains("lang=\"zh-CN\"", html, StringComparison.Ordinal);
        Assert.Contains("<title>安全与透明 | AnduinOS</title>", html, StringComparison.Ordinal);

        using var uthRequest = new HttpRequestMessage(HttpMethod.Get, "/under-the-hood");
        uthRequest.Headers.AcceptLanguage.ParseAdd("zh-CN,zh;q=0.9");
        var uthResponse = await Http.SendAsync(uthRequest);
        Assert.AreEqual(HttpStatusCode.OK, uthResponse.StatusCode);
        var uthHtml = WebUtility.HtmlDecode(await uthResponse.Content.ReadAsStringAsync());
        Assert.Contains("<title>底层架构与工程透明 | AnduinOS</title>", uthHtml, StringComparison.Ordinal);

        using var proRequest = new HttpRequestMessage(HttpMethod.Get, "/pro");
        proRequest.Headers.AcceptLanguage.ParseAdd("zh-CN,zh;q=0.9");
        var proResponse = await Http.SendAsync(proRequest);
        Assert.AreEqual(HttpStatusCode.OK, proResponse.StatusCode);
        var proHtml = WebUtility.HtmlDecode(await proResponse.Content.ReadAsStringAsync());
        Assert.Contains("lang=\"zh-CN\"", proHtml, StringComparison.Ordinal);

        var factory = GetService<IStringLocalizerFactory>();
        var assemblyName = typeof(Startup).Assembly.GetName().Name!;
        var trustLocalizer = factory.Create("Views.Home.Trust", assemblyName);
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("zh-CN");
            var localizedTitle = trustLocalizer["Security & Transparency"];
            Assert.IsFalse(localizedTitle.ResourceNotFound, "Expected zh-CN resource for Views.Home.Trust.");
            Assert.AreNotEqual("Security & Transparency", localizedTitle.Value);

            var uthLocalizer = factory.Create("Views.Home.UnderTheHood", assemblyName);
            var uthHeadline = uthLocalizer["A ground-up GTK4 native installer."];
            Assert.IsFalse(uthHeadline.ResourceNotFound, "Expected zh-CN resource for Views.Home.UnderTheHood.");
            Assert.AreEqual("从零打造的 GTK4 原生安装器。", uthHeadline.Value);

            var proLocalizer = factory.Create("Views.Home.Pro", assemblyName);
            var proLedgerTitle = proLocalizer["How rollback & recovery work under the hood"];
            Assert.IsFalse(proLedgerTitle.ResourceNotFound, "Expected zh-CN resource for Views.Home.Pro.");
            Assert.AreEqual("底层机制：Btrfs 快照与系统恢复", proLedgerTitle.Value);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }
}
