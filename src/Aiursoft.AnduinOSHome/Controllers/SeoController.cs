using System.Globalization;
using System.Text;
using System.Xml.Linq;
using Aiursoft.AnduinOSHome.Entities;
using Aiursoft.WebTools.Attributes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aiursoft.AnduinOSHome.Controllers;

[LimitPerMin]
public class SeoController(AnduinOSHomeDbContext db) : Controller
{
    private static readonly XNamespace SitemapNamespace = "http://www.sitemaps.org/schemas/sitemap/0.9";

    private static readonly (string Path, string ChangeFreq, string Priority)[] StaticPages =
    [
        ("/", "weekly", "1.0"),
        ("/under-the-hood", "monthly", "0.9"),
        ("/recovery", "monthly", "0.9"),
        ("/trust", "monthly", "0.9"),
        ("/Compare.html", "monthly", "0.9"),
        ("/Hardware", "weekly", "0.9"),
        ("/pro", "monthly", "0.8"),
        ("/pro/offline-update-package", "monthly", "0.7"),
        ("/Container.html", "monthly", "0.8"),
        ("/MigrateFrom1x.html", "monthly", "0.8"),
        ("/HistoryBuilds.html", "monthly", "0.7"),
        ("/privacy.html", "yearly", "0.4"),
        ("/terms.html", "yearly", "0.4"),
        ("/refund.html", "yearly", "0.4")
    ];

    [HttpGet("/robots.txt")]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
    public IActionResult Robots()
    {
        var baseUrl = GetPublicBaseUrl();
        var sb = new StringBuilder();
        sb.AppendLine("User-agent: *");
        sb.AppendLine("Allow: /");
        sb.AppendLine("Disallow: /Account/");
        sb.AppendLine("Disallow: /Manage/");
        sb.AppendLine("Disallow: /Dashboard/");
        sb.AppendLine("Disallow: /Users/");
        sb.AppendLine("Disallow: /Roles/");
        sb.AppendLine("Disallow: /Permissions/");
        sb.AppendLine("Disallow: /GlobalSettings/");
        sb.AppendLine("Disallow: /Jobs/");
        sb.AppendLine("Disallow: /System/");
        sb.AppendLine("Disallow: /ManageHardware/");
        sb.AppendLine("Disallow: /OobeFeedback/");
        sb.AppendLine("Disallow: /api/");
        sb.AppendLine("Disallow: /Culture/");
        sb.AppendLine();
        sb.AppendLine($"Sitemap: {baseUrl}/sitemap.xml");
        return Content(sb.ToString(), "text/plain", Encoding.UTF8);
    }

    [HttpGet("/sitemap.xml")]
    [ResponseCache(Duration = 1800, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Sitemap()
    {
        var baseUrl = GetPublicBaseUrl();
        var publishedHardware = await db.Set<Hardware>()
            .AsNoTracking()
            .Where(h => h.Publication == HardwarePublication.Published)
            .OrderBy(h => h.Slug)
            .Select(h => new { h.Slug, h.UpdatedAt })
            .ToListAsync();

        var urlset = new XElement(SitemapNamespace + "urlset");

        foreach (var (path, changeFreq, priority) in StaticPages)
        {
            urlset.Add(new XElement(
                SitemapNamespace + "url",
                new XElement(SitemapNamespace + "loc", $"{baseUrl}{path}"),
                new XElement(SitemapNamespace + "changefreq", changeFreq),
                new XElement(SitemapNamespace + "priority", priority)));
        }

        foreach (var item in publishedHardware)
        {
            var urlElement = new XElement(
                SitemapNamespace + "url",
                new XElement(SitemapNamespace + "loc", $"{baseUrl}/hardware/{Uri.EscapeDataString(item.Slug)}"),
                new XElement(SitemapNamespace + "changefreq", "monthly"),
                new XElement(SitemapNamespace + "priority", "0.7"));

            if (item.UpdatedAt > DateTime.MinValue)
            {
                urlElement.Add(new XElement(
                    SitemapNamespace + "lastmod",
                    item.UpdatedAt.ToUniversalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
            }

            urlset.Add(urlElement);
        }

        var document = new XDocument(new XDeclaration("1.0", "utf-8", null), urlset);
        return Content(document.Declaration + Environment.NewLine + document.Root, "application/xml", Encoding.UTF8);
    }

    private string GetPublicBaseUrl()
    {
        var host = Request.Host.Value;
        if (string.IsNullOrWhiteSpace(host) ||
            string.Equals(host, "www.anduinos.com", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(host, "anduinos.com", StringComparison.OrdinalIgnoreCase))
        {
            return "https://www.anduinos.com";
        }

        var scheme = string.IsNullOrWhiteSpace(Request.Scheme) ? "https" : Request.Scheme;
        return $"{scheme}://{host}";
    }
}
