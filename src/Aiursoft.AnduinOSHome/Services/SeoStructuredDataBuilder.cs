using System.Globalization;
using System.Text.Json;
using Aiursoft.AnduinOSHome.Configuration;
using Aiursoft.AnduinOSHome.Entities;
using Aiursoft.AnduinOSHome.Models.HomeViewModels;

namespace Aiursoft.AnduinOSHome.Services;

public static class SeoStructuredDataBuilder
{
    public const string PublicBaseUrl = "https://www.anduinos.com";
    public const string OrganizationId = $"{PublicBaseUrl}/#organization";
    public const string WebsiteId = $"{PublicBaseUrl}/#website";
    public const string SoftwareId = $"{PublicBaseUrl}/#software";

    private const string SchemaContext = "https://schema.org";
    private const string ScreenshotUrl = $"{PublicBaseUrl}/sc.webp";
    private const string LogoUrl = $"{PublicBaseUrl}/favicon-96x96.png";
    private const string GplV3LicenseUrl = "https://www.gnu.org/licenses/gpl-3.0.html";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = false
    };

    public static List<string> BuildHomeScripts(IReadOnlyDictionary<string, ReleaseArtifact> resoluteArtifacts)
    {
        resoluteArtifacts.TryGetValue("amd64", out var amd64);

        var graph = Obj(
            ("@context", SchemaContext),
            ("@graph", new object[]
            {
                BuildOrganization(),
                Obj(
                    ("@type", "WebSite"),
                    ("@id", WebsiteId),
                    ("name", "AnduinOS"),
                    ("url", $"{PublicBaseUrl}/"),
                    ("publisher", IdRef(OrganizationId))),
                Obj(
                    ("@type", "SoftwareApplication"),
                    ("@id", SoftwareId),
                    ("name", "AnduinOS"),
                    ("alternateName", $"AnduinOS {VersionData.Resolute.Version} ({VersionData.Resolute.Codename})"),
                    ("description", "AnduinOS is a custom Ubuntu-based Linux distribution that offers a familiar and easy-to-use experience for anyone moving to Linux — open-source, clean, and ready out of the box."),
                    ("url", $"{PublicBaseUrl}/"),
                    ("downloadUrl", amd64?.IsoUrl),
                    ("fileSize", amd64?.IsoSize),
                    ("softwareVersion", VersionData.Resolute.LatestPatch),
                    ("datePublished", VersionData.Resolute.Released.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                    ("releaseNotes", $"{PublicBaseUrl}/HistoryBuilds.html"),
                    ("applicationCategory", "OperatingSystem"),
                    ("operatingSystem", "Linux (x86_64, ARM64)"),
                    ("processorRequirements", "x86_64 (AMD64), ARM64"),
                    ("softwareRequirements", $"Ubuntu {VersionData.Resolute.UbuntuBase} LTS base, Linux Kernel {VersionData.Resolute.Kernel}, GNOME {VersionData.Resolute.Gnome}"),
                    ("license", GplV3LicenseUrl),
                    ("isAccessibleForFree", true),
                    ("image", ScreenshotUrl),
                    ("screenshot", ScreenshotUrl),
                    ("author", IdRef(OrganizationId)),
                    ("publisher", IdRef(OrganizationId)),
                    ("offers", Obj(
                        ("@type", "Offer"),
                        ("price", "0"),
                        ("priceCurrency", "USD"),
                        ("availability", "https://schema.org/InStock"),
                        ("url", $"{PublicBaseUrl}/#download-links"))))
            }));

        var faq = BuildFaqPage(
        [
            (
                "Is it free to use AnduinOS?",
                "Yes, AnduinOS is free to use. Our code is licensed under GPLv3 unless otherwise stated. Third-party components retain their respective licenses, which govern their use, modification, and redistribution. It's free and will always be free."
            ),
            (
                "What kind of applications can I run on AnduinOS?",
                "AnduinOS is based on Ubuntu's package base. Most software that runs on Ubuntu also runs on AnduinOS. You can run a variety of applications, including Linux apps, web apps, and Windows apps via Wine. AnduinOS uses Flatpak (Flathub) for graphical apps alongside standard APT packages, so you can install software through the Software Center or familiar apt commands."
            ),
            (
                "How can I search for solutions to problems?",
                "Start with the official AnduinOS documentation and GitHub Discussions for AnduinOS-specific features. Because AnduinOS is Ubuntu-based, most general Linux and APT troubleshooting guides for Ubuntu apply here as well."
            ),
            (
                "Is there any support included?",
                "Community support is available via GitHub Discussions. Visit https://github.com/Anduin2017/AnduinOS/discussions to ask questions or share feedback."
            ),
            (
                "Who is behind AnduinOS?",
                "AnduinOS is developed and maintained by AIURSOFT LIMITED, founded by Anduin."
            ),
            (
                "How can I contact the AnduinOS team?",
                "Please contact us by email at leadership@aiursoft.com for any questions, or join our Discord channel at https://discord.gg/YGBzvmyBrR for community support."
            )
        ]);

        return
        [
            Serialize(graph),
            Serialize(faq)
        ];
    }

    public static List<string> BuildProScripts()
    {
        var graph = Obj(
            ("@context", SchemaContext),
            ("@graph", new object[]
            {
                BuildOrganization(),
                Obj(
                    ("@type", "SoftwareApplication"),
                    ("name", "AnduinOS 2 Pro"),
                    ("description", "Meet AnduinOS 2 Pro: extra features for the 2.x series and one year of official support for US$29 plus applicable taxes, one-time. Explore the preview and try AnduinOS free today."),
                    ("url", $"{PublicBaseUrl}/pro"),
                    ("softwareVersion", VersionData.Resolute.LatestPatch),
                    ("applicationCategory", "OperatingSystem"),
                    ("operatingSystem", "Linux (x86_64, ARM64)"),
                    ("image", ScreenshotUrl),
                    ("screenshot", ScreenshotUrl),
                    ("author", IdRef(OrganizationId)),
                    ("publisher", IdRef(OrganizationId)),
                    ("offers", Obj(
                        ("@type", "Offer"),
                        ("price", "29"),
                        ("priceCurrency", "USD"),
                        ("url", $"{PublicBaseUrl}/pro")))),
                BuildBreadcrumbList(
                [
                    ("Home", $"{PublicBaseUrl}/"),
                    ("AnduinOS 2 Pro", $"{PublicBaseUrl}/pro")
                ])
            }));

        var faq = BuildFaqPage(
        [
            (
                "Why is disk protection a Pro feature?",
                "Full-disk encryption is primarily needed in professional and IT environments where a powered-off laptop or drive might be physically lost or stolen — much like BitLocker is a Windows Pro feature rather than part of Windows Home. For everyday home and personal use, free AnduinOS already includes full security updates and built-in system protection. Disk encryption is an extra layer of physical storage protection — not a requirement for day-to-day safety — and offering it in Pro funds the extra engineering and testing required to keep encrypted boot and recovery reliable."
            ),
            (
                "Is Pro a subscription?",
                "No. AnduinOS 2 Pro is a one-time payment of US$29 plus applicable taxes calculated at checkout by Paddle. It covers the AnduinOS 2.x release series (such as 2.0, 2.1, and subsequent 2.x updates) with permanent offline local Pro features, continued access to official offline update packages throughout the official support lifecycle of the corresponding AnduinOS 2.x LTS release, and one year of official support. Purchasing again under the same AIURSOFT account automatically extends your official support period by one additional year. Future major release generations (such as AnduinOS 3 Pro) may be sold separately."
            ),
            (
                "Do I need a different download?",
                "No. AnduinOS 2 and AnduinOS 2 Pro use the same free ISO. Download without paying or signing in, then choose your edition during installation. Built-in apps and standard updates work without Pro activation."
            ),
            (
                "What does official support cover?",
                "Official support covers installing, activating, updating, and using official, unmodified AnduinOS for one individual user on up to seven active devices under one AIURSOFT account for one year (manageable at licenses.anduinos.com/MyLicenses). Submit tickets through our official support portal at licenses.anduinos.com (follow-up may also take place by email or Discord). Each active support year includes up to 4 Urgent tickets (24/7 coverage, 25-minute initial response target) and 25 Standard tickets (24-hour initial response target). Support does not guarantee issue resolution, new features, or third-party software or security outside official AnduinOS packaging."
            ),
            (
                "How do refunds work?",
                "For website purchases completed through Paddle, refunds and cancellations are handled under Paddle's Refund Policy, Paddle's Buyer Terms, and applicable consumer law. Revoking Pro entitlements after a refund will never lock you out of your locally encrypted files."
            )
        ]);

        return
        [
            Serialize(graph),
            Serialize(faq)
        ];
    }

    public static List<string> BuildTrustScripts()
    {
        var graph = Obj(
            ("@context", SchemaContext),
            ("@graph", new object[]
            {
                BuildOrganization(),
                Obj(
                    ("@type", "AboutPage"),
                    ("name", "How AnduinOS is built and verified"),
                    ("description", "How AnduinOS is built and verified: public GitHub repositories, zero built-in OS telemetry, SHA-256 and signed APT verification, Ubuntu differences, and mirror architecture."),
                    ("url", $"{PublicBaseUrl}/trust"),
                    ("mainEntity", IdRef(OrganizationId)),
                    ("about", Obj(
                        ("@type", "SoftwareApplication"),
                        ("@id", SoftwareId),
                        ("name", "AnduinOS"),
                        ("url", $"{PublicBaseUrl}/"),
                        ("softwareVersion", VersionData.Resolute.LatestPatch)))),
                BuildBreadcrumbList(
                [
                    ("Home", $"{PublicBaseUrl}/"),
                    ("Security & Transparency", $"{PublicBaseUrl}/trust")
                ])
            }));

        return [Serialize(graph)];
    }

    public static List<string> BuildUnderTheHoodScripts()
    {
        var graph = Obj(
            ("@context", SchemaContext),
            ("@graph", new object[]
            {
                BuildOrganization(),
                Obj(
                    ("@type", "TechArticle"),
                    ("headline", "Under the Hood — Engineering Transparency in AnduinOS 2"),
                    ("description", "How AnduinOS 2 is engineered underneath: ground-up GTK4 native installer, zero Snap, Dracut live boot, desktop responsiveness protection, Secure Boot & LUKS2 architecture, zero first-party OS telemetry, Mozilla-reviewed Firefox packaging, and public OSS.md package manifests."),
                    ("url", $"{PublicBaseUrl}/under-the-hood"),
                    ("image", $"{PublicBaseUrl}/images/showcase/installer-welcome.png"),
                    ("author", IdRef(OrganizationId)),
                    ("publisher", IdRef(OrganizationId)),
                    ("about", Obj(
                        ("@type", "SoftwareApplication"),
                        ("@id", SoftwareId),
                        ("name", "AnduinOS"),
                        ("url", $"{PublicBaseUrl}/"),
                        ("softwareVersion", VersionData.Resolute.LatestPatch)))),
                BuildBreadcrumbList(
                [
                    ("Home", $"{PublicBaseUrl}/"),
                    ("Under the Hood", $"{PublicBaseUrl}/under-the-hood")
                ])
            }));

        return [Serialize(graph)];
    }

    public static List<string> BuildRecoveryScripts()
    {
        var graph = Obj(
            ("@context", SchemaContext),
            ("@graph", new object[]
            {
                BuildOrganization(),
                Obj(
                    ("@type", "WebPage"),
                    ("name", "Safe Rollback & Recovery in AnduinOS 2"),
                    ("description", "Safe rollback and system integrity in AnduinOS 2: automatic Btrfs snapshots before updates, separate @root and @home subvolumes, pinned New OS factory reset, online Btrfs scrub self-healing, and AnduinOS 2 Pro's independent signed Recovery Environment."),
                    ("url", $"{PublicBaseUrl}/recovery"),
                    ("image", $"{PublicBaseUrl}/images/pro/recovery-preview.png"),
                    ("about", Obj(
                        ("@type", "SoftwareApplication"),
                        ("@id", SoftwareId),
                        ("name", "AnduinOS"),
                        ("url", $"{PublicBaseUrl}/"),
                        ("softwareVersion", VersionData.Resolute.LatestPatch)))),
                BuildBreadcrumbList(
                [
                    ("Home", $"{PublicBaseUrl}/"),
                    ("Safe Rollback & Recovery", $"{PublicBaseUrl}/recovery")
                ])
            }));

        var faq = BuildFaqPage(
        [
            (
                "Will rolling back a system update delete my personal files?",
                "No. AnduinOS 2 separates your operating system (@root) from your personal files (@home). Rolling back a system snapshot or triggering a New OS factory reset restores OS files while leaving your documents, photos, and desktop untouched."
            ),
            (
                "Do I need AnduinOS 2 Pro to get Btrfs snapshots and factory reset?",
                "No. Free AnduinOS 2 already includes Btrfs @root/@home separation, Snapshot Manager, automatic pre-update and scheduled snapshots, New OS factory reset, online Btrfs integrity scrub, and S.M.A.R.T. Disk Health. AnduinOS 2 Pro adds the independent boot-time Recovery Environment, LUKS2 full-disk encryption, offline update packages, and one year of official support."
            ),
            (
                "What happens if a bad driver or update stops my computer from booting at all?",
                "With AnduinOS 2 Pro, you can select the signed independent Recovery Environment straight from GRUB. Because it boots its own minimal kernel and LVGL graphical interface from a dedicated AOS_RECOVERY partition, you can roll back to a working snapshot without needing the main desktop or a USB stick."
            ),
            (
                "Will automatic snapshots fill up my SSD?",
                "Btrfs snapshots are copy-on-write—they only store blocks that actually change. Snapshot Manager organizes scheduled snapshots into time buckets for automatic retention cleanup and enforces a configurable 40 GiB free-space floor that skips new scheduled snapshots when space is low, while keeping your pinned snapshots safe."
            ),
            (
                "Does Btrfs snapshot protection mean I no longer need external backups?",
                "No. Snapshots protect against failed updates, configuration mistakes, and accidental edits, and Btrfs scrub helps detect media corruption—but snapshots still reside on the same drive. Always keep independent off-device backups for irreplaceable files."
            )
        ]);

        return
        [
            Serialize(graph),
            Serialize(faq)
        ];
    }

    public static List<string> BuildCompareScripts()
    {
        var graph = Obj(
            ("@context", SchemaContext),
            ("@graph", new object[]
            {
                Obj(
                    ("@type", "WebPage"),
                    ("name", "Compare AnduinOS"),
                    ("description", "Compare AnduinOS vs Zorin OS, Linux Mint, and Ubuntu side by side across Windows-like desktop UX, Flatpak without Snap, Btrfs snapshots, Wayland, and architecture choices."),
                    ("url", $"{PublicBaseUrl}/Compare.html"),
                    ("about", Obj(
                        ("@type", "SoftwareApplication"),
                        ("@id", SoftwareId),
                        ("name", "AnduinOS"),
                        ("url", $"{PublicBaseUrl}/"),
                        ("softwareVersion", VersionData.Resolute.LatestPatch)))),
                BuildBreadcrumbList(
                [
                    ("Home", $"{PublicBaseUrl}/"),
                    ("Compare AnduinOS", $"{PublicBaseUrl}/Compare.html")
                ])
            }));

        return [Serialize(graph)];
    }

    public static List<string> BuildContainerScripts()
    {
        var graph = Obj(
            ("@context", SchemaContext),
            ("@graph", new object[]
            {
                BuildOrganization(),
                Obj(
                    ("@type", "SoftwareApplication"),
                    ("name", "AnduinOS Container"),
                    ("description", "AnduinOS Container: a single-layer, Ubuntu-compatible multi-arch (amd64/arm64) Docker base image preloaded with 174 essential developer, networking, and TLS tools."),
                    ("url", $"{PublicBaseUrl}/Container.html"),
                    ("applicationCategory", "DeveloperApplication"),
                    ("operatingSystem", "Linux (x86_64, ARM64)"),
                    ("license", GplV3LicenseUrl),
                    ("isAccessibleForFree", true),
                    ("author", IdRef(OrganizationId)),
                    ("publisher", IdRef(OrganizationId)),
                    ("offers", Obj(
                        ("@type", "Offer"),
                        ("price", "0"),
                        ("priceCurrency", "USD"),
                        ("availability", "https://schema.org/InStock"),
                        ("url", $"{PublicBaseUrl}/Container.html")))),
                BuildBreadcrumbList(
                [
                    ("Home", $"{PublicBaseUrl}/"),
                    ("AnduinOS Container", $"{PublicBaseUrl}/Container.html")
                ])
            }));

        return [Serialize(graph)];
    }

    public static List<string> BuildMigrateFrom1xScripts()
    {
        var graph = Obj(
            ("@context", SchemaContext),
            ("@graph", new object[]
            {
                BuildOrganization(),
                Obj(
                    ("@type", "TechArticle"),
                    ("headline", $"Migrate from AnduinOS 1.x to AnduinOS {VersionData.Resolute.Version} LTS"),
                    ("description", $"Step-by-step guide to upgrade from AnduinOS 1.3.x or 1.4.x to AnduinOS {VersionData.Resolute.Version} LTS ({VersionData.Resolute.Codename}) with do_anduinos_upgrade."),
                    ("url", $"{PublicBaseUrl}/MigrateFrom1x.html"),
                    ("author", IdRef(OrganizationId)),
                    ("publisher", IdRef(OrganizationId)),
                    ("about", Obj(
                        ("@type", "SoftwareApplication"),
                        ("@id", SoftwareId),
                        ("name", "AnduinOS"),
                        ("softwareVersion", VersionData.Resolute.LatestPatch)))),
                BuildBreadcrumbList(
                [
                    ("Home", $"{PublicBaseUrl}/"),
                    ("Migrate from AnduinOS 1.x", $"{PublicBaseUrl}/MigrateFrom1x.html")
                ])
            }));

        return [Serialize(graph)];
    }

    public static List<string> BuildHistoryBuildsScripts()
    {
        var graph = Obj(
            ("@context", SchemaContext),
            ("@graph", new object[]
            {
                Obj(
                    ("@type", "WebPage"),
                    ("name", "Historical Builds"),
                    ("description", "Browse all AnduinOS release versions, Ubuntu base mappings, support lifecycles, and archived ISO/Torrent/SHA-256 downloads."),
                    ("url", $"{PublicBaseUrl}/HistoryBuilds.html"),
                    ("about", Obj(
                        ("@type", "SoftwareApplication"),
                        ("@id", SoftwareId),
                        ("name", "AnduinOS"),
                        ("softwareVersion", VersionData.Resolute.LatestPatch)))),
                BuildBreadcrumbList(
                [
                    ("Home", $"{PublicBaseUrl}/"),
                    ("Historical Builds", $"{PublicBaseUrl}/HistoryBuilds.html")
                ])
            }));

        return [Serialize(graph)];
    }

    public static List<string> BuildHardwareIndexScripts()
    {
        var graph = Obj(
            ("@context", SchemaContext),
            ("@graph", new object[]
            {
                Obj(
                    ("@type", "CollectionPage"),
                    ("name", "Recommended hardware"),
                    ("description", "Explore laptops, desktops, and ARM64/x86_64 devices tested with AnduinOS, complete with real installation notes and compatibility reports."),
                    ("url", $"{PublicBaseUrl}/Hardware")),
                BuildBreadcrumbList(
                [
                    ("Home", $"{PublicBaseUrl}/"),
                    ("Recommended hardware", $"{PublicBaseUrl}/Hardware")
                ])
            }));

        return [Serialize(graph)];
    }

    public static List<string> BuildHardwareDetailsScripts(Hardware device, HardwareTranslation text, string? productImageUrl)
    {
        var deviceName = $"{device.Brand} {device.Model}".Trim();
        var canonicalUrl = $"{PublicBaseUrl}/hardware/{Uri.EscapeDataString(device.Slug)}";
        var absoluteImageUrl = ToAbsolutePublicUrl(productImageUrl);
        var modifiedDate = device.VerifiedAt ?? device.UpdatedAt;

        var graph = Obj(
            ("@context", SchemaContext),
            ("@graph", new object[]
            {
                BuildOrganization(),
                Obj(
                    ("@type", "TechArticle"),
                    ("headline", $"{deviceName} — AnduinOS Hardware Compatibility"),
                    ("description", text.Description),
                    ("url", canonicalUrl),
                    ("image", absoluteImageUrl),
                    ("datePublished", device.CreatedAt > DateTime.MinValue
                        ? device.CreatedAt.ToUniversalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                        : null),
                    ("dateModified", modifiedDate > DateTime.MinValue
                        ? modifiedDate.ToUniversalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                        : null),
                    ("author", IdRef(OrganizationId)),
                    ("publisher", IdRef(OrganizationId)),
                    ("about", Obj(
                        ("@type", "Product"),
                        ("name", deviceName),
                        ("brand", Obj(
                            ("@type", "Brand"),
                            ("name", device.Brand))),
                        ("sku", device.Sku),
                        ("url", device.ProductUrl),
                        ("image", absoluteImageUrl),
                        ("description", text.Description)))),
                BuildBreadcrumbList(
                [
                    ("Home", $"{PublicBaseUrl}/"),
                    ("Recommended hardware", $"{PublicBaseUrl}/Hardware"),
                    (deviceName, canonicalUrl)
                ])
            }));

        return [Serialize(graph)];
    }

    private static Dictionary<string, object> BuildOrganization()
    {
        return Obj(
            ("@type", "Organization"),
            ("@id", OrganizationId),
            ("name", "AIURSOFT LIMITED"),
            ("alternateName", "Aiursoft"),
            ("url", "https://www.aiursoft.com"),
            ("logo", Obj(
                ("@type", "ImageObject"),
                ("url", LogoUrl),
                ("width", 96),
                ("height", 96))),
            ("email", "mailto:leadership@aiursoft.com"),
            ("sameAs", new[]
            {
                "https://github.com/AiursoftWeb/AnduinOS-2",
                "https://github.com/AiursoftWeb/AnduinOSHome",
                "https://discord.gg/YGBzvmyBrR",
                "https://news.aiursoft.com"
            }));
    }

    private static Dictionary<string, object> BuildFaqPage(IReadOnlyList<(string Question, string Answer)> items)
    {
        var mainEntity = items.Select(item => Obj(
            ("@type", "Question"),
            ("name", item.Question),
            ("acceptedAnswer", Obj(
                ("@type", "Answer"),
                ("text", item.Answer))))).ToArray();

        return Obj(
            ("@context", SchemaContext),
            ("@type", "FAQPage"),
            ("mainEntity", mainEntity));
    }

    private static Dictionary<string, object> BuildBreadcrumbList(IReadOnlyList<(string Name, string ItemUrl)> items)
    {
        var itemListElements = items.Select((item, index) => Obj(
            ("@type", "ListItem"),
            ("position", index + 1),
            ("name", item.Name),
            ("item", item.ItemUrl))).ToArray();

        return Obj(
            ("@type", "BreadcrumbList"),
            ("itemListElement", itemListElements));
    }

    private static Dictionary<string, object> IdRef(string id)
    {
        return Obj(("@id", id));
    }

    private static string? ToAbsolutePublicUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        if (Uri.TryCreate(url, UriKind.Absolute, out var absolute) &&
            (absolute.Scheme == Uri.UriSchemeHttps || absolute.Scheme == Uri.UriSchemeHttp))
        {
            return absolute.AbsoluteUri;
        }

        return url.StartsWith('/') ? $"{PublicBaseUrl}{url}" : $"{PublicBaseUrl}/{url}";
    }

    private static Dictionary<string, object> Obj(params (string Key, object? Value)[] entries)
    {
        var result = new Dictionary<string, object>(entries.Length, StringComparer.Ordinal);
        foreach (var (key, value) in entries)
        {
            if (value is null)
            {
                continue;
            }

            if (value is string s && string.IsNullOrWhiteSpace(s))
            {
                continue;
            }

            result[key] = value;
        }

        return result;
    }

    private static string Serialize(Dictionary<string, object> payload)
    {
        return JsonSerializer.Serialize(payload, SerializerOptions);
    }
}
