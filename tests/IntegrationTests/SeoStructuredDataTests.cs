using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Aiursoft.AnduinOSHome.Entities;
using Aiursoft.AnduinOSHome.Models.HomeViewModels;

namespace Aiursoft.AnduinOSHome.Tests.IntegrationTests;

[TestClass]
public class SeoStructuredDataTests : TestBase
{
    private static readonly Regex JsonLdScriptRegex = new(
        @"<script\s+type=""application/ld\+json""\s*>(.*?)</script>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    [TestMethod]
    public async Task HomePageEmitsValidSoftwareApplicationOrganizationAndFaqJsonLd()
    {
        var html = await Http.GetStringAsync("/");
        var docs = ExtractJsonLdDocuments(html);
        Assert.AreEqual(2, docs.Count, "Expected graph + FAQPage JSON-LD blocks on homepage.");

        var graphNodes = GetGraphNodes(docs[0]);
        var org = FindNodeByType(graphNodes, "Organization");
        Assert.AreEqual("AIURSOFT LIMITED", org.GetProperty("name").GetString());
        Assert.AreEqual("https://www.aiursoft.com", org.GetProperty("url").GetString());

        var website = FindNodeByType(graphNodes, "WebSite");
        Assert.AreEqual("https://www.anduinos.com/", website.GetProperty("url").GetString());

        var app = FindNodeByType(graphNodes, "SoftwareApplication");
        Assert.AreEqual("AnduinOS", app.GetProperty("name").GetString());
        Assert.AreEqual(VersionData.Resolute.LatestPatch, app.GetProperty("softwareVersion").GetString());
        Assert.AreEqual(
            VersionData.Resolute.Released.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            app.GetProperty("datePublished").GetString());
        Assert.AreEqual("OperatingSystem", app.GetProperty("applicationCategory").GetString());
        Assert.IsTrue(app.GetProperty("isAccessibleForFree").GetBoolean());
        Assert.IsTrue(app.GetProperty("downloadUrl").GetString()!.EndsWith(".iso", StringComparison.OrdinalIgnoreCase));
        Assert.AreEqual("0", app.GetProperty("offers").GetProperty("price").GetString());
        Assert.AreEqual("USD", app.GetProperty("offers").GetProperty("priceCurrency").GetString());

        var faqRoot = docs[1].RootElement;
        Assert.AreEqual("FAQPage", faqRoot.GetProperty("@type").GetString());
        var questions = faqRoot.GetProperty("mainEntity").EnumerateArray().ToList();
        Assert.AreEqual(6, questions.Count);
        Assert.IsTrue(questions.All(q =>
            q.GetProperty("@type").GetString() == "Question" &&
            !string.IsNullOrWhiteSpace(q.GetProperty("name").GetString()) &&
            !string.IsNullOrWhiteSpace(q.GetProperty("acceptedAnswer").GetProperty("text").GetString())));
    }

    [TestMethod]
    public async Task ProPageEmitsValidSoftwareApplicationOfferAndFaqJsonLd()
    {
        var html = await Http.GetStringAsync("/pro");
        var docs = ExtractJsonLdDocuments(html);
        Assert.AreEqual(2, docs.Count, "Expected graph + FAQPage JSON-LD blocks on /pro.");

        var graphNodes = GetGraphNodes(docs[0]);
        var proApp = FindNodeByType(graphNodes, "SoftwareApplication");
        Assert.AreEqual("AnduinOS 2 Pro", proApp.GetProperty("name").GetString());
        Assert.AreEqual(VersionData.Resolute.LatestPatch, proApp.GetProperty("softwareVersion").GetString());
        Assert.AreEqual("29", proApp.GetProperty("offers").GetProperty("price").GetString());
        Assert.AreEqual("USD", proApp.GetProperty("offers").GetProperty("priceCurrency").GetString());
        _ = FindNodeByType(graphNodes, "BreadcrumbList");

        var faqRoot = docs[1].RootElement;
        Assert.AreEqual("FAQPage", faqRoot.GetProperty("@type").GetString());
        var questions = faqRoot.GetProperty("mainEntity").EnumerateArray().ToList();
        Assert.AreEqual(5, questions.Count);
        Assert.AreEqual("Why is disk protection a Pro feature?", questions[0].GetProperty("name").GetString());
        Assert.AreEqual("Is Pro a subscription?", questions[1].GetProperty("name").GetString());
    }

    [TestMethod]
    public async Task TrustAndPublicGuidePagesEmitValidJsonLdWithBreadcrumbs()
    {
        var trustHtml = await Http.GetStringAsync("/trust");
        var trustDocs = ExtractJsonLdDocuments(trustHtml);
        Assert.AreEqual(1, trustDocs.Count);
        var trustNodes = GetGraphNodes(trustDocs[0]);
        var aboutPage = FindNodeByType(trustNodes, "AboutPage");
        Assert.AreEqual("https://www.anduinos.com/trust", aboutPage.GetProperty("url").GetString());
        _ = FindNodeByType(trustNodes, "Organization");
        _ = FindNodeByType(trustNodes, "BreadcrumbList");

        var pageExpectations = new (string Path, string ExpectedType)[]
        {
            ("/under-the-hood", "TechArticle"),
            ("/Compare.html", "WebPage"),
            ("/Container.html", "SoftwareApplication"),
            ("/HistoryBuilds.html", "WebPage"),
            ("/MigrateFrom1x.html", "TechArticle"),
            ("/Hardware", "CollectionPage")
        };

        var recoveryHtml = await Http.GetStringAsync("/recovery");
        var recoveryDocs = ExtractJsonLdDocuments(recoveryHtml);
        Assert.AreEqual(2, recoveryDocs.Count, "Expected graph + FAQPage JSON-LD blocks on /recovery.");
        var recoveryNodes = GetGraphNodes(recoveryDocs[0]);
        var recoveryPage = FindNodeByType(recoveryNodes, "WebPage");
        Assert.AreEqual("https://www.anduinos.com/recovery", recoveryPage.GetProperty("url").GetString());
        _ = FindNodeByType(recoveryNodes, "Organization");
        _ = FindNodeByType(recoveryNodes, "BreadcrumbList");
        var recoveryFaqRoot = recoveryDocs[1].RootElement;
        Assert.AreEqual("FAQPage", recoveryFaqRoot.GetProperty("@type").GetString());
        Assert.AreEqual(5, recoveryFaqRoot.GetProperty("mainEntity").GetArrayLength());

        foreach (var (path, expectedType) in pageExpectations)
        {
            var html = await Http.GetStringAsync(path);
            var docs = ExtractJsonLdDocuments(html);
            Assert.AreEqual(1, docs.Count, $"Expected 1 JSON-LD block on {path}.");
            var nodes = GetGraphNodes(docs[0]);
            _ = FindNodeByType(nodes, expectedType);
            _ = FindNodeByType(nodes, "BreadcrumbList");
        }
    }

    [TestMethod]
    public async Task HardwareDetailsEmitsValidJsonLdAndSanitizesScriptBreakoutPayload()
    {
        const string xssPayload = "</script><script>alert('xss')</script>";
        using (var scope = Server!.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AnduinOSHomeDbContext>();
            db.Set<Hardware>().Add(new Hardware
            {
                Slug = "jsonld-xss-safe-laptop",
                Brand = $"TestBrand {xssPayload}",
                Model = "SecureBook 14",
                Sku = "SB14-001",
                Architecture = "amd64",
                Publication = HardwarePublication.Published,
                VerifiedAt = new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc),
                Translations =
                [
                    new HardwareTranslation
                    {
                        Culture = "en",
                        Description = $"Runs smoothly with {xssPayload} safely escaped."
                    }
                ]
            });
            await db.SaveChangesAsync();
        }

        var response = await Http.GetAsync("/hardware/jsonld-xss-safe-laptop");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain(xssPayload, html, StringComparison.OrdinalIgnoreCase);

        var docs = ExtractJsonLdDocuments(html);
        Assert.AreEqual(1, docs.Count);
        var nodes = GetGraphNodes(docs[0]);
        var article = FindNodeByType(nodes, "TechArticle");
        Assert.AreEqual("https://www.anduinos.com/hardware/jsonld-xss-safe-laptop", article.GetProperty("url").GetString());
        Assert.AreEqual("2026-12-06", article.GetProperty("dateModified").GetString());
        var product = article.GetProperty("about");
        Assert.AreEqual("Product", product.GetProperty("@type").GetString());
        Assert.AreEqual("SB14-001", product.GetProperty("sku").GetString());
        Assert.Contains(xssPayload, product.GetProperty("description").GetString()!, StringComparison.Ordinal);

        var breadcrumb = FindNodeByType(nodes, "BreadcrumbList");
        Assert.AreEqual(3, breadcrumb.GetProperty("itemListElement").GetArrayLength());
    }

    private static List<JsonDocument> ExtractJsonLdDocuments(string html)
    {
        var matches = JsonLdScriptRegex.Matches(html);
        var docs = new List<JsonDocument>(matches.Count);
        foreach (Match match in matches)
        {
            var rawJson = match.Groups[1].Value.Trim();
            Assert.IsFalse(string.IsNullOrWhiteSpace(rawJson), "JSON-LD script block must not be empty.");
            var doc = JsonDocument.Parse(rawJson);
            Assert.AreEqual("https://schema.org", doc.RootElement.GetProperty("@context").GetString());
            docs.Add(doc);
        }

        return docs;
    }

    private static List<JsonElement> GetGraphNodes(JsonDocument doc)
    {
        return doc.RootElement.GetProperty("@graph").EnumerateArray().ToList();
    }

    private static JsonElement FindNodeByType(IEnumerable<JsonElement> nodes, string type)
    {
        foreach (var node in nodes)
        {
            if (node.TryGetProperty("@type", out var typeProp) &&
                string.Equals(typeProp.GetString(), type, StringComparison.Ordinal))
            {
                return node;
            }
        }

        Assert.Fail($"Could not find JSON-LD node with @type='{type}'.");
        return default;
    }
}
