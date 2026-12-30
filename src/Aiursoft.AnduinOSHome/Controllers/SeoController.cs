using System.Globalization;
using System.Text;
using System.Xml.Linq;
using Aiursoft.AnduinOSHome.Configuration;
using Aiursoft.AnduinOSHome.Entities;
using Aiursoft.AnduinOSHome.Models.HomeViewModels;
using Aiursoft.WebTools.Attributes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Aiursoft.AnduinOSHome.Controllers;

[LimitPerMin]
public class SeoController(
    AnduinOSHomeDbContext db,
    IOptions<ReleaseArtifactsOptions> releaseArtifacts,
    IOptions<ProPreviewOptions> proPreview) : Controller
{
    private static readonly XNamespace SitemapNamespace = "http://www.sitemaps.org/schemas/sitemap/0.9";

    private static readonly (string Path, string ChangeFreq, string Priority)[] StaticPages =
    [
        ("/", "weekly", "1.0"),
        ("/under-the-hood", "monthly", "0.9"),
        ("/trust", "monthly", "0.9"),
        ("/Compare.html", "monthly", "0.9"),
        ("/Hardware", "weekly", "0.9"),
        ("/pro", "monthly", "0.8"),
        ("/pro/offline-update-package", "monthly", "0.7"),
        ("/Container.html", "monthly", "0.8"),
        ("/MigrateFrom1x.html", "monthly", "0.8"),
        ("/HistoryBuilds.html", "monthly", "0.7"),
        ("/press", "monthly", "0.7"),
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

    [HttpGet("/llms.txt")]
    [ResponseCache(Duration = 1800, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> LlmsTxt()
    {
        var baseUrl = GetPublicBaseUrl();
        var lts = VersionData.Resolute;
        var latest = VersionData.Stonking;
        var ltsArtifacts = releaseArtifacts.Value.Versions[lts.LatestPatch];
        var preview = proPreview.Value;
        var publishedHardware = await db.Set<Hardware>()
            .AsNoTracking()
            .Where(h => h.Publication == HardwarePublication.Published)
            .OrderBy(h => h.Brand)
            .ThenBy(h => h.Model)
            .Select(h => new { h.Slug, h.Brand, h.Model, h.Architecture })
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("# AnduinOS");
        sb.AppendLine();
        sb.AppendLine("> AnduinOS is an open-source, Ubuntu-based Linux desktop distribution operated by AIURSOFT LIMITED (Hong Kong). Built with a declarative packaging pipeline and signed APT repositories, AnduinOS removes Snap in favor of Flatpak (Flathub) and ships a native GTK4 installer, Btrfs snapshot management, Desktop Resource Protection, zero built-in OS telemetry, and AMD64/ARM64 support. Independent project; not affiliated with or endorsed by Microsoft Corporation or Canonical Ltd.");
        sb.AppendLine();
        sb.AppendLine("## Current Releases");
        sb.AppendLine($"- **AnduinOS {lts.LatestPatch} LTS** ({lts.Codename}): Ubuntu {lts.UbuntuBase} base, Linux {lts.Kernel}, GNOME {lts.Gnome}, standard security support until {lts.SupportEndLabel}.");
        sb.AppendLine($"  - AMD64 ISO: {ltsArtifacts["amd64"].IsoUrl}");
        sb.AppendLine($"  - ARM64 ISO: {ltsArtifacts["arm64"].IsoUrl}");
        sb.AppendLine($"- **AnduinOS {latest.LatestPatch}** ({latest.Codename}): Ubuntu {latest.UbuntuBase} base, Linux {latest.Kernel}, GNOME {latest.Gnome}, standard security support until {latest.SupportEndLabel}.");
        if (preview.Enabled)
        {
            var endsText = preview.ParsedEndsOn.HasValue
                ? $" through {preview.ParsedEndsOn.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}"
                : string.Empty;
            sb.AppendLine($"- **AnduinOS 2 Pro Public Preview**: Open{endsText} ({preview.DurationDays}-day preview pass; code `{preview.ActivationCode}`; no account required; expired preview never locks encrypted disks or removes files).");
        }
        sb.AppendLine();
        sb.AppendLine("## Official Website");
        sb.AppendLine($"- [Home & Downloads]({baseUrl}/): Download AnduinOS {lts.LatestPatch} LTS and {latest.LatestPatch} ISOs (AMD64 & ARM64) with SHA-256 verification.");
        sb.AppendLine($"- [Under the Hood]({baseUrl}/under-the-hood): Engineering architecture, native GTK4 installer, Dracut boot stack, Btrfs snapshots, and first-party tools.");
        sb.AppendLine($"- [Security & Transparency]({baseUrl}/trust): Public GitHub repositories, package signing, zero-telemetry policy, and mirror architecture.");
        sb.AppendLine($"- [AnduinOS 2 Pro]({baseUrl}/pro): Optional one-time upgrade adding LUKS2 full-disk encryption with Secure Boot, independent LVGL Recovery Environment, signed Offline Updater, and Pro wallpapers.");
        sb.AppendLine($"- [Offline Update Packages]({baseUrl}/pro/offline-update-package): Signed `.atgz` update archives for air-gapped and low-connectivity Pro systems.");
        sb.AppendLine($"- [Historical Builds & Release Lifecycle]({baseUrl}/HistoryBuilds.html): Interactive support lifecycle timeline (2024–2031), Ubuntu base mappings, and archived builds.");
        sb.AppendLine($"- [Press & Media Kit]({baseUrl}/press): Verified fact sheet, ready-to-quote descriptions, vector/PNG logos, unwatermarked screenshots, and reviewer guide.");
        sb.AppendLine($"- [Compare Editions & Distributions]({baseUrl}/Compare.html): Feature comparison across AnduinOS and other desktop Linux options.");
        sb.AppendLine($"- [Verified Hardware]({baseUrl}/Hardware): Community and team-tested AMD64/ARM64 hardware compatibility catalog.");
        sb.AppendLine($"- [AnduinOS Container]({baseUrl}/Container.html): Official OCI container images.");
        sb.AppendLine($"- [Migrate from AnduinOS 1.x]({baseUrl}/MigrateFrom1x.html): Migration guidance from AnduinOS 1.x to AnduinOS 2.");
        sb.AppendLine();
        sb.AppendLine("## Technical Documentation (docs.anduinos.com)");
        sb.AppendLine("- [Documentation Home](https://docs.anduinos.com/index.html): Official installation, system administration, and troubleshooting manual.");
        sb.AppendLine("- [Differences from Ubuntu](https://docs.anduinos.com/Differences-From-Ubuntu.html): Technical matrix covering Snap removal (`anduinos-no-snapd`), Dracut, Btrfs subvolumes, Zram swap, kernel sysctl defaults, and telemetry removal.");
        sb.AppendLine("- [AnduinOS 2 Pro Reference](https://docs.anduinos.com/AnduinOS-Pro.html): Detailed behavior of LUKS2 encryption, `AOS_RECOVERY`, offline updates, and licensing.");
        sb.AppendLine("- [Dual-Boot with Windows](https://docs.anduinos.com/Install/Dual-Boot-With-Windows.html): BitLocker-friendly UEFI BootNext dual-boot workflow using unallocated space without touching Windows, with safety-gated guided NTFS shrink starting in AnduinOS 2.0.8 / 2.1.2.");
        sb.AppendLine("- [Secure Boot Signing Architecture](https://docs.anduinos.com/Install/Secure-Boot-Signing-Architecture.html): Unified local MOK signing, Ubuntu shim/kernel trust chain, and `anduinos-grub` verification.");
        sb.AppendLine("- [Btrfs Backup and Recovery](https://docs.anduinos.com/Skills/System-Management/Btrfs-Backup-and-Recovery.html): Pre-DPKG snapshots, `@root`/`@snapshots` subvolume design, and rollback procedures.");
        sb.AppendLine("- [Independent Recovery Environment](https://docs.anduinos.com/Skills/System-Management/Recovery-Environment.html): Dedicated `AOS_RECOVERY` partition with OpenPGP-verified kernel/initramfs and LVGL UI.");
        sb.AppendLine("- [Desktop Resource Protection](https://docs.anduinos.com/Skills/System-Management/Desktop-Resource-Protection.html): `uresourced` and scoped `systemd-oomd` configuration for responsive desktops under load.");
        sb.AppendLine("- [Swap Control Strategy](https://docs.anduinos.com/Skills/System-Management/Swap-Control-Strategy.html): Zram-first layered swap tuning and Virtual Memory Control.");
        sb.AppendLine("- [APKG Packaging System](https://docs.anduinos.com/Apkg/Introduction.html): Declarative `.aosproj` packaging toolchain used to build AnduinOS packages.");
        if (publishedHardware.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Verified Hardware Entries");
            foreach (var device in publishedHardware)
            {
                sb.AppendLine($"- [{device.Brand} {device.Model} ({device.Architecture})]({baseUrl}/hardware/{Uri.EscapeDataString(device.Slug)})");
            }
        }
        sb.AppendLine();
        sb.AppendLine("## Source Code, News & Contact");
        sb.AppendLine("- [ISO Build System (GitHub)](https://github.com/AiursoftWeb/AnduinOS-2): Declarative 2.x ISO builder (GPLv3).");
        sb.AppendLine("- [Native Packages (GitHub)](https://github.com/AiursoftWeb/AnduinOS-Packages): Installer, Control Panel, Snapshots Manager, Driver Center, Offline Updater, and system packages.");
        sb.AppendLine("- [Documentation Source (GitHub)](https://github.com/AiursoftWeb/AnduinOS-Docs): Source repository for docs.anduinos.com.");
        sb.AppendLine("- [Website Source (GitHub)](https://github.com/AiursoftWeb/AnduinOSHome): Source repository for www.anduinos.com.");
        sb.AppendLine("- [Official News & Release Notes](https://news.aiursoft.com): Release announcements and engineering updates.");
        sb.AppendLine("- [Community Discussions](https://github.com/Anduin2017/AnduinOS/discussions): Official user support and feedback forum.");
        sb.AppendLine("- Press & Media Inquiries: leadership@aiursoft.com");

        return Content(sb.ToString(), "text/plain", Encoding.UTF8);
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
