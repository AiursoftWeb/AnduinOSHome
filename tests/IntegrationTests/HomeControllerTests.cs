using Aiursoft.AnduinOSHome.Configuration;
using Aiursoft.AnduinOSHome.Models.HomeViewModels;
using Aiursoft.AnduinOSHome.Services;
using Aiursoft.AnduinOSHome.Views.Shared.Components.DistributionComparison;
using Aiursoft.WebTools.OfficialPlugins;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Aiursoft.AnduinOSHome.Tests.IntegrationTests;

[TestClass]
public class HomeControllerTests : TestBase
{
    private const string Amd64ChecksumUrl = "https://cf.anduinos.com/AnduinOS-2.0.7-amd64.sha256";
    private const string Arm64ChecksumUrl = "https://cf.anduinos.com/AnduinOS-2.0.7-arm64.sha256";
    private const string SocialPreviewImageUrl = "https://www.anduinos.com/images/og/og-home.png";
    private const string ProSocialPreviewImageUrl = "https://www.anduinos.com/images/og/og-pro.png";
    private const string SocialPreviewTitle = "Familiar &amp; Easy-to-Use Linux Desktop";
    private const string SocialPreviewDescription = "AnduinOS is a custom Ubuntu-based Linux distribution that offers a familiar and easy-to-use experience for anyone moving to Linux — open-source, clean, and ready out of the box.";
    private const string FriendlyInterfaceText = "The GNOME-based desktop environment has a beautiful interface and intuitive human-computer interactions that fit user habits, allowing you to quickly get started with AnduinOS without a steep learning curve.";
    private const string OldReadyToUseText = "The ISO is just 2.42 GB in size. Like Ubuntu, AnduinOS is simple to install and meets your daily needs without additional configuration or complicated operations.";
    private const string OldFriendlyInterfaceText = "The GNOME-based desktop environment have beautiful interfaces and human-computer interactions that fit user habits, allowing you to quickly get started with AnduinOS without too much learning cost.";

    [TestMethod]
    public async Task GetIndex()
    {
        var url = "/";
        var response = await Http.GetAsync(url);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        Assert.AreEqual(Amd64ChecksumUrl, GetAnchorHrefById(html, "download-modal-amd64-checksum-link"));
        Assert.AreEqual(Arm64ChecksumUrl, GetAnchorHrefById(html, "download-modal-arm64-checksum-link"));
        Assert.AreEqual("/Compare.html", GetAnchorHrefById(html, "compare-distributions-link"));
        Assert.DoesNotContain("class=\"text-center mt-5\" style=\"display: none;\"", html, StringComparison.Ordinal);
        Assert.Contains("Technical Specifications", html, StringComparison.Ordinal);
        Assert.Contains("System Requirements", html, StringComparison.Ordinal);
        Assert.Contains("Btrfs", html, StringComparison.Ordinal);
        var releaseArtifacts = GetService<IOptions<ReleaseArtifactsOptions>>().Value;
        var expectedIsoSize = releaseArtifacts.Versions[VersionData.Resolute.LatestPatch]["amd64"].IsoSize;
        var readyToUseText = $"The ISO is just {expectedIsoSize} in size. Like Ubuntu, AnduinOS is simple to install and meets your daily needs without additional configuration or complicated operations.";
        Assert.Contains(readyToUseText, html, StringComparison.Ordinal);
        Assert.Contains("v2.0.7", html, StringComparison.Ordinal);
        Assert.Contains("data-latest=\"2.0.7\"", html, StringComparison.Ordinal);
        Assert.Contains($"data-size=\"{expectedIsoSize}\"", html, StringComparison.Ordinal);
        Assert.Contains($"Write our compact {expectedIsoSize} ISO to a USB drive", html, StringComparison.Ordinal);
        Assert.DoesNotContain("2.42 GB", html, StringComparison.Ordinal);

        var localizerFactory = GetService<Microsoft.Extensions.Localization.IStringLocalizerFactory>();
        var assemblyName = typeof(Startup).Assembly.GetName().Name!;
        var indexLocalizer = localizerFactory.Create("Views.Home.Index", assemblyName);
        var originalUiCulture = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            const string readyKey = "The ISO is just {0} in size. Like Ubuntu, AnduinOS is simple to install and meets your daily needs without additional configuration or complicated operations.";
            const string toGoKey = "Write our compact {0} ISO to a USB drive and carry a complete, modern Linux workstation in your pocket. Boot straight into a live desktop with no installation required.";
            const string containerizedKey = "Graphical applications are installed via Flatpak, and keep themselves separate from the base system. They also allow for fine-grained control over their permissions.";
            foreach (var cultureName in LocalizationPlugin.SupportedCultures.Keys)
            {
                if (string.Equals(cultureName, "en-US", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo(cultureName);
                foreach (var key in new[] { readyKey, toGoKey })
                {
                    var localized = indexLocalizer[key, expectedIsoSize];
                    Assert.IsFalse(localized.ResourceNotFound, $"Missing Index resource '{key}' for {cultureName}.");
                    Assert.Contains(expectedIsoSize, localized.Value, StringComparison.Ordinal);
                    Assert.DoesNotContain("GBGB", localized.Value, StringComparison.Ordinal);
                    Assert.DoesNotContain("2.42", localized.Value, StringComparison.Ordinal);
                }

                var containerized = indexLocalizer[containerizedKey];
                Assert.IsFalse(containerized.ResourceNotFound, $"Missing Index resource '{containerizedKey}' for {cultureName}.");
                Assert.DoesNotContain("1.3", containerized.Value, StringComparison.Ordinal);
            }
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = originalUiCulture;
        }
        Assert.Contains(VersionData.Resolute.Released.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), html, StringComparison.Ordinal);
        Assert.DoesNotContain(">2026-11-18<", html, StringComparison.Ordinal);
        Assert.Contains($">{VersionData.Resolute.Kernel}<", html, StringComparison.Ordinal);
        Assert.Contains($">GNOME {VersionData.Resolute.Gnome}<", html, StringComparison.Ordinal);
        Assert.Contains("data-lucide=\"zap\"", html, StringComparison.Ordinal);
        Assert.Contains("data-lucide=\"monitor\"", html, StringComparison.Ordinal);
        Assert.Contains("data-lucide=\"shield-check\"", html, StringComparison.Ordinal);
        Assert.Contains("data-lucide=\"layout-grid\"", html, StringComparison.Ordinal);
        Assert.Contains("data-lucide=\"package\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-lucide=\"smartphone\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-lucide=\"mail\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-lucide=\"chrome\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("(Since 1.3)", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Balean Etcher", html, StringComparison.Ordinal);
        Assert.Contains("alt=\"BalenaEtcher\"", html, StringComparison.Ordinal);
        Assert.Contains(FriendlyInterfaceText, html, StringComparison.Ordinal);
        Assert.DoesNotContain(OldReadyToUseText, html, StringComparison.Ordinal);
        Assert.DoesNotContain(OldFriendlyInterfaceText, html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-comparison-root", html, StringComparison.Ordinal);
        Assert.DoesNotContain("css/compare.css", html, StringComparison.Ordinal);
        Assert.DoesNotContain("AnduinOS infrastructure is hosted on Vultr.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Get $300 in Vultr credits", html, StringComparison.Ordinal);
        Assert.DoesNotContain("vultr-referral-modal", html, StringComparison.Ordinal);
        Assert.DoesNotContain("vultr.com/?ref=", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Voxihost", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("voxihost.pl", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains($"<title>{SocialPreviewTitle} | AnduinOS</title>", html, StringComparison.Ordinal);
        Assert.Contains($"<meta property=\"og:title\" content=\"{SocialPreviewTitle}\">", html, StringComparison.Ordinal);
        Assert.Contains("<meta property=\"og:description\"", html, StringComparison.Ordinal);
        Assert.Contains($"content=\"{SocialPreviewDescription}\">", html, StringComparison.Ordinal);
        Assert.Contains($"<meta property=\"og:image\" content=\"{SocialPreviewImageUrl}\">", html, StringComparison.Ordinal);
        Assert.Contains("<meta property=\"og:image:type\" content=\"image/png\">", html, StringComparison.Ordinal);
        Assert.Contains("<meta property=\"og:image:width\" content=\"1200\">", html, StringComparison.Ordinal);
        Assert.Contains("<meta property=\"og:image:height\" content=\"630\">", html, StringComparison.Ordinal);
        Assert.Contains("<meta property=\"og:image:alt\" content=\"AnduinOS Main screenshot\">", html, StringComparison.Ordinal);
        Assert.Contains("<meta name=\"twitter:card\" content=\"summary_large_image\">", html, StringComparison.Ordinal);
        Assert.Contains($"<meta name=\"twitter:title\" content=\"{SocialPreviewTitle}\">", html, StringComparison.Ordinal);
        Assert.Contains($"<meta name=\"twitter:image\" content=\"{SocialPreviewImageUrl}\">", html, StringComparison.Ordinal);
        Assert.Contains("<meta name=\"twitter:image:alt\" content=\"AnduinOS Main screenshot\">", html, StringComparison.Ordinal);
        using var homeOgImg = await Http.GetAsync("/images/og/og-home.png");
        homeOgImg.EnsureSuccessStatusCode();
        Assert.AreEqual("image/png", homeOgImg.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<span class=\"badge bg-success\">Recommended</span>", html, StringComparison.Ordinal);
        Assert.Contains("Short-term preview with newer components.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-share-download-url", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Browsing on your phone?", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Verify checksums", html, StringComparison.Ordinal);
        Assert.Contains("href=\"https://x.com/anduin17\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"https://www.linkedin.com/company/aiursoft-limited/\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"https://reddit.com/r/AnduinOS/\"", html, StringComparison.Ordinal);
        Assert.Contains("Reddit (Community-run)", html, StringComparison.Ordinal);
        var navEnd = html.IndexOf("</nav>", StringComparison.Ordinal);
        Assert.IsTrue(navEnd > 0);
        Assert.DoesNotContain("href=\"/trust\"", html[..navEnd], StringComparison.Ordinal);
        Assert.DoesNotContain("href=\"/Compare.html\"", html[..navEnd], StringComparison.OrdinalIgnoreCase);
        Assert.Contains("href=\"/trust\"", html[navEnd..], StringComparison.Ordinal);
        Assert.Contains("Rich software ecosystem", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sec10-showcase\"", html, StringComparison.Ordinal);
        Assert.Contains("Manage your PC, <span class='sec10-ed-accent'>the visual way.</span>", html, StringComparison.Ordinal);
        Assert.Contains("data-sec10-select", html, StringComparison.Ordinal);
        Assert.Contains("/images/home-suite/virtual-memory.webp", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/under-the-hood\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("No commands required.", html, StringComparison.Ordinal);
        Assert.Contains("(Community-run)", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Ecological perfection", html, StringComparison.Ordinal);
        Assert.DoesNotContain("No MOK enrollment nightmares", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Any software that runs on Ubuntu that can run", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Please contact us at", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Please contact us with email at", html, StringComparison.Ordinal);
        Assert.DoesNotContain("(Running by community)", html, StringComparison.Ordinal);
        Assert.Contains("id=\"togo-laptop-stage\"", html, StringComparison.Ordinal);
        Assert.Contains("data-module-url=\"/js/togo-laptop-3d.bundle.js?v=", html, StringComparison.Ordinal);
        Assert.Contains("<link rel=\"modulepreload\" href=\"/js/togo-laptop-3d.bundle.js?v=", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"togo-replay-btn\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"togo-reset-btn\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("togo-3d-hint", html, StringComparison.Ordinal);
        Assert.Contains("data-togo-mode=\"rescuer\"", html, StringComparison.Ordinal);
        Assert.Contains("data-togo-mode=\"desktop\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("togo-cyber-animation", html, StringComparison.Ordinal);
        Assert.Contains("1920 × 1080", html, StringComparison.Ordinal);
        Assert.DoesNotContain("27 inch", html, StringComparison.Ordinal);
        Assert.DoesNotContain("wps-office-kingsoft.svg", html, StringComparison.Ordinal);
        Assert.DoesNotContain("whatsapp.svg", html, StringComparison.Ordinal);
        Assert.DoesNotContain("notion.svg", html, StringComparison.Ordinal);
        Assert.DoesNotContain("figma.svg", html, StringComparison.Ordinal);
        Assert.DoesNotContain("lastpass.svg", html, StringComparison.Ordinal);
        Assert.DoesNotContain("bauh.svg", html, StringComparison.Ordinal);
        Assert.DoesNotContain("qqmusic.svg", html, StringComparison.Ordinal);
        Assert.Contains("class=\"review-bento-grid\"", html, StringComparison.Ordinal);
        var reviewGridStart = html.IndexOf("class=\"review-bento-grid\"", StringComparison.Ordinal);
        var reviewGridEnd = html.IndexOf("id=\"sec10-showcase\"", reviewGridStart, StringComparison.Ordinal);
        Assert.IsTrue(reviewGridStart > 0 && reviewGridEnd > reviewGridStart);
        Assert.AreEqual(7, CountOccurrences(html[reviewGridStart..reviewGridEnd], "<blockquote class=\"review-card"));
        Assert.AreEqual(2, CountOccurrences(html[reviewGridStart..reviewGridEnd], "review-card--wide"));
        Assert.AreEqual(35, CountOccurrences(html[reviewGridStart..reviewGridEnd], "fa-star"));
    }

    [TestMethod]
    public async Task CompareRendersInteractiveDistributionComparisonContract()
    {
        var response = await Http.GetAsync("/Compare.html");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("data-comparison-root", html, StringComparison.Ordinal);
        var catalogStart = html.IndexOf("<template id=\"comparison-localization-catalog\">", StringComparison.Ordinal);
        var catalogEnd = html.IndexOf("</template>", catalogStart, StringComparison.Ordinal);
        Assert.IsTrue(catalogStart >= 0 && catalogEnd > catalogStart);
        var catalog = System.Net.WebUtility.HtmlDecode(html[catalogStart..catalogEnd]);
        var component = new DistributionComparison();
        var componentResult = (ViewViewComponentResult)component.Invoke();
        var comparisonItems = ((DistributionComparisonViewModel)componentResult.ViewData!.Model!).Items;
        foreach (var item in comparisonItems)
        {
            var keys = new[] { item.Title, item.Subtitle }
                .Concat(new[] { item.AnduinOs, item.Zorin, item.Mint, item.Ubuntu }
                    .SelectMany(cell => new[] { cell.Summary, cell.Detail }.Concat(cell.Sources.Select(source => source.Label))));
            foreach (var key in keys)
            {
                Assert.Contains($"data-key=\"{key}\"", catalog, StringComparison.Ordinal);
            }
        }
        Assert.AreEqual(26, CountOccurrences(html, "data-comparison-row=\""));
        Assert.AreEqual(17, CountOccurrences(html, "comparison-row--extra"));
        Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(html, @"<div\b[^>]*comparison-row--extra[^>]*data-comparison-row=""disk-encryption""[^>]*\bhidden\b"));
        Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(html, @"<div\b[^>]*comparison-row--extra[^>]*data-comparison-row=""uresourced""[^>]*\bhidden\b"));
        Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(html, @"<div\b[^>]*comparison-row--extra[^>]*data-comparison-row=""desktop-tuning""[^>]*\bhidden\b"));
        Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(html, @"<div\b[^>]*comparison-row--extra[^>]*data-comparison-row=""open-source""[^>]*\bhidden\b"));
        Assert.AreEqual(3, CountOccurrences(html, "data-comparison-select=\""));
        Assert.AreEqual(104, CountOccurrences(html, "data-comparison-detail=\""));
        Assert.AreEqual(104, CountOccurrences(html, "<template id=\"comparison-detail-"));
        Assert.Contains("data-comparison-row=\"pro-support\"", html, StringComparison.Ordinal);
        Assert.Contains("comparison-detail-pro-support-anduinos", html, StringComparison.Ordinal);
        Assert.Contains("$29 one-time (+ tax) · 7 PCs · 1 yr support", html, StringComparison.Ordinal);
        Assert.Contains("$48 one-time (+ tax) · install support", html, StringComparison.Ordinal);
        Assert.Contains("https://zorin.com/os/pro/", html, StringComparison.Ordinal);
        Assert.Contains("https://ubuntu.com/pro", html, StringComparison.Ordinal);
        Assert.Contains("id=\"compare-cta\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/#download-links\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/pro\"", html, StringComparison.Ordinal);
        Assert.Contains("data-comparison-row=\"desktop-tuning\"", html, StringComparison.Ordinal);
        Assert.Contains("comparison-detail-desktop-tuning-anduinos", html, StringComparison.Ordinal);
        Assert.Contains("Pre-tuned for smooth everyday use", html, StringComparison.Ordinal);
        Assert.DoesNotContain("currently in development", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("data-comparison-row=\"disk-encryption\"", html, StringComparison.Ordinal);
        Assert.Contains("comparison-detail-disk-encryption-anduinos", html, StringComparison.Ordinal);
        Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(html, @"<button\b[^>]*class=""comparison-status comparison-status--supported""[^>]*data-comparison-detail=""comparison-detail-disk-encryption-anduinos"""));
        Assert.Contains("AnduinOS 2 Pro feature", html, StringComparison.Ordinal);
        var diskEncDetailStart = html.IndexOf("<template id=\"comparison-detail-disk-encryption-anduinos\">", StringComparison.Ordinal);
        var diskEncDetailEnd = html.IndexOf("</template>", diskEncDetailStart, StringComparison.Ordinal);
        Assert.IsTrue(diskEncDetailStart >= 0 && diskEncDetailEnd > diskEncDetailStart);
        var diskEncDetail = System.Net.WebUtility.HtmlDecode(html[diskEncDetailStart..diskEncDetailEnd]);
        Assert.Contains("US$29 + applicable taxes one-time purchase)", diskEncDetail, StringComparison.Ordinal);
        Assert.Contains("encrypts system and personal files with LUKS2, and encrypts disk swap with a per-boot random key", diskEncDetail, StringComparison.Ordinal);
        Assert.DoesNotContain("30-day public preview", diskEncDetail, StringComparison.Ordinal);
        Assert.DoesNotContain("personal files and disk swap with LUKS2", diskEncDetail, StringComparison.Ordinal);
        Assert.Contains("https://www.anduinos.com/pro", html, StringComparison.Ordinal);
        Assert.Contains("Automatic Btrfs snapshots; optional Pro boot recovery", html, StringComparison.Ordinal);
        Assert.DoesNotContain("makes recovery available through the boot menu", html, StringComparison.Ordinal);
        Assert.Contains("data-comparison-row=\"uresourced\"", html, StringComparison.Ordinal);
        Assert.Contains("comparison-detail-uresourced-anduinos", html, StringComparison.Ordinal);
        Assert.Contains("Preconfigured uresourced with GUI controls", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/blob/master/anduinos-uresourced/ARCHITECTURE.md", html, StringComparison.Ordinal);
        Assert.Contains("data-comparison-row=\"open-source\"", html, StringComparison.Ordinal);
        Assert.Contains("comparison-detail-open-source-anduinos", html, StringComparison.Ordinal);
        Assert.Contains("Open-source OS, ISO builder and APKG toolchain", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/Apkg", html, StringComparison.Ordinal);
        Assert.Contains("Packages open-source; ISO builder not public", html, StringComparison.Ordinal);
        Assert.Contains("data-comparison-row=\"factory-reset\"", html, StringComparison.Ordinal);
        Assert.Contains("comparison-detail-factory-reset-mint", html, StringComparison.Ordinal);
        Assert.Contains("Built in with Btrfs snapshots", html, StringComparison.Ordinal);
        Assert.Contains("does not work on ext4", html, StringComparison.Ordinal);
        Assert.Contains("Personal files are kept by default", html, StringComparison.Ordinal);
        Assert.Contains("Restore a snapshot or reinstall", html, StringComparison.Ordinal);
        Assert.Contains("Ubuntu Core has a separate factory-reset feature", html, StringComparison.Ordinal);
        Assert.Contains("https://help.zorin.com/docs/getting-started/replace-your-zorin-os-installation/", html, StringComparison.Ordinal);
        Assert.Contains("https://linuxmint-installation-guide.readthedocs.io/en/latest/timeshift.html", html, StringComparison.Ordinal);
        Assert.Contains("https://ubuntu.com/desktop/docs/en/26.04/tutorial/install-ubuntu-desktop/", html, StringComparison.Ordinal);
        Assert.Contains("Information as of December 2026", html, StringComparison.Ordinal);
        Assert.DoesNotContain("20 September 2026", html, StringComparison.Ordinal);
        Assert.Contains("Btrfs by default; ext4 optional", html, StringComparison.Ordinal);
        Assert.Contains("data-comparison-expand", html, StringComparison.Ordinal);
        Assert.Contains("data-comparison-dialog", html, StringComparison.Ordinal);
        Assert.Contains("distribution comparison", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("css/compare.css", html, StringComparison.Ordinal);
        Assert.Contains("js/compare.js", html, StringComparison.Ordinal);
        Assert.Contains("comparison-status--first", html, StringComparison.Ordinal);
        Assert.Contains("comparison-status--provided", html, StringComparison.Ordinal);
        Assert.Contains("comparison-status--supported", html, StringComparison.Ordinal);
        Assert.Contains("comparison-status--undocumented", html, StringComparison.Ordinal);
        Assert.DoesNotContain("comparison-status--none", html, StringComparison.Ordinal);
        Assert.Contains("Free edition · Optional Pro", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Built in and ready to use", html, StringComparison.Ordinal);
        Assert.Contains("data-comparison-mobile-selected-label", html, StringComparison.Ordinal);
        Assert.Contains("Zorin OS 18.2", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Zorin OS 18.1", html, StringComparison.Ordinal);
        Assert.Contains("Linux Mint 27", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Linux Mint 22.3", html, StringComparison.Ordinal);
        Assert.Contains("Linux Mint 27 release notes", html, StringComparison.Ordinal);
        Assert.Contains("What's new in Linux Mint 27", html, StringComparison.Ordinal);
        Assert.Contains("Zorin OS 18.2 release notes", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Linux Mint installation guide", html, StringComparison.Ordinal);

        // Verify lowercase /compare permanently redirects to canonical /Compare.html.
        var redirectResponse = await Http.GetAsync("/compare");
        Assert.AreEqual(System.Net.HttpStatusCode.MovedPermanently, redirectResponse.StatusCode);
        Assert.AreEqual("/Compare.html", redirectResponse.Headers.Location?.ToString());

        // Verify all 28 localized cultures resolve the new Compare keys.
        var localizerFactory = GetService<Microsoft.Extensions.Localization.IStringLocalizerFactory>();
        var assemblyName = typeof(Startup).Assembly.GetName().Name!;
        var compareLocalizer = localizerFactory.Create("Views.Shared.Components.DistributionComparison.Default", assemblyName);
        var newKeys = new[]
        {
            "Optional Pro & official support",
            "$29 one-time (+ tax) · 7 PCs · 1 yr support",
            "Information as of December 2026",
            "Ready to try AnduinOS 2.0 LTS?",
            "Download AnduinOS 2.0 LTS",
            "Explore AnduinOS 2 Pro",
            "Ubuntu 24.04 · Linux 7.0",
            "X11 and full Wayland supported",
            "Mint Live Installer (replaces Ubiquity)",
            "Sleep Modes page for hibernation setup",
            "Zorin OS 18.2 release notes",
            "Linux Mint 27 release notes",
            "What's new in Linux Mint 27",
            "Free edition · Optional Pro",
            "Open-source automated tests",
            "Open-source QEMU test suite",
            "Internal release testing",
            "Built-in Backup Tool"
        };
        var originalUiCulture = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            foreach (var cultureName in LocalizationPlugin.SupportedCultures.Keys)
            {
                if (string.Equals(cultureName, "en-US", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo(cultureName);
                foreach (var key in newKeys)
                {
                    Assert.IsFalse(compareLocalizer[key].ResourceNotFound, $"Missing DistributionComparison resource '{key}' for {cultureName}.");
                }
            }
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = originalUiCulture;
        }
        Assert.Contains("Ubuntu 26.04 LTS · Linux 7.0", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Ubuntu 26.04 · Linux 7.0 HWE", html, StringComparison.Ordinal);
        Assert.Contains("Wayland desktop only", html, StringComparison.Ordinal);
        Assert.Contains("It does not include an Xorg desktop session", html, StringComparison.Ordinal);
        Assert.Contains("GTK4 across our graphical system tools", html, StringComparison.Ordinal);
        Assert.Contains("Built-in snapshot recovery not confirmed", html, StringComparison.Ordinal);
        Assert.Contains("Open-source automated tests", html, StringComparison.Ordinal);
        Assert.Contains("Open-source QEMU test suite", html, StringComparison.Ordinal);
        Assert.Contains("Internal release testing", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Published install, boot and desktop reports", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Similar public test reports not found", html, StringComparison.Ordinal);
        Assert.Contains("Built-in Backup Tool", html, StringComparison.Ordinal);
        Assert.Contains("data-comparison-methodology", html, StringComparison.Ordinal);
        Assert.Contains("We did not install each competing system for this comparison", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Deployment rollback not documented", html, StringComparison.Ordinal);
        Assert.DoesNotContain("No health dashboard documented", html, StringComparison.Ordinal);
        Assert.DoesNotContain("public suite not documented", html, StringComparison.OrdinalIgnoreCase);
    }

    [TestMethod]
    public async Task GetHistoryBuilds()
    {
        var url = "/HistoryBuilds.html";
        var response = await Http.GetAsync(url);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        Assert.IsTrue(html.Contains("Historical Builds"));
        Assert.IsTrue(html.Contains("historyAccordion"));
        Assert.IsTrue(html.Contains("history.js"));
        Assert.Contains("history-gantt.css", html, StringComparison.Ordinal);
        Assert.Contains("id=\"release-lifecycle-gantt\"", html, StringComparison.Ordinal);
        Assert.Contains("Support Lifecycle Timeline", html, StringComparison.Ordinal);
        Assert.Contains("data-gantt-bar", html, StringComparison.Ordinal);
        Assert.Contains("data-gantt-today-marker", html, StringComparison.Ordinal);
        Assert.Contains("id=\"version-card-2-0\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"history-loc-data\"", html, StringComparison.Ordinal);
        Assert.Contains("data-key=\"torrent\"", html, StringComparison.Ordinal);
        Assert.Contains("data-key=\"checksum\"", html, StringComparison.Ordinal);
        Assert.IsTrue(html.Contains("2.0"));
        Assert.IsTrue(html.Contains("Resolute Raccoon"));
        Assert.Contains("AnduinOS 2.0.7", html, StringComparison.Ordinal);
        Assert.Contains("AnduinOS 2.1.1", html, StringComparison.Ordinal);
        Assert.Contains("Stonking Stingray", html, StringComparison.Ordinal);
        Assert.Contains("2026-11-18", html, StringComparison.Ordinal);
        Assert.Contains("Jul 2027", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/#release-2-0\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/#release-2-1\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Back to latest version (2.0)", html, StringComparison.Ordinal);
        Assert.IsTrue(html.Contains("1.0"));
    }

    [TestMethod]
    public async Task GetPressKitRendersFactsAssetsAndContact()
    {
        var response = await Http.GetAsync("/press");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("AnduinOS Press Kit", html, StringComparison.Ordinal);
        Assert.Contains("press.css", html, StringComparison.Ordinal);
        Assert.Contains("press.js", html, StringComparison.Ordinal);
        Assert.Contains("<link rel=\"canonical\" href=\"https://www.anduinos.com/press\">", html, StringComparison.Ordinal);
        Assert.Contains("property=\"og:image\" content=\"https://www.anduinos.com/images/og/og-home.png\"", html, StringComparison.Ordinal);
        Assert.Contains("name=\"twitter:card\" content=\"summary_large_image\"", html, StringComparison.Ordinal);
        Assert.Contains("AnduinOS 2.0.7 LTS", html, StringComparison.Ordinal);
        Assert.Contains("AnduinOS 2.1.1", html, StringComparison.Ordinal);
        Assert.Contains("anduinos-logo-1024.png", html, StringComparison.Ordinal);
        Assert.Contains("installer-6grid.webp", html, StringComparison.Ordinal);
        Assert.Contains("control-panel.webp", html, StringComparison.Ordinal);
        Assert.Contains("Control Panel", html, StringComparison.Ordinal);
        Assert.Contains("driver-center.webp", html, StringComparison.Ordinal);
        Assert.Contains("appearance.webp", html, StringComparison.Ordinal);
        Assert.Contains("virtual-memory.webp", html, StringComparison.Ordinal);
        Assert.Contains("snapshots.webp", html, StringComparison.Ordinal);
        Assert.Contains("firewall.webp", html, StringComparison.Ordinal);
        Assert.Contains("yubikey.webp", html, StringComparison.Ordinal);
        Assert.Contains("torrent-client.webp", html, StringComparison.Ordinal);
        Assert.Contains("Torrent Client", html, StringComparison.Ordinal);
        Assert.Contains("pro-desktop-nz.webp", html, StringComparison.Ordinal);
        Assert.Contains("Pro · Desktop", html, StringComparison.Ordinal);
        Assert.Contains("support-portal-preview.webp", html, StringComparison.Ordinal);
        Assert.Contains("offline-updater-pro.png", html, StringComparison.Ordinal);
        Assert.Contains("Pro: US$29 + applicable taxes · one-time · up to 7 PCs", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Pro: $29 USD one-time", html, StringComparison.Ordinal);
        Assert.Contains("Hong Kong · BR 79541265 · Independent", html, StringComparison.Ordinal);
        Assert.Contains("id=\"press-coverage\"", html, StringComparison.Ordinal);
        Assert.Contains("https://distrowatch.com/dwres.php?resource=ratings&amp;distro=anduin", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<strong>9.0</strong>", html, StringComparison.Ordinal);
        Assert.Contains("Windows Central", html, StringComparison.Ordinal);
        Assert.Contains("ZDNet", html, StringComparison.Ordinal);
        Assert.Contains("Tom's Hardware", html, StringComparison.Ordinal);
        Assert.Contains("CHIP", html, StringComparison.Ordinal);
        Assert.Contains("BetaNews", html, StringComparison.Ordinal);
        Assert.Contains("Neowin", html, StringComparison.Ordinal);
        Assert.Contains("Clubic", html, StringComparison.Ordinal);
        Assert.Contains("Genbeta", html, StringComparison.Ordinal);
        Assert.Contains("href=\"https://docs.anduinos.com\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("https://docs.anduinos.com/index.html", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/pro\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/Hardware\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/Compare.html\"", html, StringComparison.Ordinal);
        Assert.Contains("/press/anduinos-press-kit.zip", html, StringComparison.Ordinal);
        Assert.Contains("id=\"brand-colors\"", html, StringComparison.Ordinal);
        Assert.Contains("#357CF4", html, StringComparison.Ordinal);
        Assert.Contains("id=\"press-lightbox\"", html, StringComparison.Ordinal);
        Assert.Contains("data-press-lightbox-src=", html, StringComparison.Ordinal);
        Assert.Contains("id=\"press-standard-bio\"", html, StringComparison.Ordinal);
        Assert.Contains("data-press-bio-tab=\"press-standard-bio\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"reviewer-guide\"", html, StringComparison.Ordinal);
        Assert.Contains("Clean Ubuntu LTS Foundation", html, StringComparison.Ordinal);
        Assert.Contains("Everyday Speed & System Tools", html, StringComparison.Ordinal);
        Assert.Contains("Rufus (dd mode)", html, StringComparison.Ordinal);
        Assert.Contains("leadership@aiursoft.com", html, StringComparison.Ordinal);

        // Verify the one-click Press Kit ZIP archive serves cleanly with README, 3 logos, and all 15 screenshots.
        var zipResponse = await Http.GetAsync("/press/anduinos-press-kit.zip");
        zipResponse.EnsureSuccessStatusCode();
        Assert.AreEqual("application/zip", zipResponse.Content.Headers.ContentType?.MediaType);
        var zipBytes = await zipResponse.Content.ReadAsByteArrayAsync();
        Assert.IsGreaterThan(500_000, zipBytes.Length, "Press Kit ZIP should include all logos and screenshots.");
        using (var ms = new MemoryStream(zipBytes))
        using (var archive = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Read))
        {
            var entryNames = archive.Entries.Select(e => e.FullName).ToHashSet(StringComparer.Ordinal);
            Assert.AreEqual(19, entryNames.Count, "Expected README.txt + 3 logos + 15 screenshots.");
            Assert.Contains("README.txt", entryNames);
            Assert.Contains("logos/anduinos-logo.svg", entryNames);
            Assert.Contains("logos/anduinos-logo-1024.png", entryNames);
            Assert.Contains("screenshots/03-anduinos-control-panel.webp", entryNames);
            Assert.Contains("screenshots/11-anduinos-pro-desktop.webp", entryNames);
            Assert.Contains("screenshots/13-anduinos-pro-encryption.png", entryNames);
            foreach (var entry in archive.Entries)
            {
                Assert.IsGreaterThan(0, entry.Length, $"ZIP entry {entry.FullName} must not be empty.");
            }
        }

        var sitemap = await Http.GetStringAsync("/sitemap.xml");
        Assert.Contains("/press</loc>", sitemap, StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow("amd64", "https://cf.anduinos.com/AnduinOS-2.0.7-amd64.iso", Amd64ChecksumUrl,
        "AnduinOS-2.0.7-amd64.iso", false)]
    [DataRow("amd64-torrent", "https://cf.anduinos.com/AnduinOS-2.0.7-amd64.torrent", Amd64ChecksumUrl,
        "AnduinOS-2.0.7-amd64.iso", true)]
    [DataRow("arm64", "https://cf.anduinos.com/AnduinOS-2.0.7-arm64.iso", Arm64ChecksumUrl,
        "AnduinOS-2.0.7-arm64.iso", false)]
    [DataRow("arm64-torrent", "https://cf.anduinos.com/AnduinOS-2.0.7-arm64.torrent", Arm64ChecksumUrl,
        "AnduinOS-2.0.7-arm64.iso", true)]
    [DataRow("amd64&channel=fast-track", "https://cf.anduinos.com/AnduinOS-2.1.1-amd64.iso",
        "https://cf.anduinos.com/AnduinOS-2.1.1-amd64.sha256", "AnduinOS-2.1.1-amd64.iso", false)]
    [DataRow("amd64-torrent&channel=fast-track", "https://cf.anduinos.com/AnduinOS-2.1.1-amd64.torrent",
        "https://cf.anduinos.com/AnduinOS-2.1.1-amd64.sha256", "AnduinOS-2.1.1-amd64.iso", true)]
    [DataRow("arm64&channel=fast-track", "https://cf.anduinos.com/AnduinOS-2.1.1-arm64.iso",
        "https://cf.anduinos.com/AnduinOS-2.1.1-arm64.sha256", "AnduinOS-2.1.1-arm64.iso", false)]
    [DataRow("arm64-torrent&channel=fast-track", "https://cf.anduinos.com/AnduinOS-2.1.1-arm64.torrent",
        "https://cf.anduinos.com/AnduinOS-2.1.1-arm64.sha256", "AnduinOS-2.1.1-arm64.iso", true)]
    [DataRow("amd64&version=2.0.5", "https://cf.anduinos.com/AnduinOS-2.0.5-amd64.iso",
        "https://cf.anduinos.com/AnduinOS-2.0.5-amd64.sha256", "AnduinOS-2.0.5-amd64.iso", false)]
    [DataRow("arm64-torrent&version=2.0.5", "https://cf.anduinos.com/AnduinOS-2.0.5-arm64.torrent",
        "https://cf.anduinos.com/AnduinOS-2.0.5-arm64.sha256", "AnduinOS-2.0.5-arm64.iso", true)]
    [DataRow("amd64&version=2.0.6", "https://cf.anduinos.com/AnduinOS-2.0.6-amd64.iso",
        "https://cf.anduinos.com/AnduinOS-2.0.6-amd64.sha256", "AnduinOS-2.0.6-amd64.iso", false)]
    [DataRow("arm64-torrent&version=2.0.6", "https://cf.anduinos.com/AnduinOS-2.0.6-arm64.torrent",
        "https://cf.anduinos.com/AnduinOS-2.0.6-arm64.sha256", "AnduinOS-2.0.6-arm64.iso", true)]
    [DataRow("amd64&version=2.1.0", "https://cf.anduinos.com/AnduinOS-2.1.0-amd64.iso",
        "https://cf.anduinos.com/AnduinOS-2.1.0-amd64.sha256", "AnduinOS-2.1.0-amd64.iso", false)]
    [DataRow("arm64-torrent&version=2.1.0", "https://cf.anduinos.com/AnduinOS-2.1.0-arm64.torrent",
        "https://cf.anduinos.com/AnduinOS-2.1.0-arm64.sha256", "AnduinOS-2.1.0-arm64.iso", true)]
    public async Task GetThankYouWithDownloadParam(
        string download,
        string expectedDownloadUrl,
        string expectedChecksumUrl,
        string expectedIsoFileName,
        bool expectedTorrentGuide)
    {
        var response = await Http.GetAsync($"/thankyou.html?download={download}");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();

        Assert.IsTrue(html.Contains(expectedDownloadUrl, StringComparison.Ordinal));
        Assert.AreEqual(expectedChecksumUrl, GetAnchorHrefById(html, "official-checksum-link"));
        Assert.IsTrue(html.Contains($"sha256sum ./{expectedIsoFileName}", StringComparison.Ordinal));
        Assert.IsTrue(html.Contains($"Get-FileHash .\\{expectedIsoFileName} -Algorithm SHA256", StringComparison.Ordinal));
        Assert.IsFalse(html.Contains("https://cf.anduinos.com/\"", StringComparison.Ordinal));

        var usbCardPos = html.IndexOf("id=\"usb-flasher-card\"", StringComparison.Ordinal);
        var otherToolsPos = html.IndexOf("<details id=\"other-usb-tools\"", StringComparison.Ordinal);
        var checksumDisclosurePos = html.IndexOf("<details id=\"optional-checksum-verification\"", StringComparison.Ordinal);
        var bootFromUsbPos = html.IndexOf("<h4 class=\"fw-bold mb-2\">Boot from USB</h4>", StringComparison.Ordinal);
        var preinstallDisclosurePos = html.IndexOf("<details id=\"optional-preinstall-steps\"", StringComparison.Ordinal);
        var lbaLinkPos = html.IndexOf("Change-NVME-LBA-Size.html", StringComparison.Ordinal);
        Assert.IsTrue(usbCardPos > 0);
        Assert.IsTrue(otherToolsPos > usbCardPos);
        Assert.IsTrue(checksumDisclosurePos > otherToolsPos);
        Assert.IsTrue(bootFromUsbPos > checksumDisclosurePos);
        Assert.IsTrue(preinstallDisclosurePos > bootFromUsbPos);
        Assert.IsTrue(lbaLinkPos > preinstallDisclosurePos);
        Assert.Contains("id=\"detected-platform-badge\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"collapse show platform-panel\" id=\"panel-windows\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"collapse platform-panel\" id=\"panel-linux\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"collapse platform-panel\" id=\"panel-macos\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"collapse platform-panel\" id=\"panel-ventoy\"", html, StringComparison.Ordinal);
        Assert.AreEqual(expectedTorrentGuide, html.Contains("id=\"torrent-guide\"", StringComparison.Ordinal));
        Assert.AreEqual(expectedTorrentGuide, html.Contains("id=\"direct-iso-download-link\"", StringComparison.Ordinal));
        if (expectedTorrentGuide)
        {
            Assert.AreEqual(new Uri(new Uri(expectedDownloadUrl), expectedIsoFileName).AbsoluteUri,
                GetAnchorHrefById(html, "direct-iso-download-link"));
        }
        Assert.AreEqual(expectedTorrentGuide, html.Contains("id=\"torrent-platform-tabs\"", StringComparison.Ordinal));
        Assert.AreEqual(expectedTorrentGuide, html.Contains("/images/torrent/open-torrent.png", StringComparison.Ordinal));
        Assert.AreEqual(expectedTorrentGuide, html.Contains("/images/torrent/download-iso.png", StringComparison.Ordinal));
        Assert.AreEqual(expectedTorrentGuide, html.Contains("/images/torrent/verify-iso.png", StringComparison.Ordinal));
        Assert.AreEqual(expectedTorrentGuide, html.Contains("id=\"torrent-screenshot-modal\"", StringComparison.Ordinal));
        Assert.AreEqual(expectedTorrentGuide, html.Contains("data-bs-target=\"#torrent-screenshot-modal\"", StringComparison.Ordinal));
        Assert.AreEqual(expectedTorrentGuide, html.Contains("https://www.qbittorrent.org/download", StringComparison.Ordinal));
        Assert.AreEqual(expectedTorrentGuide, html.Contains("https://transmissionbt.com/download", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task GetThankYouWithoutParamsRendersGuideWithoutAutoDownload()
    {
        var response = await Http.GetAsync("/thankyou.html");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();

        Assert.AreEqual(Amd64ChecksumUrl, GetAnchorHrefById(html, "official-checksum-link"));
        Assert.AreEqual("/#download-links", GetAnchorHrefById(html, "thankyou-download-cta"));
        Assert.Contains("sha256sum ./AnduinOS-2.0.7-amd64.iso", html, StringComparison.Ordinal);
        Assert.Contains("Installation Guide", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"thankyou-download-data\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"torrent-guide\"", html, StringComparison.Ordinal);
        Assert.AreEqual("https://docs.anduinos.com/Differences-From-Ubuntu.html", GetAnchorHrefById(html, "thankyou-ubuntu-diff-link"));
        Assert.AreEqual("https://discord.gg/YGBzvmyBrR", GetAnchorHrefById(html, "thankyou-discord-link"));
        Assert.AreEqual("https://reddit.com/r/AnduinOS/", GetAnchorHrefById(html, "thankyou-reddit-link"));
        Assert.AreEqual("https://github.com/Anduin2017/AnduinOS/discussions", GetAnchorHrefById(html, "thankyou-github-discussions-link"));
        Assert.AreEqual("https://docs.anduinos.com/", GetAnchorHrefById(html, "thankyou-docs-link"));
        Assert.AreEqual("https://x.com/anduin17", GetAnchorHrefById(html, "thankyou-x-link"));
        Assert.AreEqual("https://www.linkedin.com/company/aiursoft-limited/", GetAnchorHrefById(html, "thankyou-linkedin-link"));
        Assert.AreEqual("https://news.aiursoft.com/", GetAnchorHrefById(html, "thankyou-news-link"));
    }

    [TestMethod]
    [DataRow("/thankyou.html?download=unknown")]
    [DataRow("/thankyou.html?download=amd64&channel=unknown")]
    [DataRow("/thankyou.html?download=amd64&version=2.0.2")]
    [DataRow("/thankyou.html?version=2.0.6")]
    public async Task GetThankYouWithInvalidOrStaleParamsRedirectsToCleanGuide(string url)
    {
        var response = await Http.GetAsync(url);
        Assert.AreEqual(System.Net.HttpStatusCode.Redirect, response.StatusCode);
        Assert.AreEqual("/thankyou.html", response.Headers.Location?.OriginalString);
    }

    [TestMethod]
    public async Task ExtensionlessThankYouRoutePermanentlyRedirectsToHtml()
    {
        var response = await Http.GetAsync("/thankyou");
        Assert.AreEqual(System.Net.HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.AreEqual("/thankyou.html", response.Headers.Location?.OriginalString);
    }

    [TestMethod]
    [DataRow("/privacy", "/privacy.html")]
    [DataRow("/terms", "/terms.html")]
    [DataRow("/refund", "/refund.html")]
    public async Task ExtensionlessLegalRoutesPermanentlyRedirectToHtml(string legacyPath, string expectedLocation)
    {
        var response = await Http.GetAsync(legacyPath);
        Assert.AreEqual(System.Net.HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.AreEqual(expectedLocation, response.Headers.Location?.OriginalString);
    }

    [TestMethod]
    [DataRow("/download")]
    [DataRow("/Download")]
    [DataRow("/download/")]
    public async Task BareDownloadRouteRedirectsToHomepageDownloadSection(string path)
    {
        var response = await Http.GetAsync(path);
        Assert.AreEqual(System.Net.HttpStatusCode.Redirect, response.StatusCode);
        Assert.AreEqual("/#download-links", response.Headers.Location?.OriginalString);

        var fileResponse = await Http.GetAsync("/download/non-existing.txt");
        Assert.AreEqual(System.Net.HttpStatusCode.NotFound, fileResponse.StatusCode);
    }

    [TestMethod]
    public async Task GetRefundPolicyAndSiteFooterLink()
    {
        var indexHtml = await (await Http.GetAsync("/")).Content.ReadAsStringAsync();
        Assert.Contains("href=\"/refund.html\"", indexHtml, StringComparison.Ordinal);
        Assert.Contains("Refund Policy", indexHtml, StringComparison.Ordinal);
        Assert.Contains("Use of our website and download services is governed by our", indexHtml, StringComparison.Ordinal);
        Assert.Contains("the AnduinOS software itself is governed by its applicable open-source licenses.", indexHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("By downloading, you agree to our", indexHtml, StringComparison.Ordinal);

        var response = await Http.GetAsync("/refund.html");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        var decoded = System.Net.WebUtility.HtmlDecode(html);
        Assert.Contains("Refund Policy", html, StringComparison.Ordinal);
        Assert.Contains("Last updated: December 4, 2026", html, StringComparison.Ordinal);
        Assert.Contains("AnduinOS 2 Pro", html, StringComparison.Ordinal);
        Assert.Contains("https://www.paddle.com/legal/refund-policy", html, StringComparison.Ordinal);
        Assert.Contains("https://www.paddle.com/legal/buyer-terms", html, StringComparison.Ordinal);
        Assert.Contains("https://paddle.net/", html, StringComparison.Ordinal);
        Assert.Contains("14-day withdrawal right for eligible EU, EEA, and UK consumers", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Switzerland, and UK consumers", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("access to future official offline update package downloads for that code", decoded, StringComparison.Ordinal);
        Assert.Contains("7-day unconditional right of withdrawal", decoded, StringComparison.Ordinal);
        Assert.Contains("online withdrawal button for eligible EU consumer transactions", decoded, StringComparison.Ordinal);
        Assert.Contains("AIURSOFT LIMITED", html, StringComparison.Ordinal);
        Assert.Contains("79541265", html, StringComparison.Ordinal);
        Assert.Contains("Unit 2A, 17/F, Glenealy Tower, No. 1 Glenealy, Central, Hong Kong SAR", html, StringComparison.Ordinal);
        Assert.Contains("never lock you out of your locally encrypted files", html, StringComparison.Ordinal);
        Assert.Contains("GPLv3", html, StringComparison.Ordinal);
        Assert.Contains("<!--email_off--><a href=\"mailto:support@aiursoft.com\">support@aiursoft.com</a><!--/email_off-->", html, StringComparison.Ordinal);
        Assert.Contains("the English version prevails", decoded, StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task GetTermsIncludesAnduinOSProSection()
    {
        var response = await Http.GetAsync("/terms.html");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        var decoded = System.Net.WebUtility.HtmlDecode(html);
        Assert.Contains("Last updated: December 7, 2026", html, StringComparison.Ordinal);
        Assert.Contains("licenses.anduinos.com/Buy", decoded, StringComparison.Ordinal);
        Assert.Contains("Billing & Account tickets (free for all signed-in users):", decoded, StringComparison.Ordinal);
        Assert.Contains("guest checkout", decoded, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("paid add-ons, licensing services at licenses.anduinos.com, customer support, and community discussions", html, StringComparison.Ordinal);
        Assert.Contains("Section 11 applies only if you purchase, redeem, activate, or use AnduinOS Pro or official customer support; it does not apply to free AnduinOS users.", decoded, StringComparison.Ordinal);
        Assert.Contains("79541265", html, StringComparison.Ordinal);
        Assert.Contains("Unit 2A, 17/F, Glenealy Tower, No. 1 Glenealy, Central, Hong Kong SAR", html, StringComparison.Ordinal);
        Assert.Contains("photographs, wallpapers, artwork", decoded, StringComparison.Ordinal);
        Assert.Contains("total aggregate liability for direct damages", decoded, StringComparison.Ordinal);
        Assert.Contains("amount you actually paid", decoded, StringComparison.Ordinal);
        Assert.Contains("never revokes any rights granted under GPLv3", decoded, StringComparison.Ordinal);
        Assert.Contains("mandatory consumer protection provisions of the law of your country of habitual residence", decoded, StringComparison.Ordinal);
        Assert.Contains("European Union, United Kingdom, and Brazilian consumer protection laws", decoded, StringComparison.Ordinal);
        Assert.Contains("competent courts of your country of residence", decoded, StringComparison.Ordinal);
        Assert.Contains("id=\"11-anduinos-pro-purchases-and-official-support\"", html, StringComparison.Ordinal);
        Assert.Contains("AnduinOS 2.x major release series", html, StringComparison.Ordinal);
        Assert.Contains("official offline update packages for the AnduinOS 2.x series throughout the official support lifecycle of the corresponding AnduinOS 2.x LTS release", decoded, StringComparison.Ordinal);
        Assert.Contains("AnduinOS 3 Pro", html, StringComparison.Ordinal);
        Assert.DoesNotContain("AnduinOS 2.1 Pro", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Community Edition", html, StringComparison.Ordinal);
        Assert.DoesNotContain("AnduinOS Community", html, StringComparison.Ordinal);
        Assert.Contains("US$29 as a one-time payment, excluding applicable taxes", html, StringComparison.Ordinal);
        Assert.Contains("https://www.paddle.com/legal/buyer-terms", html, StringComparison.Ordinal);
        Assert.Contains("no background activation daemon", html, StringComparison.Ordinal);
        Assert.Contains("no desktop watermark", html, StringComparison.Ordinal);
        Assert.DoesNotContain("8-day grace period", html, StringComparison.Ordinal);
        Assert.DoesNotContain("30 distinct hardware registrations", html, StringComparison.Ordinal);
        Assert.Contains("Sections 6–8", html, StringComparison.Ordinal);
        Assert.Contains("one individual user on up to seven (7) active devices", html, StringComparison.Ordinal);
        Assert.Contains("Reinstalling on the same hardware does not use an additional device slot.", html, StringComparison.Ordinal);
        Assert.Contains("Automated anti-abuse limits apply to unusually high hardware turnover", html, StringComparison.Ordinal);
        Assert.DoesNotContain("45 distinct devices", html, StringComparison.Ordinal);
        Assert.Contains("at no extra cost", html, StringComparison.Ordinal);
        Assert.Contains("including commercial use", html, StringComparison.Ordinal);
        Assert.DoesNotContain("non-commercial", html, StringComparison.Ordinal);
        Assert.DoesNotContain("cumulative distinct hardware registrations", html, StringComparison.Ordinal);
        Assert.DoesNotContain("aosver", html, StringComparison.Ordinal);
        Assert.Contains("https://licenses.anduinos.com/MyLicenses", html, StringComparison.Ordinal);
        Assert.Contains("seven (7) eligible devices", html, StringComparison.Ordinal);
        Assert.Contains("one (1) additional year (12 months)", html, StringComparison.Ordinal);
        Assert.Contains("4 Urgent tickets and 25 Standard tickets", html, StringComparison.Ordinal);
        Assert.Contains("25 minutes", html, StringComparison.Ordinal);
        Assert.Contains("24 hours", html, StringComparison.Ordinal);
        Assert.Contains("our official support portal (licenses.anduinos.com)", decoded, StringComparison.Ordinal);
        Assert.Contains("We may use AI-assisted tools alongside human engineering review", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("without sending ticket content to third-party AI API providers", decoded, StringComparison.Ordinal);
        Assert.Contains("Right to close out-of-scope tickets:", html, StringComparison.Ordinal);
        Assert.Contains("No third-party software or third-party security guarantees:", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/refund.html\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"12-contact-information\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"11-contact-information\"", html, StringComparison.Ordinal);
        Assert.Contains("the English version prevails", decoded, StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task GetPrivacyIncludesAnduinOSProDisclosures()
    {
        var response = await Http.GetAsync("/privacy.html");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        var decoded = System.Net.WebUtility.HtmlDecode(html);
        Assert.Contains("Last updated: December 29, 2026", html, StringComparison.Ordinal);
        Assert.Contains("licenses.anduinos.com/Buy", decoded, StringComparison.Ordinal);
        Assert.Contains("cdn.paddle.com", decoded, StringComparison.Ordinal);
        Assert.Contains("claim_token", decoded, StringComparison.Ordinal);
        Assert.Contains("guest checkout", decoded, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("79541265", html, StringComparison.Ordinal);
        Assert.Contains("Unit 2A, 17/F, Glenealy Tower, No. 1 Glenealy, Central, Hong Kong SAR", html, StringComparison.Ordinal);
        Assert.Contains("<code>licenses.anduinos.com</code>", html, StringComparison.Ordinal);
        Assert.Contains("AnduinOS 2 Pro Online Activation and Device Management", html, StringComparison.Ordinal);
        Assert.Contains("Using AnduinOS without Pro does not require online activation and does not collect or transmit any activation or hardware data to us.", decoded, StringComparison.Ordinal);
        Assert.Contains("Temporary public preview activation uses the same online activation mechanism and processes the same fields, without requiring an account.", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Community Edition", html, StringComparison.Ordinal);
        Assert.DoesNotContain("AnduinOS Community", html, StringComparison.Ordinal);
        Assert.Contains("Your motherboard model name", html, StringComparison.Ordinal);
        Assert.Contains("hostname", html, StringComparison.Ordinal);
        Assert.Contains("hw_fingerprint_hash", html, StringComparison.Ordinal);
        Assert.Contains("board_model_hash", html, StringComparison.Ordinal);
        Assert.Contains("one-way cryptographic hash", html, StringComparison.Ordinal);
        Assert.Contains("Raw motherboard serial numbers and firmware UUIDs are never transmitted to our servers in plaintext.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("one-way salted", html, StringComparison.Ordinal);
        Assert.DoesNotContain("aosver", html, StringComparison.Ordinal);
        Assert.Contains("licenses.anduinos.com/MyLicenses", html, StringComparison.Ordinal);
        Assert.Contains("Purchases and Payment Processing (Paddle)", html, StringComparison.Ordinal);
        Assert.Contains("https://www.paddle.com/legal/privacy", html, StringComparison.Ordinal);
        Assert.Contains("Official Support Tickets", html, StringComparison.Ordinal);
        Assert.Contains("Optional Website AI Assistants", html, StringComparison.Ordinal);
        Assert.Contains("Optional Welcome Center Rating", html, StringComparison.Ordinal);
        Assert.Contains("www.anduinos.com/api/rating", decoded, StringComparison.Ordinal);
        Assert.Contains("Optional Welcome Center ratings", decoded, StringComparison.Ordinal);
        Assert.Contains("automated AI system", decoded, StringComparison.Ordinal);
        Assert.Contains("self-hosted AI gateway", decoded, StringComparison.Ordinal);
        Assert.Contains("our official support portal (licenses.anduinos.com)", decoded, StringComparison.Ordinal);
        Assert.Contains("primarily self-hosted models operated by AIURSOFT LIMITED", decoded, StringComparison.Ordinal);
        Assert.Contains("confidentiality and non-training commitments", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Support ticket content is not sent to third-party AI API providers", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("no third-party AI APIs", decoded, StringComparison.Ordinal);
        Assert.Contains("solely automated decisions", decoded, StringComparison.Ordinal);
        Assert.Contains("governed by Discord's own privacy policy", decoded, StringComparison.Ordinal);
        Assert.Contains("Summary of Data Processing and Retention", html, StringComparison.Ordinal);
        Assert.Contains("Pro activation only — never collected for free AnduinOS", decoded, StringComparison.Ordinal);
        Assert.Contains("typically reviewed for deletion or anonymization within 24 months after ticket closure", decoded, StringComparison.Ordinal);
        Assert.Contains("Additional Retention and Legal Basis for Pro Purchases, Activation, and Support", html, StringComparison.Ordinal);
        Assert.Contains("Contract performance (Article 6(1)(b)):", html, StringComparison.Ordinal);
        Assert.Contains("provide the online services and user account you request, under Article 6(1)(b)", decoded, StringComparison.Ordinal);
        Assert.Contains("EU/UK GDPR Article 27(2)(a)", decoded, StringComparison.Ordinal);
        Assert.Contains("LGPD Article 41", decoded, StringComparison.Ordinal);
        Assert.Contains("Brazil's LGPD, Law No. 13.709/2018", decoded, StringComparison.Ordinal);
        Assert.Contains("Article 7(V)", decoded, StringComparison.Ordinal);
        Assert.Contains("Autoridade Nacional de Proteção de Dados (ANPD)", decoded, StringComparison.Ordinal);
        Assert.Contains("at least 7 years", html, StringComparison.Ordinal);
        Assert.Contains("the English version prevails", decoded, StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task GetProIncludesApprovedPricingSupportAndLegalLinks()
    {
        var response = await Http.GetAsync("/pro");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        var decoded = System.Net.WebUtility.HtmlDecode(html);
        Assert.Contains("<title>AnduinOS 2 Pro", html, StringComparison.Ordinal);
        Assert.Contains("AnduinOS 2 <span class=\"pro-wordmark\">Pro</span>", html, StringComparison.Ordinal);
        Assert.Contains("<span class=\"pro-edition\">AnduinOS 2</span>", html, StringComparison.Ordinal);
        Assert.Contains("AnduinOS 2 and AnduinOS 2 Pro", decoded, StringComparison.Ordinal);
        Assert.Contains("AnduinOS 2 Pro", html, StringComparison.Ordinal);
        Assert.Contains("2.x release series", html, StringComparison.Ordinal);
        Assert.Contains("official offline update packages throughout the official support lifecycle of the corresponding AnduinOS 2.x LTS release", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("AnduinOS 2.0 Pro", html, StringComparison.Ordinal);
        Assert.DoesNotContain("AnduinOS Community", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Community Edition", html, StringComparison.Ordinal);
        Assert.DoesNotContain("free community edition", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("USD + applicable taxes", html, StringComparison.Ordinal);
        Assert.Contains("One-time purchase", html, StringComparison.Ordinal);
        Assert.Contains("Buy AnduinOS 2 Pro", html, StringComparison.Ordinal);
        Assert.Contains("href=\"https://licenses.anduinos.com/Buy\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("In development", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("id=\"pro-buy-modal\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-pro-buy-trigger", html, StringComparison.Ordinal);
        Assert.Contains("one individual user on up to seven", html, StringComparison.Ordinal);
        Assert.DoesNotContain("non-commercial", html, StringComparison.Ordinal);
        Assert.Contains("licenses.anduinos.com/MyLicenses", html, StringComparison.Ordinal);
        Assert.Contains("4 Urgent tickets", html, StringComparison.Ordinal);
        Assert.Contains("25 Standard tickets", html, StringComparison.Ordinal);
        Assert.Contains("25-minute initial response target", html, StringComparison.Ordinal);
        Assert.Contains("24-hour initial response target", html, StringComparison.Ordinal);
        Assert.Contains("data-pro-support-toggle", html, StringComparison.Ordinal);
        Assert.Contains("id=\"pro-support-details\"", html, StringComparison.Ordinal);
        Assert.Contains("About support", decoded, StringComparison.Ordinal);
        Assert.Contains("/images/pro/support-portal-preview.webp", html, StringComparison.Ordinal);
        Assert.Contains($"<meta property=\"og:image\" content=\"{ProSocialPreviewImageUrl}\">", html, StringComparison.Ordinal);
        Assert.Contains("<meta property=\"og:image:type\" content=\"image/png\">", html, StringComparison.Ordinal);
        Assert.Contains("<meta property=\"og:image:width\" content=\"1200\">", html, StringComparison.Ordinal);
        Assert.Contains("<meta property=\"og:image:height\" content=\"630\">", html, StringComparison.Ordinal);
        Assert.Contains($"<meta name=\"twitter:image\" content=\"{ProSocialPreviewImageUrl}\">", html, StringComparison.Ordinal);
        Assert.Contains("href=\"https://licenses.anduinos.com/MySupport\"", html, StringComparison.Ordinal);
        using var proOgImg = await Http.GetAsync("/images/og/og-pro.png");
        proOgImg.EnsureSuccessStatusCode();
        Assert.AreEqual("image/png", proOgImg.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Open support portal", decoded, StringComparison.Ordinal);
        Assert.Contains("25 min", decoded, StringComparison.Ordinal);
        Assert.Contains("24 hr", decoded, StringComparison.Ordinal);
        Assert.Contains("our official support portal at licenses.anduinos.com", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Tickets are submitted via www.anduinos.com", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("self-hosted AI-assisted triage", decoded, StringComparison.Ordinal);
        Assert.Contains("href=\"/refund.html\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/terms.html#11-anduinos-pro-purchases-and-official-support\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Support hours, response targets and detailed terms will be published before sales open.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Planned one-time price", html, StringComparison.Ordinal);
        Assert.Contains("Built-in apps and standard updates work without Pro activation.", decoded, StringComparison.Ordinal);
        Assert.Contains("much like BitLocker is a Windows Pro feature rather than part of Windows Home.", decoded, StringComparison.Ordinal);
        Assert.Contains("not a requirement for day-to-day safety", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Firefox and ordinary updates work without Pro activation.", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"pro-preview\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("11111-11111-11111-11111", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Explore the preview", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("30-day public preview", decoded, StringComparison.OrdinalIgnoreCase);
        var getIdx = html.IndexOf("id=\"pro-get\"", StringComparison.Ordinal);
        var ledgerIdx = html.IndexOf("id=\"pro-recovery-details\"", StringComparison.Ordinal);
        var notesIdx = html.IndexOf("id=\"pro-notes-heading\"", StringComparison.Ordinal);
        Assert.IsTrue(getIdx > 0 && ledgerIdx > getIdx && notesIdx > ledgerIdx,
            $"Expected #pro-recovery-details ({ledgerIdx}) between #pro-get ({getIdx}) and #pro-notes-heading ({notesIdx}).");
    }

    [TestMethod]
    public async Task GetPublicGuidePagesUseAccurateVersionAndSafetyCopy()
    {
        var migrateResponse = await Http.GetAsync("/MigrateFrom1x.html");
        migrateResponse.EnsureSuccessStatusCode();
        var migrateHtml = System.Net.WebUtility.HtmlDecode(await migrateResponse.Content.ReadAsStringAsync());
        Assert.Contains("Ubuntu 25.04 (plucky) or 25.10 (questing) to Ubuntu 26.04 (resolute)", migrateHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("Ubuntu 25.10 (plucky)", migrateHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("Apkg Package Manager", migrateHtml, StringComparison.Ordinal);
        Assert.Contains("tmux new -s anduinos-migration", migrateHtml, StringComparison.Ordinal);
        Assert.Contains("sudo do_anduinos_upgrade", migrateHtml, StringComparison.Ordinal);
        Assert.Contains("sudo apt update && sudo apt full-upgrade", migrateHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("no manual intervention needed", migrateHtml, StringComparison.OrdinalIgnoreCase);

        var historyResponse = await Http.GetAsync("/HistoryBuilds.html");
        historyResponse.EnsureSuccessStatusCode();
        var historyHtml = System.Net.WebUtility.HtmlDecode(await historyResponse.Content.ReadAsStringAsync());
        Assert.Contains("declarative packaging, signed APT repositories", historyHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("Apkg package manager", historyHtml, StringComparison.Ordinal);
        Assert.Contains("GNOME 42", historyHtml, StringComparison.Ordinal);

        var thankYouResponse = await Http.GetAsync("/thankyou.html?download=amd64&version=2.0.6");
        thankYouResponse.EnsureSuccessStatusCode();
        var thankYouHtml = System.Net.WebUtility.HtmlDecode(await thankYouResponse.Content.ReadAsStringAsync());
        Assert.Contains("erases the entire drive", thankYouHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("Change LBA size to 4K for optimal performance", thankYouHtml, StringComparison.Ordinal);
        Assert.Contains("Try or Install AnduinOS", thankYouHtml, StringComparison.Ordinal);

        var containerResponse = await Http.GetAsync("/Container.html");
        containerResponse.EnsureSuccessStatusCode();
        var containerHtml = System.Net.WebUtility.HtmlDecode(await containerResponse.Content.ReadAsStringAsync());
        Assert.Contains("Single-Layer Architecture", containerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("Zero-Layer Architecture", containerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("every compression format covered", containerHtml, StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task GetUnderTheHoodRendersEngineeringTransparencyAndVerifiedLinks()
    {
        var indexHtml = await (await Http.GetAsync("/")).Content.ReadAsStringAsync();
        Assert.AreEqual("/under-the-hood", GetAnchorHrefById(indexHtml, "under-the-hood-link"));

        var response = await Http.GetAsync("/under-the-hood");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        var decoded = System.Net.WebUtility.HtmlDecode(html);

        Assert.Contains("<title>Under the Hood | AnduinOS</title>", html, StringComparison.Ordinal);
        Assert.Contains("<link rel=\"canonical\" href=\"https://www.anduinos.com/under-the-hood\">", html, StringComparison.Ordinal);
        Assert.Contains("css/showcase.css", html, StringComparison.Ordinal);
        Assert.Contains("js/showcase.js", html, StringComparison.Ordinal);
        Assert.Contains("data-sc-drawer", html, StringComparison.Ordinal);
        Assert.Contains("data-detail-id=\"firefox\"", html, StringComparison.Ordinal);
        Assert.Contains("data-detail-id=\"arm64\"", html, StringComparison.Ordinal);
        Assert.Contains("data-detail-id=\"wayland-hdr\"", html, StringComparison.Ordinal);
        Assert.Contains("data-detail-id=\"windows-dual-boot\"", html, StringComparison.Ordinal);
        Assert.Contains("data-detail-id=\"swap\"", html, StringComparison.Ordinal);
        Assert.Contains("data-detail-id=\"kernel-sysctl\"", html, StringComparison.Ordinal);
        Assert.Contains("data-detail-id=\"drivers\"", html, StringComparison.Ordinal);
        Assert.Contains("data-detail-id=\"edge-ai\"", html, StringComparison.Ordinal);
        Assert.Contains("data-detail-id=\"hardware-security\"", html, StringComparison.Ordinal);
        Assert.Contains("data-detail-id=\"factory-reset\"", html, StringComparison.Ordinal);
        Assert.Contains("data-detail-id=\"btrfs-rollback\"", html, StringComparison.Ordinal);
        Assert.Contains("data-detail-id=\"btrfs-scrub\"", html, StringComparison.Ordinal);
        Assert.Contains("data-detail-id=\"exe-runner\"", html, StringComparison.Ordinal);
        Assert.Contains("data-detail-id=\"torrent-client\"", html, StringComparison.Ordinal);
        Assert.Contains("27 Engineering Decisions", decoded, StringComparison.Ordinal);
        Assert.Contains("Native Torrent Client", decoded, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/anduinos-torrent-client", html, StringComparison.Ordinal);
        Assert.Contains("Windows EXE Runner (415+ Rules)", decoded, StringComparison.Ordinal);
        Assert.Contains("https://docs.anduinos.com/Applications/System/Windows-EXE-Runner/Windows-EXE-Runner.html", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/anduinos-exe-runner", html, StringComparison.Ordinal);
        Assert.Contains("only base-files overrides an upstream Ubuntu package", decoded, StringComparison.Ordinal);
        Assert.Contains("Pure Dracut initramfs", decoded, StringComparison.Ordinal);
        Assert.Contains("48-character emergency recovery key that works across keyboard layouts", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("alpha48", decoded, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("migrate in place from Driver Center without changing their password", decoded, StringComparison.Ordinal);
        Assert.Contains("Real Windows 10 dual-boot stress tests", decoded, StringComparison.Ordinal);
        Assert.Contains("64 / 256 MiB", decoded, StringComparison.Ordinal);
        Assert.Contains("ntsync", decoded, StringComparison.Ordinal);
        Assert.Contains("1 GB", decoded, StringComparison.Ordinal);
        Assert.Contains("discrete-GPU launch", decoded, StringComparison.Ordinal);
        Assert.Contains("UEFI BootNext", decoded, StringComparison.Ordinal);
        Assert.Contains("https://docs.anduinos.com/Install/Dual-Boot-With-Windows.html", html, StringComparison.Ordinal);
        Assert.Contains("https://docs.anduinos.com/Skills/System-Management/System-Tweaks-and-Sysctl.html", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/anduinos-system-tweaks", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/anduinos-kernel-parameters", html, StringComparison.Ordinal);
        Assert.Contains("Wireless Region", decoded, StringComparison.Ordinal);
        Assert.Contains("https://docs.anduinos.com/Skills/System-Management/Wi-Fi-Regulatory-Domain.html", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/anduinos-network-tweaks", html, StringComparison.Ordinal);
        Assert.Contains("Voice Typing", decoded, StringComparison.Ordinal);
        Assert.Contains("Optional offline Voice Typing", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("built-in offline Voice Typing", decoded, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("https://docs.anduinos.com/Applications/System/Control-Panel/Control-Panel.html", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/anduinos-whisper-gtk", html, StringComparison.Ordinal);
        Assert.Contains("YubiKey Security Center", decoded, StringComparison.Ordinal);
        Assert.Contains("https://docs.anduinos.com/Applications/System/YubiKey-Security-Center/YubiKey-Security-Center.html", html, StringComparison.Ordinal);
        Assert.Contains("https://docs.anduinos.com/Install/Enable-Firewall.html", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/anduinos-yubikey-manager", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/anduinos-ufwall-gtk", html, StringComparison.Ordinal);
        Assert.Contains("https://docs.anduinos.com/Install/Update-Your-System.html", html, StringComparison.Ordinal);
        Assert.Contains("SSD/NVMe performance tuning and TRIM", decoded, StringComparison.Ordinal);
        Assert.Contains("starting in AnduinOS 2.0.8 / 2.1.2, when shrinking NTFS", decoded, StringComparison.Ordinal);
        Assert.Contains("on AnduinOS 2.1.2+", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("on AnduinOS 2.1+)", decoded, StringComparison.Ordinal);
        Assert.Contains("Reliable encrypted-boot display (AnduinOS 2.0.8+ / 2.1.2+)", decoded, StringComparison.Ordinal);
        Assert.Contains("https://docs.anduinos.com/Skills/System-Management/LUKS2-Disk-Encryption-Performance.html", html, StringComparison.Ordinal);
        Assert.Contains("home-suite/snapshots.webp", html, StringComparison.Ordinal);
        Assert.Contains("snapshots-scheduled.png", html, StringComparison.Ordinal);
        Assert.Contains("home-suite/driver-center.webp", html, StringComparison.Ordinal);
        Assert.Contains("home-suite/virtual-memory.webp", html, StringComparison.Ordinal);
        Assert.Contains("home-suite/yubikey.webp", html, StringComparison.Ordinal);
        Assert.Contains("home-suite/torrent-client.webp", html, StringComparison.Ordinal);
        Assert.DoesNotContain("snapshots-overview.png", html, StringComparison.Ordinal);
        Assert.DoesNotContain("driver-center-overview.png", html, StringComparison.Ordinal);
        Assert.DoesNotContain("swap-control-overview.png", html, StringComparison.Ordinal);
        Assert.DoesNotContain("yubikey-security-center.png", html, StringComparison.Ordinal);
        Assert.Contains("property=\"og:image\" content=\"https://www.anduinos.com/images/og/og-home.png\"", html, StringComparison.Ordinal);
        Assert.Contains("Live Hardware Memory Map", decoded, StringComparison.Ordinal);
        Assert.Contains("IPU6/IPU7", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("not yet available for purchase", decoded, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("(in development)", decoded, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("40 GiB", decoded, StringComparison.Ordinal);
        Assert.Contains("50 MiB/s", decoded, StringComparison.Ordinal);
        Assert.Contains("free space", decoded, StringComparison.Ordinal);
        Assert.Contains("independent off-device backups", decoded, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/anduinos-btrfs-snapshots-manager", html, StringComparison.Ordinal);
        Assert.Contains("ARM64", decoded, StringComparison.Ordinal);
        Assert.Contains("HDR", decoded, StringComparison.Ordinal);
        Assert.Contains("VRR", decoded, StringComparison.Ordinal);
        Assert.Contains("Swap Control", decoded, StringComparison.Ordinal);
        Assert.Contains("Driver Center", decoded, StringComparison.Ordinal);
        Assert.Contains("Flatpak", decoded, StringComparison.Ordinal);
        Assert.Contains("Factory Reset", decoded, StringComparison.Ordinal);
        Assert.Contains("Why AI", decoded, StringComparison.Ordinal);
        Assert.Contains("GTK4", decoded, StringComparison.Ordinal);
        Assert.Contains("Zero Snap", decoded, StringComparison.Ordinal);
        Assert.Contains("Unified Appearance, Layouts & Theme Sync", decoded, StringComparison.Ordinal);
        Assert.Contains("4 Layouts · 9 Accents", decoded, StringComparison.Ordinal);
        Assert.Contains("29 Languages", decoded, StringComparison.Ordinal);
        Assert.Contains("Btrfs Rollback", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Declarative installer tests", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("-24.3%", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("8/8", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("publishing screenshots and logs openly", decoded, StringComparison.Ordinal);
        Assert.Contains("250 MiB", decoded, StringComparison.Ordinal);
        Assert.Contains("80% / 20s", decoded, StringComparison.Ordinal);
        Assert.Contains("Open-Source QEMU Automated Tests", decoded, StringComparison.Ordinal);
        Assert.Contains("10–10,000 MiB/s", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Default I/O cap (10–500)", decoded, StringComparison.Ordinal);
        Assert.Contains("Ubuntu 26.10's signed GRUB drops Btrfs support", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("upstream GRUB drops Btrfs support", decoded, StringComparison.Ordinal);
        Assert.Contains("100+ modular declarative packages", decoded, StringComparison.Ordinal);
        Assert.Contains("LUKS2", decoded, StringComparison.Ordinal);
        Assert.Contains("Secure Boot", decoded, StringComparison.Ordinal);
        Assert.Contains("Unmodified Firefox .deb with written Mozilla trademark permission", decoded, StringComparison.Ordinal);
        Assert.Contains("does not imply official Mozilla review, certification, or endorsement", decoded, StringComparison.Ordinal);
        Assert.Contains("Roll back updates on reboot, rescue files & guard disk space", decoded, StringComparison.Ordinal);
        Assert.Contains("bypass copy-on-write", decoded, StringComparison.Ordinal);
        Assert.Contains("Gemma 4 E2B", decoded, StringComparison.Ordinal);
        Assert.Contains("Apache-2.0", decoded, StringComparison.Ordinal);
        Assert.Contains("AIURSOFT LIMITED (Hong Kong SAR)", decoded, StringComparison.Ordinal);
        Assert.Contains("trademarks of their respective owners", decoded, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/anduinos-driver-center", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/anduinos-secureboot-toolkit", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/blob/master/anduinos-why-ai/MODEL-NOTICE", html, StringComparison.Ordinal);
        Assert.Contains("user-initiated, one-time online step", decoded, StringComparison.Ordinal);
        Assert.Contains("one-time guided machine key", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("GNOME VM stress tests", decoded, StringComparison.Ordinal);
        Assert.Contains("Foreground window CPU & I/O weight", decoded, StringComparison.Ordinal);
        Assert.Contains("legal@aiursoft.com", decoded, StringComparison.Ordinal);
        Assert.Contains("Honest engineering boundaries.", decoded, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/anduinos-no-snapd", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/anduinos-appearance", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/anduinos-theme-sync", html, StringComparison.Ordinal);
        Assert.Contains("https://docs.anduinos.com/Applications/System/AnduinOS-Appearance/AnduinOS-Appearance.html", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/anduinos-installer-beta", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/blob/master/anduinos-uresourced/ARCHITECTURE.md", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/firefox-anduinos", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-2/blob/master/OSS.md", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/Apkg", html, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/blob/master/anduinos-swapcontrol-gtk/ARCHITECTURE.md", html, StringComparison.Ordinal);
        Assert.DoesNotContain("100% Dracut", decoded, StringComparison.Ordinal);
        // Keep Under the Hood accurate and readable for normal users — no stale FS options, CLI flags, or config paths.
        Assert.DoesNotContain("XFS", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("F2FS", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("AnduinOS 2.0.7", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("sudo apt install", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Pin-Priority", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("AT-SPI", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("lower dirty-writeback ratios (5%/10%)", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("/usr/libexec/", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("zone1970.tab", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("/etc/iw-regdomain", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("60-anduinos-tweaks.conf", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("60-anduinos-io-scheduler.rules", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("queue/rotational", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("unlock-grubenv", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("99-anduinos-intel-graphics.cfg", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Glass Card v1.3", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Zero-CSS", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Official Mozilla Firefox brand authorization", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Mozilla-reviewed", decoded, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Snapdragon", decoded, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("100% Open", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("with zero reboot", decoded, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("kernel signing", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("ZRAM multi-compression", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("real-hardware", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Community Edition", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("AnduinOS Community", decoded, StringComparison.Ordinal);

        // Verify zh-CN view resources resolve cleanly with human-friendly Simplified Chinese.
        var localizerFactory = GetService<Microsoft.Extensions.Localization.IStringLocalizerFactory>();
        var assemblyName = typeof(Startup).Assembly.GetName().Name!;
        var originalUiCulture = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo("zh-CN");
            var uthLocalizer = localizerFactory.Create("Views.Home.UnderTheHood", assemblyName);
            var expectedZh = new Dictionary<string, string>
            {
                ["Dual-boot alongside Windows without BitLocker surprises"] = "与 Windows 双系统共存，不触发 BitLocker 恢复锁",
                ["Private voice dictation & optional local AI—100% on your PC"] = "私密离线语音听写与可选本地 AI——全程跑在你自己电脑上",
                ["Hardware-key desktop security & firewall without terminal guesswork"] = "硬件密钥安全与原生防火墙，告别繁琐终端配置",
                ["Stock Ubuntu kernel, tuned for real-world desktop work"] = "原版 Ubuntu 内核，面向真实桌面体验的克制调优",
                ["One native Driver Center for hardware & system health"] = "一站式原生驱动中心与硬件健康体检",
                ["One coherent desktop across GTK, Qt, and Firefox"] = "跨越 GTK、Qt 与 Firefox 的统一桌面视觉",
                ["Windows EXE Runner (415+ Rules)"] = "Windows EXE 运行器（415+ 规则）",
                ["Auto Swap, ZRAM & Swap Control"] = "自动 Swap、ZRAM 与虚拟内存控制"
            };
            foreach (var (key, expectedValue) in expectedZh)
            {
                var localized = uthLocalizer[key];
                Assert.IsFalse(localized.ResourceNotFound, $"Expected zh-CN resource for {key}");
                Assert.AreEqual(expectedValue, localized.Value);
                Assert.DoesNotContain("/usr/libexec/", localized.Value, StringComparison.Ordinal);
                Assert.DoesNotContain("zone1970.tab", localized.Value, StringComparison.Ordinal);
            }
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [TestMethod]
    public async Task GetProRendersMergedRecoveryArchitectureAndTrustClaims()
    {
        var recoveryRemovedResponse = await Http.GetAsync("/recovery");
        Assert.AreEqual(System.Net.HttpStatusCode.NotFound, recoveryRemovedResponse.StatusCode);

        var response = await Http.GetAsync("/pro");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        var decoded = System.Net.WebUtility.HtmlDecode(html);

        Assert.Contains("<link rel=\"canonical\" href=\"https://www.anduinos.com/pro\">", html, StringComparison.Ordinal);
        Assert.Contains("/images/pro/wallpaper-nz-night.webp", html, StringComparison.Ordinal);
        Assert.Contains("/images/pro/wallpaper-cyber-core.webp", html, StringComparison.Ordinal);
        Assert.Contains("NOT licensed under the GNU GPL", decoded, StringComparison.Ordinal);
        Assert.Contains("aimeeking", decoded, StringComparison.Ordinal);
        Assert.Contains("/usr/share/doc/anduinos-wallpapers-pro/copyright", decoded, StringComparison.Ordinal);
        Assert.Contains("#4-intellectual-property", html, StringComparison.Ordinal);
        Assert.Contains("data-pro-drawer", html, StringComparison.Ordinal);
        Assert.Contains("data-pro-detail-id=\"pro-env\"", html, StringComparison.Ordinal);
        Assert.Contains("data-pro-detail-id=\"pro-sig\"", html, StringComparison.Ordinal);
        Assert.Contains("data-pro-detail-id=\"pro-luks\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-pro-detail-id=\"btrfs-split\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-pro-detail-id=\"btrfs-retention\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-pro-detail-id=\"btrfs-scrub\"", html, StringComparison.Ordinal);
        Assert.Contains("/under-the-hood#uth-storage", html, StringComparison.Ordinal);
        Assert.Contains("AOS_RECOVERY", decoded, StringComparison.Ordinal);
        Assert.Contains("SHA256SUMS.sig", decoded, StringComparison.Ordinal);
        Assert.Contains("https://github.com/AiursoftWeb/AnduinOS-Packages/tree/master/anduinos-recovery-env", html, StringComparison.Ordinal);
        Assert.Contains("Snapshot Current State", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("not yet available for purchase", decoded, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("English-only graphical UI", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Creates an automatic safety snapshot before rolling back", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("automatically trims old automatic snapshots", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Community Edition", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("AnduinOS Community", decoded, StringComparison.Ordinal);

        var trustHtml = System.Net.WebUtility.HtmlDecode(await (await Http.GetAsync("/trust")).Content.ReadAsStringAsync());
        Assert.Contains("background activation daemons", trustHtml, StringComparison.Ordinal);
        Assert.Contains("user-initiated one-time online activation", trustHtml, StringComparison.Ordinal);
        Assert.Contains("No DRM lock-out:", trustHtml, StringComparison.Ordinal);
        Assert.Contains("BR 79541265", trustHtml, StringComparison.Ordinal);
        Assert.Contains("Not affiliated with, endorsed by, or sponsored by Microsoft or Canonical.", trustHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/press\"", trustHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"https://docs.anduinos.com/Install/Download-AnduinOS.html\" target=\"_blank\" rel=\"noopener noreferrer\"", trustHtml, StringComparison.Ordinal);
        Assert.Contains("locally MOK-signed AnduinOS GRUB", trustHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("or background activation.", trustHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("Documented kernel signing", trustHtml, StringComparison.Ordinal);

        var homeHtml = await Http.GetStringAsync("/");
        Assert.Contains("id=\"system-req-hardware-link\"", homeHtml, StringComparison.Ordinal);
        Assert.Contains("Browse tested hardware", homeHtml, StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task LegalPagesProperlyHtmlEncodeQuotesInMetaDescription()
    {
        var termsHtml = await (await Http.GetAsync("/terms.html")).Content.ReadAsStringAsync();
        var termsMeta = System.Text.RegularExpressions.Regex.Match(
            termsHtml,
            @"<meta\s+name=""description""\s+content=""([^""]+)""\s*>",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.IsTrue(termsMeta.Success, "Expected intact meta description on /terms.html.");
        Assert.Contains("(&quot;Website&quot;)", termsMeta.Groups[1].Value, StringComparison.Ordinal);
        Assert.Contains("Terms of Service (&quot;Terms&quot;).", termsMeta.Groups[1].Value, StringComparison.Ordinal);

        var refundHtml = await (await Http.GetAsync("/refund.html")).Content.ReadAsStringAsync();
        var refundMeta = System.Text.RegularExpressions.Regex.Match(
            refundHtml,
            @"<meta\s+name=""description""\s+content=""([^""]+)""\s*>",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.IsTrue(refundMeta.Success, "Expected intact meta description on /refund.html.");
        Assert.Contains("(&quot;we,&quot; &quot;us,&quot; or &quot;our&quot;).", refundMeta.Groups[1].Value, StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow("/Hardware", "https://www.anduinos.com/Hardware", SocialPreviewImageUrl)]
    [DataRow("/Container.html", "https://www.anduinos.com/Container.html", SocialPreviewImageUrl)]
    [DataRow("/HistoryBuilds.html", "https://www.anduinos.com/HistoryBuilds.html", SocialPreviewImageUrl)]
    [DataRow("/pro/offline-update-package", "https://www.anduinos.com/pro/offline-update-package", ProSocialPreviewImageUrl)]
    [DataRow("/MigrateFrom1x.html", "https://www.anduinos.com/MigrateFrom1x.html", SocialPreviewImageUrl)]
    public async Task PublicSecondaryPagesRenderCompletePngOpenGraphAndTwitterCards(
        string route,
        string expectedUrl,
        string expectedImageUrl)
    {
        var response = await Http.GetAsync(route);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains($"<meta property=\"og:url\" content=\"{expectedUrl}\">", html, StringComparison.Ordinal);
        Assert.Contains("<meta property=\"og:type\" content=\"website\">", html, StringComparison.Ordinal);
        Assert.Contains($"<meta property=\"og:image\" content=\"{expectedImageUrl}\">", html, StringComparison.Ordinal);
        Assert.Contains("<meta property=\"og:image:type\" content=\"image/png\">", html, StringComparison.Ordinal);
        Assert.Contains("<meta property=\"og:image:width\" content=\"1200\">", html, StringComparison.Ordinal);
        Assert.Contains("<meta property=\"og:image:height\" content=\"630\">", html, StringComparison.Ordinal);
        Assert.Contains("<meta name=\"twitter:card\" content=\"summary_large_image\">", html, StringComparison.Ordinal);
        Assert.Contains($"<meta name=\"twitter:image\" content=\"{expectedImageUrl}\">", html, StringComparison.Ordinal);
    }

    [TestMethod]
    public void WwwrootImagesHaveNoExactDuplicatesAndAreReferenced()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Aiursoft.AnduinOSHome.sln")))
        {
            dir = dir.Parent;
        }
        Assert.IsNotNull(dir, "Could not locate repository root containing Aiursoft.AnduinOSHome.sln.");
        var repoRoot = dir.FullName;
        var imagesRoot = Path.Combine(repoRoot, "src", "Aiursoft.AnduinOSHome", "wwwroot", "images");
        Assert.IsTrue(Directory.Exists(imagesRoot), $"Images directory not found: {imagesRoot}");

        var imageExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".webp", ".jpg", ".jpeg", ".gif"
        };

        var imageFiles = Directory.EnumerateFiles(imagesRoot, "*", SearchOption.AllDirectories)
            .Where(path => imageExtensions.Contains(Path.GetExtension(path)))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToList();
        Assert.IsTrue(imageFiles.Count > 0, "Expected image assets under wwwroot/images.");

        var byHash = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var file in imageFiles)
        {
            var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(file)));
            var rel = Path.GetRelativePath(repoRoot, file).Replace('\\', '/');
            if (!byHash.TryGetValue(hash, out var list))
            {
                list = [];
                byHash[hash] = list;
            }
            list.Add(rel);
        }

        // Public Aiursoft ecosystem gallery endpoint (hotlinked by Template & FMC as
        // https://www.anduinos.com/images/screenshot.png); must stay present and never be pruned.
        var ecosystemGalleryScreenshot = Path.Combine(imagesRoot, "screenshot.png");
        Assert.IsTrue(File.Exists(ecosystemGalleryScreenshot), "Expected public ecosystem gallery image wwwroot/images/screenshot.png.");

        var duplicates = byHash.Values.Where(list => list.Count > 1).ToList();
        Assert.AreEqual(
            0,
            duplicates.Count,
            $"Found duplicate image files in wwwroot/images: {string.Join("; ", duplicates.Select(g => string.Join(" == ", g)))}");

        var srcRoot = Path.Combine(repoRoot, "src");
        var sourceContents = Directory.EnumerateFiles(srcRoot, "*", SearchOption.AllDirectories)
            .Where(path =>
            {
                var ext = Path.GetExtension(path);
                return ext.Equals(".cshtml", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".cs", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".js", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".css", StringComparison.OrdinalIgnoreCase);
            })
            .Select(File.ReadAllText)
            .ToList();

        var externalContractFileNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "screenshot.png"
        };

        var unreferenced = new List<string>();
        foreach (var file in imageFiles)
        {
            var fileName = Path.GetFileName(file);
            if (externalContractFileNames.Contains(fileName))
            {
                continue;
            }
            if (!sourceContents.Any(text => text.Contains(fileName, StringComparison.Ordinal)))
            {
                unreferenced.Add(Path.GetRelativePath(repoRoot, file).Replace('\\', '/'));
            }
        }

        Assert.AreEqual(
            0,
            unreferenced.Count,
            $"Found unreferenced image files in wwwroot/images: {string.Join(", ", unreferenced)}");
    }

    [TestMethod]
    public async Task AllRenderedPublicPagesAndClientAssetsHaveZeroBrokenImages()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Aiursoft.AnduinOSHome.sln")))
        {
            dir = dir.Parent;
        }
        Assert.IsNotNull(dir, "Could not locate repository root containing Aiursoft.AnduinOSHome.sln.");
        var wwwroot = Path.Combine(dir.FullName, "src", "Aiursoft.AnduinOSHome", "wwwroot");
        Assert.IsTrue(Directory.Exists(wwwroot), $"wwwroot directory not found: {wwwroot}");

        var imagePathRegex = new System.Text.RegularExpressions.Regex(
            @"(?:https://www\.anduinos\.com)?(/images/[A-Za-z0-9._/\-]+\.(?:png|webp|jpg|jpeg|gif|svg|ico))(?:\?[^""'\s)>]*)?",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        var routes = new[]
        {
            "/",
            "/thankyou.html",
            "/under-the-hood",
            "/press",
            "/pro",
            "/trust",
            "/Compare.html",
            "/privacy.html",
            "/terms.html",
            "/refund.html"
        };

        var missing = new List<string>();
        var checkedPaths = new HashSet<string>(StringComparer.Ordinal);

        void VerifyImageRefs(string sourceName, string content)
        {
            foreach (System.Text.RegularExpressions.Match match in imagePathRegex.Matches(content))
            {
                var relUrl = match.Groups[1].Value;
                checkedPaths.Add(relUrl);
                var diskPath = Path.Combine(wwwroot, relUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(diskPath) || new FileInfo(diskPath).Length == 0)
                {
                    missing.Add($"{sourceName} -> {relUrl}");
                }
            }
        }

        foreach (var route in routes)
        {
            var response = await Http.GetAsync(route);
            response.EnsureSuccessStatusCode();
            var html = await response.Content.ReadAsStringAsync();
            VerifyImageRefs(route, html);
        }

        foreach (var assetDir in new[] { Path.Combine(wwwroot, "js"), Path.Combine(wwwroot, "css") })
        {
            if (!Directory.Exists(assetDir))
            {
                continue;
            }
            foreach (var assetFile in Directory.EnumerateFiles(assetDir, "*", SearchOption.AllDirectories))
            {
                VerifyImageRefs(Path.GetRelativePath(wwwroot, assetFile), File.ReadAllText(assetFile));
            }
        }

        Assert.IsTrue(checkedPaths.Count >= 20, $"Expected at least 20 distinct /images/* references across public pages, found {checkedPaths.Count}.");
        Assert.AreEqual(
            0,
            missing.Count,
            $"Broken image references detected: {string.Join("; ", missing.Distinct(StringComparer.Ordinal))}");
    }

    [TestMethod]
    public async Task HomePageRendersConsumerUndoableUpdatesSectionBetweenMediaAndHardware()
    {
        var response = await Http.GetAsync("/");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();

        var mediaIdx = html.IndexOf("Windows Central", StringComparison.Ordinal);
        var sec11Idx = html.IndexOf("id=\"sec11-undo-updates\"", StringComparison.Ordinal);
        var faqIdx = html.IndexOf("id=\"accordionFaq\"", StringComparison.Ordinal);

        Assert.IsGreaterThan(0, mediaIdx, "Expected Media Reviews section on homepage.");
        Assert.IsGreaterThan(mediaIdx, sec11Idx, "Expected #sec11-undo-updates after Media Reviews.");
        Assert.IsGreaterThan(sec11Idx, faqIdx, "Expected #sec11-undo-updates before FAQ.");

        var sec11End = html.IndexOf("</section>", sec11Idx, StringComparison.Ordinal);
        Assert.IsGreaterThan(sec11Idx, sec11End);
        var sec11Html = html[sec11Idx..sec11End];

        Assert.Contains("Updates you can undo.", sec11Html, StringComparison.Ordinal);
        Assert.Contains("Deleted a file by mistake?", sec11Html, StringComparison.Ordinal);
        Assert.Contains("Step back in file history.", sec11Html, StringComparison.Ordinal);
        Assert.Contains("data-sec11-root", sec11Html, StringComparison.Ordinal);
        Assert.Contains("data-sec11-act-tab=\"0\"", sec11Html, StringComparison.Ordinal);
        Assert.Contains("data-sec11-act-tab=\"1\"", sec11Html, StringComparison.Ordinal);
        Assert.Contains("class=\"sec11-art-svg\"", sec11Html, StringComparison.Ordinal);
        Assert.Contains("href=\"/under-the-hood#uth-storage\"", sec11Html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-undo-toggle", sec11Html, StringComparison.Ordinal);
        Assert.DoesNotContain("sec11-preview-bar", sec11Html, StringComparison.Ordinal);
        Assert.DoesNotContain("Btrfs", sec11Html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("@root", sec11Html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("OpenPGP", sec11Html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("initrd", sec11Html, StringComparison.OrdinalIgnoreCase);
    }

    [TestMethod]
    public async Task HomePageRendersConsumerPerformanceSectionBetweenNativeToolsAndMedia()
    {
        var response = await Http.GetAsync("/");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();

        var sec10Idx = html.IndexOf("id=\"sec10-showcase\"", StringComparison.Ordinal);
        var sec12Idx = html.IndexOf("id=\"sec12-perf-smooth\"", StringComparison.Ordinal);
        var mediaIdx = html.IndexOf("Windows Central", StringComparison.Ordinal);

        Assert.IsGreaterThan(0, sec10Idx, "Expected #sec10-showcase on homepage.");
        Assert.IsGreaterThan(sec10Idx, sec12Idx, "Expected #sec12-perf-smooth after #sec10-showcase.");
        Assert.IsGreaterThan(sec12Idx, mediaIdx, "Expected #sec12-perf-smooth before Media Reviews.");
        Assert.Contains("aos-dark-canvas--sapphire", html, StringComparison.Ordinal);
        Assert.Contains("aos-dark-canvas--emerald", html, StringComparison.Ordinal);
        Assert.Contains("aos-canvas-divider", html, StringComparison.Ordinal);
        Assert.DoesNotContain("sec10-editorial-waves", html, StringComparison.Ordinal);
        Assert.DoesNotContain("sec12-perf-waves", html, StringComparison.Ordinal);
        Assert.DoesNotContain("sec11-undo-waves", html, StringComparison.Ordinal);
        Assert.DoesNotContain("aos-bg-preview-dock", html, StringComparison.Ordinal);
        Assert.Contains("What the press is saying", html, StringComparison.Ordinal);
        Assert.Contains("Tom's Hardware", html, StringComparison.Ordinal);
        Assert.Contains("CHIP", html, StringComparison.Ordinal);
        Assert.Contains("Clubic", html, StringComparison.Ordinal);
        Assert.Contains("Genbeta", html, StringComparison.Ordinal);
        Assert.Contains("i-tried-anduinos-2-0-easiest-way-to-ditch-windows-for-linux", html, StringComparison.Ordinal);
        Assert.Contains("class=\"dw-rating-seal\"", html, StringComparison.Ordinal);
        Assert.Contains("https://distrowatch.com/dwres.php?resource=ratings&amp;distro=anduin", html, StringComparison.Ordinal);
        Assert.Contains("DistroWatch rating", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<strong>9.0</strong>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("aimer.aiursoft.com", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("yuyuyuyublog.aiursoft.com", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("cody.aiursoft.com", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Fluent Theme Author (Upstream)", html, StringComparison.Ordinal);
        Assert.Contains("Yuyuyuyu", html, StringComparison.Ordinal);
        Assert.Contains("Cody Ray", html, StringComparison.Ordinal);
        Assert.Contains("coderay.webp", html, StringComparison.Ordinal);
        Assert.Contains("Khalid", html, StringComparison.Ordinal);
        Assert.Contains("khalid.webp", html, StringComparison.Ordinal);
        Assert.Contains("Community Member", html, StringComparison.Ordinal);
        Assert.Contains("AnduinOS made me divorce Windows after 22 years of marriage and divorce Linux Mint after 2 years of marriage.", html, StringComparison.Ordinal);
        Assert.DoesNotContain(">Aimer<", html, StringComparison.Ordinal);

        var sec12End = html.IndexOf("</section>", sec12Idx, StringComparison.Ordinal);
        Assert.IsGreaterThan(sec12Idx, sec12End);
        var sec12Html = html[sec12Idx..sec12End];

        Assert.Contains("Busy in the background.", sec12Html, StringComparison.Ordinal);
        Assert.Contains("More apps open.", sec12Html, StringComparison.Ordinal);
        Assert.Contains("Smooth under heavy load.", sec12Html, StringComparison.Ordinal);
        Assert.Contains("data-sec12-root", sec12Html, StringComparison.Ordinal);
        Assert.Contains("data-sec12-act-tab=\"0\"", sec12Html, StringComparison.Ordinal);
        Assert.Contains("data-sec12-act-tab=\"1\"", sec12Html, StringComparison.Ordinal);
        Assert.Contains("class=\"sec12-art-svg\"", sec12Html, StringComparison.Ordinal);
        Assert.Contains("href=\"/under-the-hood#uth-perf\"", sec12Html, StringComparison.Ordinal);
        Assert.DoesNotContain("uresourced", sec12Html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("cgroups", sec12Html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ZRAM", sec12Html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("dirty_bytes", sec12Html, StringComparison.OrdinalIgnoreCase);
    }

    [TestMethod]
    public async Task HomePageRendersRefactoredEightItemFaqWithProValueAndMigrationGuide()
    {
        var response = await Http.GetAsync("/");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();

        var faqIdx = html.IndexOf("id=\"accordionFaq\"", StringComparison.Ordinal);
        Assert.IsGreaterThan(0, faqIdx, "Expected #accordionFaq on homepage.");
        var faqEnd = html.IndexOf("</section>", faqIdx, StringComparison.Ordinal);
        Assert.IsGreaterThan(faqIdx, faqEnd);
        var faqHtml = html[faqIdx..faqEnd];

        Assert.AreEqual(8, CountOccurrences(faqHtml, "class=\"faq-trigger collapsed\""));
        for (var i = 0; i < 8; i++)
        {
            Assert.Contains($"id=\"faq{i}\"", faqHtml, StringComparison.Ordinal);
            Assert.Contains($"id=\"collapseFaq{i}\"", faqHtml, StringComparison.Ordinal);
            Assert.Contains($"aria-labelledby=\"faq{i}\"", faqHtml, StringComparison.Ordinal);
        }

        Assert.Contains("Is AnduinOS free, and is Pro worth buying?", faqHtml, StringComparison.Ordinal);
        Assert.Contains("US$29 purchase plus applicable taxes", faqHtml, StringComparison.Ordinal);
        Assert.Contains("25-min target", faqHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/pro\"", faqHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/under-the-hood#uth-storage\"", faqHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/privacy.html\"", faqHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/trust\"", faqHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"https://licenses.anduinos.com/MySupport\"", faqHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/MigrateFrom1x.html\"", faqHtml, StringComparison.Ordinal);
        Assert.Contains("do_anduinos_upgrade", faqHtml, StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task MarketingNavbarAndFooterRenderUpdatedLinksActiveStateAndAccessibility()
    {
        var homeResponse = await Http.GetAsync("/");
        homeResponse.EnsureSuccessStatusCode();
        var homeHtml = await homeResponse.Content.ReadAsStringAsync();

        var navStart = homeHtml.IndexOf("<nav ", StringComparison.Ordinal);
        var navEnd = homeHtml.IndexOf("</nav>", navStart, StringComparison.Ordinal);
        Assert.IsGreaterThan(navStart, navEnd);
        var navHtml = homeHtml[navStart..navEnd];

        Assert.Contains("navbar-expand-xl", navHtml, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"Main navigation\"", navHtml, StringComparison.Ordinal);
        Assert.Contains("data-bs-target=\"#marketingNavbarCollapse\"", navHtml, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"Toggle navigation\"", navHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/pro\"", navHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/under-the-hood\"", navHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/Hardware\"", navHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"https://docs.anduinos.com\"", navHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"https://news.aiursoft.com\"", navHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"https://github.com/Anduin2017/AnduinOS/discussions\"", navHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("/Container.html", navHtml, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Source Code", navHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("aria-current=\"page\"", navHtml, StringComparison.Ordinal);

        var footerStart = homeHtml.IndexOf("<footer ", StringComparison.Ordinal);
        var footerEnd = homeHtml.IndexOf("</footer>", footerStart, StringComparison.Ordinal);
        Assert.IsGreaterThan(footerStart, footerEnd);
        var footerHtml = homeHtml[footerStart..footerEnd];

        Assert.Contains("aria-label=\"Select language\"", footerHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/pro\"", footerHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"https://licenses.anduinos.com/\"", footerHtml, StringComparison.Ordinal);
        Assert.Contains("AnduinOS License Center", footerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("Licensing Center", footerHtml, StringComparison.Ordinal);
        Assert.Contains(">Legal</h4>", footerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain(">Legals</h4>", footerHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/Container.html\"", footerHtml, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("href=\"https://docs.anduinos.com\"", footerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("https://docs.anduinos.com/index.html", footerHtml, StringComparison.Ordinal);

        foreach (var (route, expectedHref) in new[]
                 {
                     ("/pro", "href=\"/pro\""),
                     ("/under-the-hood", "href=\"/under-the-hood\""),
                     ("/Hardware", "href=\"/Hardware\"")
                 })
        {
            var pageResponse = await Http.GetAsync(route);
            pageResponse.EnsureSuccessStatusCode();
            var pageHtml = await pageResponse.Content.ReadAsStringAsync();
            var pageNavStart = pageHtml.IndexOf("<nav ", StringComparison.Ordinal);
            var pageNavEnd = pageHtml.IndexOf("</nav>", pageNavStart, StringComparison.Ordinal);
            Assert.IsGreaterThan(pageNavStart, pageNavEnd, $"Expected navbar on {route}.");
            var pageNavHtml = pageHtml[pageNavStart..pageNavEnd];

            Assert.AreEqual(1, CountOccurrences(pageNavHtml, "aria-current=\"page\""), $"Expected exactly one active nav item on {route}.");
            var activeLinkPattern = $"aria-current=\"page\" {expectedHref}";
            Assert.Contains(activeLinkPattern, pageNavHtml, StringComparison.Ordinal);
        }

        // Verify all 28 localized cultures resolve every navbar and footer resource key.
        var localizerFactory = GetService<Microsoft.Extensions.Localization.IStringLocalizerFactory>();
        var assemblyName = typeof(Startup).Assembly.GetName().Name!;
        var navbarLocalizer = localizerFactory.Create("Views.Shared.Components.MarketingNavbar.Default", assemblyName);
        var footerLocalizer = localizerFactory.Create("Views.Shared.Components.MarketingFooter.Default", assemblyName);
        var navKeys = new[] { "Main navigation", "Toggle navigation", "Pro", "Under the Hood", "Hardware", "Docs", "News", "Community", "Download", "Download AnduinOS" };
        var footerKeys = new[] { "Select language", "Pro", "AnduinOS License Center", "Legal", "Under the Hood", "Hardware", "Container" };

        var originalUiCulture = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            foreach (var cultureName in LocalizationPlugin.SupportedCultures.Keys)
            {
                if (string.Equals(cultureName, "en-US", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo(cultureName);
                foreach (var key in navKeys)
                {
                    Assert.IsFalse(navbarLocalizer[key].ResourceNotFound, $"Missing MarketingNavbar resource '{key}' for {cultureName}.");
                }

                foreach (var key in footerKeys)
                {
                    Assert.IsFalse(footerLocalizer[key].ResourceNotFound, $"Missing MarketingFooter resource '{key}' for {cultureName}.");
                }
            }
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [TestMethod]
    public async Task HomeHeroRendersStatic3DFallbackImageAndServesAsset()
    {
        var response = await Http.GetAsync("/");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();

        var heroStart = html.IndexOf("id=\"hero-section\"", StringComparison.Ordinal);
        Assert.IsGreaterThan(0, heroStart, "Expected #hero-section on homepage.");
        var heroEnd = html.IndexOf("</section>", heroStart, StringComparison.Ordinal);
        Assert.IsGreaterThan(heroStart, heroEnd);
        var heroHtml = html[heroStart..heroEnd];

        Assert.Contains("class=\"hero-3d-fallback\"", heroHtml, StringComparison.Ordinal);
        Assert.Contains("/images/hero-laptop-fallback.webp", heroHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"hero-laptop-stage\"", heroHtml, StringComparison.Ordinal);

        var imageResponse = await Http.GetAsync("/images/hero-laptop-fallback.webp");
        imageResponse.EnsureSuccessStatusCode();
        Assert.AreEqual("image/webp", imageResponse.Content.Headers.ContentType?.MediaType);
        var bytes = await imageResponse.Content.ReadAsByteArrayAsync();
        Assert.IsGreaterThan(10_000, bytes.Length, "Expected non-trivial WebP hero fallback asset.");
    }

    [TestMethod]
    public async Task PaidModeRendersProConversionBannersDefaultOpenSupportAndOfflineUpdater()
    {
        var homeResponse = await Http.GetAsync("/");
        homeResponse.EnsureSuccessStatusCode();
        var homeHtml = System.Net.WebUtility.HtmlDecode(await homeResponse.Content.ReadAsStringAsync());
        Assert.Contains("id=\"home-pro-banner\"", homeHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/pro\"", homeHtml, StringComparison.Ordinal);
        Assert.Contains("US$29 + applicable taxes, one-time purchase for up to 7 PCs", homeHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"home-pro-preview-banner\"", homeHtml, StringComparison.Ordinal);

        var tyResponse = await Http.GetAsync("/thankyou.html");
        tyResponse.EnsureSuccessStatusCode();
        var tyHtml = System.Net.WebUtility.HtmlDecode(await tyResponse.Content.ReadAsStringAsync());
        Assert.Contains("id=\"thankyou-pro-card\"", tyHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/pro\"", tyHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"thankyou-pro-preview\"", tyHtml, StringComparison.Ordinal);

        var proResponse = await Http.GetAsync("/pro");
        proResponse.EnsureSuccessStatusCode();
        var proHtml = await proResponse.Content.ReadAsStringAsync();
        var proDecoded = System.Net.WebUtility.HtmlDecode(proHtml);

        Assert.Contains("1 year official support", proDecoded, StringComparison.Ordinal);
        Assert.Contains("Up to 7 PCs", proDecoded, StringComparison.Ordinal);
        Assert.Contains("class=\"pro-support-panel\" id=\"pro-support-details\" data-pro-support-panel aria-hidden=\"true\" inert", proHtml, StringComparison.Ordinal);
        Assert.Contains("class=\"pro-button pro-support-portal-btn\" href=\"https://licenses.anduinos.com/Buy\"", proHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/pro/offline-update-package\"", proHtml, StringComparison.Ordinal);
        Assert.Contains("/images/pro/offline-updater-preview.webp", proHtml, StringComparison.Ordinal);

        var offlineImg = await Http.GetAsync("/images/pro/offline-updater-preview.webp");
        offlineImg.EnsureSuccessStatusCode();
        Assert.AreEqual("image/webp", offlineImg.Content.Headers.ContentType?.MediaType);
        Assert.IsGreaterThan(5_000, (await offlineImg.Content.ReadAsByteArrayAsync()).Length);

        var localizerFactory = GetService<Microsoft.Extensions.Localization.IStringLocalizerFactory>();
        var assemblyName = typeof(Startup).Assembly.GetName().Name!;
        var indexLocalizer = localizerFactory.Create("Views.Home.Index", assemblyName);
        var tyLocalizer = localizerFactory.Create("Views.Home.ThankYou", assemblyName);
        var proLocalizer = localizerFactory.Create("Views.Home.Pro", assemblyName);
        var originalUiCulture = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            foreach (var cultureName in LocalizationPlugin.SupportedCultures.Keys)
            {
                if (string.Equals(cultureName, "en-US", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo(cultureName);
                Assert.IsFalse(indexLocalizer["Optional Pro"].ResourceNotFound, $"Missing Index 'Optional Pro' for {cultureName}.");
                Assert.IsFalse(indexLocalizer["Explore AnduinOS 2 Pro"].ResourceNotFound, $"Missing Index 'Explore AnduinOS 2 Pro' for {cultureName}.");
                Assert.IsFalse(tyLocalizer["Explore Pro"].ResourceNotFound, $"Missing ThankYou 'Explore Pro' for {cultureName}.");
                Assert.IsFalse(proLocalizer["1 year official support"].ResourceNotFound, $"Missing Pro '1 year official support' for {cultureName}.");
                Assert.IsFalse(proLocalizer["Up to 7 PCs"].ResourceNotFound, $"Missing Pro 'Up to 7 PCs' for {cultureName}.");
                Assert.IsFalse(proLocalizer["Browse offline update packages"].ResourceNotFound, $"Missing Pro 'Browse offline update packages' for {cultureName}.");
            }
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [TestMethod]
    public async Task ProHeroRendersFullBleed3DStageFallbackAndServesAssets()
    {
        var response = await Http.GetAsync("/pro");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();

        var heroStart = html.IndexOf("id=\"pro-hero-section\"", StringComparison.Ordinal);
        Assert.IsGreaterThan(0, heroStart, "Expected #pro-hero-section on /pro.");
        var heroEnd = html.IndexOf("</section>", heroStart, StringComparison.Ordinal);
        Assert.IsGreaterThan(heroStart, heroEnd);
        var heroHtml = html[heroStart..heroEnd];

        Assert.Contains("class=\"pro-hero-3d-fallback\"", heroHtml, StringComparison.Ordinal);
        Assert.Contains("/images/pro/pro-hero-fallback.webp", heroHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"pro-hero-laptop-stage\"", heroHtml, StringComparison.Ordinal);
        Assert.Contains("data-desktop-url=\"/images/pro/pro-desktop-nz.webp?v=", heroHtml, StringComparison.Ordinal);
        Assert.Contains("data-module-url=\"/js/togo-laptop-3d.bundle.js?v=", heroHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"pro-hero-replay-btn\"", heroHtml, StringComparison.Ordinal);
        Assert.Contains("<link rel=\"modulepreload\" href=\"/js/togo-laptop-3d.bundle.js?v=", html, StringComparison.Ordinal);

        var fallbackResponse = await Http.GetAsync("/images/pro/pro-hero-fallback.webp");
        fallbackResponse.EnsureSuccessStatusCode();
        Assert.AreEqual("image/webp", fallbackResponse.Content.Headers.ContentType?.MediaType);
        Assert.IsGreaterThan(10_000, (await fallbackResponse.Content.ReadAsByteArrayAsync()).Length);

        var desktopResponse = await Http.GetAsync("/images/pro/pro-desktop-nz.webp");
        desktopResponse.EnsureSuccessStatusCode();
        Assert.AreEqual("image/webp", desktopResponse.Content.Headers.ContentType?.MediaType);
        Assert.IsGreaterThan(20_000, (await desktopResponse.Content.ReadAsByteArrayAsync()).Length);

        var bundleResponse = await Http.GetAsync("/js/togo-laptop-3d.bundle.js");
        bundleResponse.EnsureSuccessStatusCode();
        var bundleJs = await bundleResponse.Content.ReadAsStringAsync();
        Assert.Contains("createLaptopStage", bundleJs, StringComparison.Ordinal);
        Assert.Contains("createProLaptopStage", bundleJs, StringComparison.Ordinal);
        Assert.Contains("Unlocked LUKS2 root volume (nvme0n1p2)", bundleJs, StringComparison.Ordinal);
        Assert.DoesNotContain("Waiting for disk unlock passphrase", bundleJs, StringComparison.Ordinal);
        var unlockIdx = bundleJs.IndexOf("Unlock Encrypted Disk", StringComparison.Ordinal);
        var bootSplashIdx = bundleJs.IndexOf("ANDUINOS 2 PRO", StringComparison.Ordinal);
        Assert.IsGreaterThan(0, unlockIdx, "Expected LUKS2 unlock prompt in Pro 3D bundle.");
        Assert.IsGreaterThan(unlockIdx, bootSplashIdx, "LUKS2 unlock must precede post-unlock systemd boot splash.");
    }

    [TestMethod]
    public async Task ContainerPageRendersReadableContrastInlineCodeAndLowercaseRedirect()
    {
        var redirectResponse = await Http.GetAsync("/container");
        Assert.AreEqual(System.Net.HttpStatusCode.MovedPermanently, redirectResponse.StatusCode);
        Assert.AreEqual("/Container.html", redirectResponse.Headers.Location?.OriginalString);

        var response = await Http.GetAsync("/Container.html");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();

        // No obsidian dark .ai-section bleed onto light-theme sections.
        Assert.DoesNotContain("ai-section", html, StringComparison.Ordinal);
        // Dark-background section headings must explicitly render in white.
        Assert.Contains("<h2 class=\"h1 text-white mb-3\">One command. Instantly better.</h2>", html, StringComparison.Ordinal);
        Assert.Contains("<h2 class=\"h1 text-white mb-3\">Ready to upgrade your containers?</h2>", html, StringComparison.Ordinal);
        // White terminal card must not contain invisible white-on-white output.
        Assert.DoesNotContain("<div class=\"text-white-50 mb-2\">Reading package lists... Done</div>", html, StringComparison.Ordinal);
        Assert.Contains("<div class=\"text-secondary mb-2\">Reading package lists... Done</div>", html, StringComparison.Ordinal);
        // Inline Markdown backticks must be formatted as <code> tags, never shown verbatim.
        Assert.DoesNotContain("`apt install`", html, StringComparison.Ordinal);
        Assert.DoesNotContain("`RUN apt install`", html, StringComparison.Ordinal);
        Assert.DoesNotContain("`ubuntu:latest`", html, StringComparison.Ordinal);
        Assert.DoesNotContain("`FROM scratch`", html, StringComparison.Ordinal);
        Assert.DoesNotContain("`anduinos-apt-config`", html, StringComparison.Ordinal);
        Assert.Contains("<code>apt install</code>", html, StringComparison.Ordinal);
        Assert.Contains("<code>FROM scratch</code>", html, StringComparison.Ordinal);
        Assert.Contains("<code>anduinos-apt-config</code>", html, StringComparison.Ordinal);
        // Replace tofu-prone sparkle emoji with FontAwesome icons and keep stats centered.
        Assert.DoesNotContain("✨", html, StringComparison.Ordinal);
        Assert.Contains("row g-4 text-center justify-content-center", html, StringComparison.Ordinal);
        // Keep $ prompt outside selectable <code> command.
        Assert.DoesNotContain(">$ sudo docker run", html, StringComparison.Ordinal);
        Assert.Contains(">sudo docker run -it aiursoft/anduinos bash</code>", html, StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task DownloadDialogAndThankYouRenderHttpsCopyButtonsSafetyChecklistAnd28Locales()
    {
        var homeResponse = await Http.GetAsync("/");
        homeResponse.EnsureSuccessStatusCode();
        var homeHtml = await homeResponse.Content.ReadAsStringAsync();

        // Mobile order puts 2.0 LTS first and 1.x migration third while keeping desktop layout unchanged.
        Assert.Contains($"class=\"col-lg-6 mb-4 mb-lg-0 order-1 order-lg-0\" id=\"{VersionData.Resolute.DownloadAnchor}\"", homeHtml, StringComparison.Ordinal);
        Assert.Contains($"class=\"col-lg-3 mb-4 mb-lg-0 order-2 order-lg-0\" id=\"{VersionData.Stonking.DownloadAnchor}\"", homeHtml, StringComparison.Ordinal);
        Assert.Contains("class=\"col-lg-3 order-3 order-lg-0\"", homeHtml, StringComparison.Ordinal);

        // Download modal uses Direct (HTTPS), keeps architectures peer without a Recommended badge, demotes Close, and opens docs in new tab.
        var modalStart = homeHtml.IndexOf("id=\"download-modal\"", StringComparison.Ordinal);
        Assert.IsGreaterThan(0, modalStart);
        var modalEnd = homeHtml.IndexOf("id=\"download-fast-track-modal\"", modalStart, StringComparison.Ordinal);
        Assert.IsGreaterThan(modalStart, modalEnd);
        var modalHtml = homeHtml[modalStart..modalEnd];

        Assert.DoesNotContain("Direct (HTTP)", modalHtml, StringComparison.Ordinal);
        Assert.Contains(">Direct (HTTPS)</a>", modalHtml, StringComparison.Ordinal);
        Assert.DoesNotContain(">Recommended</span>", modalHtml, StringComparison.Ordinal);
        Assert.Contains("<button type=\"button\" class=\"btn btn-outline-secondary\" data-bs-dismiss=\"modal\">Close</button>", modalHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"https://docs.anduinos.com/Install/Download-AnduinOS.html\" target=\"_blank\" rel=\"noopener noreferrer\"", modalHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"https://docs.anduinos.com/Install/Burn-A-USB-Stick.html\" target=\"_blank\" rel=\"noopener noreferrer\"", modalHtml, StringComparison.Ordinal);

        // ThankYou page shows pre-flash safety reminder, copy buttons for dd/sha256sum/Get-FileHash, and target=_blank on all docs links.
        var tyResponse = await Http.GetAsync("/thankyou.html?download=amd64&version=2.0.7");
        tyResponse.EnsureSuccessStatusCode();
        var tyHtml = await tyResponse.Content.ReadAsStringAsync();

        Assert.Contains("id=\"thankyou-preflash-checklist\"", tyHtml, StringComparison.Ordinal);
        Assert.Contains("Before you flash", tyHtml, StringComparison.Ordinal);
        Assert.Contains("BitLocker", tyHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("⚠️", tyHtml, StringComparison.Ordinal);
        Assert.DoesNotContain(">Phase 0</span>", tyHtml, StringComparison.Ordinal);

        // BitTorrent download page adds the Phase 0 eyebrow above Download with BitTorrent.
        var torrentResponse = await Http.GetAsync("/thankyou.html?download=amd64-torrent&version=2.0.7");
        torrentResponse.EnsureSuccessStatusCode();
        var torrentHtml = await torrentResponse.Content.ReadAsStringAsync();
        Assert.Contains(">Phase 0</span>", torrentHtml, StringComparison.Ordinal);
        Assert.Contains("data-thankyou-copy-code=\"sudo dd if=./AnduinOS.iso of=&lt;device&gt; status=progress oflag=sync bs=4M\"", tyHtml, StringComparison.Ordinal);
        Assert.Contains("data-thankyou-copy-code=\"sha256sum ./AnduinOS-2.0.7-amd64.iso\"", tyHtml, StringComparison.Ordinal);
        Assert.Contains("data-thankyou-copy-code=\"Get-FileHash .\\AnduinOS-2.0.7-amd64.iso -Algorithm SHA256\"", tyHtml, StringComparison.Ordinal);

        // Every docs.anduinos.com link inside ThankYou body (outside navbar/footer) must open in a new tab.
        var footerIdx = tyHtml.IndexOf("<footer ", StringComparison.Ordinal);
        var navEndIdx = tyHtml.IndexOf("</nav>", StringComparison.Ordinal);
        Assert.IsGreaterThan(navEndIdx, footerIdx);
        var tyMainHtml = tyHtml[navEndIdx..footerIdx];
        var docsLinks = System.Text.RegularExpressions.Regex.Matches(
            tyMainHtml,
            @"<a\b[^>]*href=""https://docs\.anduinos\.com[^""]*""[^>]*>",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.IsGreaterThanOrEqualTo(12, docsLinks.Count);
        foreach (System.Text.RegularExpressions.Match m in docsLinks)
        {
            Assert.Contains("target=\"_blank\"", m.Value, StringComparison.Ordinal);
            Assert.Contains("rel=\"noopener noreferrer\"", m.Value, StringComparison.Ordinal);
        }

        // Verify all 28 localized cultures resolve every updated _DownloadDialog and ThankYou key.
        var localizerFactory = GetService<Microsoft.Extensions.Localization.IStringLocalizerFactory>();
        var assemblyName = typeof(Startup).Assembly.GetName().Name!;
        var dlgLocalizer = localizerFactory.Create("Views.Home._DownloadDialog", assemblyName);
        var tyLocalizer = localizerFactory.Create("Views.Home.ThankYou", assemblyName);

        var originalUiCulture = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            foreach (var cultureName in LocalizationPlugin.SupportedCultures.Keys)
            {
                if (string.Equals(cultureName, "en-US", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo(cultureName);
                Assert.IsFalse(dlgLocalizer["Direct (HTTPS)"].ResourceNotFound, $"Missing _DownloadDialog 'Direct (HTTPS)' for {cultureName}.");
                Assert.Contains("HTTPS", dlgLocalizer["Direct (HTTPS)"].Value, StringComparison.Ordinal);
                Assert.IsFalse(tyLocalizer["Phase 0"].ResourceNotFound, $"Missing ThankYou 'Phase 0' for {cultureName}.");
                Assert.IsFalse(tyLocalizer["Before you flash"].ResourceNotFound, $"Missing ThankYou 'Before you flash' for {cultureName}.");
                Assert.IsFalse(tyLocalizer["Flashing erases the entire USB drive — use an empty 8 GB+ USB stick and back up anything on it first."].ResourceNotFound, $"Missing ThankYou USB wipe warning for {cultureName}.");
                Assert.IsFalse(tyLocalizer["Coming from Windows? Back up your files, save your BitLocker recovery key, and disable Windows Fast Startup before dual-booting or installing."].ResourceNotFound, $"Missing ThankYou BitLocker reminder for {cultureName}.");
            }
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [TestMethod]
    public async Task SitePolishBugsLegalFaqAndAppWallVerified()
    {
        // 1. Under the Hood: scheduled snapshot focus target + non-planned offline update wording + concise SEO description
        var uthHtml = await Http.GetStringAsync("/under-the-hood");
        var uthDecoded = System.Net.WebUtility.HtmlDecode(uthHtml);
        Assert.Contains("data-detail-focus=\"sc-figure-snapshots-scheduled\"", uthHtml, StringComparison.Ordinal);
        Assert.Contains("data-sc-focus-target=\"sc-figure-snapshots-scheduled\"", uthHtml, StringComparison.Ordinal);
        Assert.Contains("Scheduled snapshot retention buckets and the 40 GiB free-space guard.", uthDecoded, StringComparison.Ordinal);
        Assert.Contains("covering free distribution and Pro offline update bundles", uthDecoded, StringComparison.Ordinal);
        Assert.DoesNotContain("planned Pro offline update bundles", uthDecoded, StringComparison.Ordinal);
        var uthMeta = System.Text.RegularExpressions.Regex.Match(
            uthHtml,
            @"<meta\s+name=""description""\s+content=""([^""]+)""\s*>",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.IsTrue(uthMeta.Success, "Expected meta description on /under-the-hood.");
        Assert.IsLessThanOrEqualTo(200, uthMeta.Groups[1].Value.Length, "Meta description on /under-the-hood should stay concise.");

        // 2. MigrateFrom1x: $ prompt excluded from all user-select: all code blocks
        var migrateHtml = await Http.GetStringAsync("/MigrateFrom1x.html");
        Assert.DoesNotContain(">$ ", migrateHtml, StringComparison.Ordinal);
        Assert.Contains(">tmux new -s anduinos-migration</code>", migrateHtml, StringComparison.Ordinal);
        Assert.Contains(">sudo do_anduinos_upgrade</code>", migrateHtml, StringComparison.Ordinal);
        Assert.Contains(">sudo reboot</code>", migrateHtml, StringComparison.Ordinal);

        // 3. HistoryBuilds: 1.0 Jammy Jellyfish uses Ubuntu 22.04 and footnote 1 is referenced in prose
        var historyHtml = await Http.GetStringAsync("/HistoryBuilds.html");
        var v10 = VersionData.All.Single(v => v.Version == "1.0");
        Assert.AreEqual("22.04", v10.UbuntuBase);
        Assert.Contains("are introduced.<sup>1</sup></p>", historyHtml, StringComparison.Ordinal);

        // 4. Home App Wall & FAQ #1/#5 accuracy
        var homeHtml = await Http.GetStringAsync("/");
        var homeDecoded = System.Net.WebUtility.HtmlDecode(homeHtml);
        Assert.DoesNotContain("img/apps/skype.svg", homeHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("img/apps/atom.svg", homeHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("img/apps/yuzu.svg", homeHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("img/apps/anbox.svg", homeHtml, StringComparison.Ordinal);
        Assert.Contains("full-disk encryption requires a fresh install", homeDecoded, StringComparison.Ordinal);
        Assert.Contains("via guest checkout without an account", homeDecoded, StringComparison.Ordinal);

        // 5. Legal pages: Terms official domains, Privacy news.aiursoft.com, Refund global 14-day window
        var termsHtml = await Http.GetStringAsync("/terms.html");
        Assert.Contains("href=\"https://cf.anduinos.com\"", termsHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"https://licenses.anduinos.com\"", termsHtml, StringComparison.Ordinal);

        var privacyHtml = await Http.GetStringAsync("/privacy.html");
        Assert.Contains("news.aiursoft.com", privacyHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("news.anduinos.com", privacyHtml, StringComparison.Ordinal);

        var refundHtml = System.Net.WebUtility.HtmlDecode(await Http.GetStringAsync("/refund.html"));
        Assert.Contains("Paddle's standard 14-day refund window applies", refundHtml, StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task DistroWatchLiveRatingRendersWhenCachedAndFallsBackWhenCleared()
    {
        var cache = Server!.Services.GetRequiredService<IMemoryCache>();
        var ratingService = Server.Services.GetRequiredService<DistroWatchRatingService>();

        try
        {
            // 1. Cold cache: graceful fallback pill without hardcoded score
            cache.Remove(DistroWatchRatingService.CacheKey);
            foreach (var path in new[] { "/", "/press" })
            {
                var fallbackHtml = await Http.GetStringAsync(path);
                Assert.Contains("dw-rating-seal", fallbackHtml, StringComparison.Ordinal);
                Assert.DoesNotContain("dw-rating-seal-sep", fallbackHtml, StringComparison.Ordinal);
                Assert.DoesNotContain("dw-rating-seal-score", fallbackHtml, StringComparison.Ordinal);
            }

            // 2. Populated cache: full pill with live score and review count tooltip/aria-label
            ratingService.SetCachedRating(new DistroWatchRating(9.1m, 57));
            foreach (var path in new[] { "/", "/press" })
            {
                var liveHtml = await Http.GetStringAsync(path);
                Assert.Contains("dw-rating-seal-sep", liveHtml, StringComparison.Ordinal);
                Assert.Contains("dw-rating-seal-score", liveHtml, StringComparison.Ordinal);
                Assert.Contains("<strong>9.1</strong><span class=\"dw-rating-seal-max\">/ 10</span>", liveHtml, StringComparison.Ordinal);
                Assert.Contains("title=\"DistroWatch rating: 9.1 / 10 (57 reviews)\"", liveHtml, StringComparison.Ordinal);
                Assert.Contains("aria-label=\"DistroWatch rating: 9.1 / 10 (57 reviews)\"", liveHtml, StringComparison.Ordinal);
            }
        }
        finally
        {
            cache.Remove(DistroWatchRatingService.CacheKey);
        }
    }

    private static string GetAnchorHrefById(string html, string id)
    {
        var anchor = System.Text.RegularExpressions.Regex.Match(
            html,
            $@"<a\b[^>]*\bid=""{System.Text.RegularExpressions.Regex.Escape(id)}""[^>]*>",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.IsTrue(anchor.Success, $"Could not find anchor with id '{id}'.");

        var href = System.Text.RegularExpressions.Regex.Match(
            anchor.Value,
            @"\bhref=""([^""]+)""",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.IsTrue(href.Success, $"Anchor with id '{id}' does not contain an href attribute.");
        return System.Net.WebUtility.HtmlDecode(href.Groups[1].Value);
    }

    private static int CountOccurrences(string value, string pattern)
    {
        var count = 0;
        var offset = 0;
        while ((offset = value.IndexOf(pattern, offset, StringComparison.Ordinal)) >= 0)
        {
            count++;
            offset += pattern.Length;
        }
        return count;
    }
}
