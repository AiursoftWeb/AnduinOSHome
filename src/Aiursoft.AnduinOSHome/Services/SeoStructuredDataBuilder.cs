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
                "Is AnduinOS free, and is Pro worth buying?",
                "Yes. AnduinOS 2 is free, open-source (GPLv3), and complete—with full security updates, built-in visual tools, pre-update Btrfs snapshots, ongoing maintenance, and community support. Optional AnduinOS 2 Pro is a one-time US$29 purchase plus applicable taxes (no subscription, up to 7 PCs for 2.x). It adds full-disk encryption, an offline recovery environment, offline updates, extra wallpapers, and 1 year of official private ticket support (4 Urgent 24/7 with 25-min target; 25 Standard with 24-hr target). Same free ISO—upgrade anytime without reinstalling (full-disk encryption requires a fresh install)."
            ),
            (
                "What apps and games can I run on AnduinOS?",
                "Built on Ubuntu LTS, AnduinOS runs most Ubuntu software—install browsers, office suites, and dev tools via GNOME Software (Flatpak / Flathub) or APT. Games work via Steam and Proton, with one-click NVIDIA drivers in Driver Center. Some Windows-only apps (like Adobe Creative Cloud) and kernel anti-cheat games aren't natively supported."
            ),
            (
                "Can I try AnduinOS without erasing Windows, or dual-boot?",
                "Yes. Boot from USB to try the full desktop in live mode without touching your PC, or run AnduinOS To Go from an external drive. When you're ready, AnduinOS supports dual-boot alongside Windows and UEFI Secure Boot on supported hardware. Always back up important files first."
            ),
            (
                "What if an update breaks something—will I lose my personal files?",
                "Free AnduinOS 2 automatically takes Btrfs snapshots before major updates and keeps rolling personal-file snapshots, so you can undo bad updates without touching documents. If an update ever stops the desktop from booting, AnduinOS 2 Pro's independent recovery environment rolls your system back without a USB stick—personal files intact."
            ),
            (
                "Does AnduinOS collect my data, show ads, or require an account?",
                "No. Zero ads, zero tracking telemetry, and no forced sign-in. Download and use AnduinOS anonymously—our packaging and scripts are open-source for anyone to audit. You can buy AnduinOS 2 Pro via guest checkout without an account; an AIURSOFT account is only needed to manage licenses or submit support tickets."
            ),
            (
                "How do I get help or contact the AnduinOS team?",
                "For community help, use our docs (https://docs.anduinos.com/), GitHub Discussions (https://github.com/Anduin2017/AnduinOS/discussions), or Discord (https://discord.gg/YGBzvmyBrR). Because AnduinOS is Ubuntu-based, most Ubuntu and APT troubleshooting guides apply here too. Pro owners get 1 year of private ticket support (with log and screenshot uploads) in AnduinOS License Center (https://licenses.anduinos.com/MySupport). For business or press inquiries, email leadership@aiursoft.com."
            ),
            (
                "Who is behind AnduinOS, and is it built to last?",
                "AIURSOFT LIMITED, founded by Anduin, develops and maintains AnduinOS on an Ubuntu LTS foundation with clear lifecycles, reproducible builds, and transparent security. Optional AnduinOS 2 Pro sales fund ongoing engineering, infrastructure, and support—keeping the project sustainable without ads or burnout."
            ),
            (
                "I'm already on AnduinOS 1.x—how do I upgrade to 2.0?",
                "On AnduinOS 1.3.x or 1.4.x, update to 1.3.9 or 1.4.2 first, back up your data, then run do_anduinos_upgrade inside tmux following our migration guide at https://www.anduinos.com/MigrateFrom1x.html."
            )
        ]);

        return
        [
            Serialize(graph),
            Serialize(faq)
        ];
    }

    public static List<string> BuildProScripts(bool previewEnabled = false)
    {
        var proDescription = previewEnabled
            ? "Meet AnduinOS 2 Pro: extra features for the 2.x series and one year of official support for US$29 plus applicable taxes, one-time. Explore the preview and try AnduinOS free today."
            : "Meet AnduinOS 2 Pro: extra features for the 2.x series and one year of official support for US$29 plus applicable taxes, one-time. Try AnduinOS free today.";
        var graph = Obj(
            ("@context", SchemaContext),
            ("@graph", new object[]
            {
                BuildOrganization(),
                Obj(
                    ("@type", "SoftwareApplication"),
                    ("name", "AnduinOS 2 Pro"),
                    ("description", proDescription),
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
                    ("description", "How AnduinOS 2 is engineered underneath: native AMD64 & ARM64, pure Wayland with HDR & VRR, unified GTK/Qt/Firefox themes and four desktop layouts, declarative GTK4 native installer, dual-FS Btrfs rollback & file history, uresourced & Swap Control, preempt=full & layered sysctl.d tuning, graphical Driver Center, automatic Wi-Fi regulatory domain, Edge AI, zero Snap + Flatpak, Windows EXE Runner (415+ rules), declarative Apkg builds, Dracut & Secure Boot with LUKS2, zero first-party OS telemetry, unmodified Firefox .deb distribution with written Mozilla trademark permission, and public OSS.md manifests."),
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

    public static List<string> BuildPressScripts()
    {
        var graph = Obj(
            ("@context", SchemaContext),
            ("@graph", new object[]
            {
                BuildOrganization(),
                Obj(
                    ("@type", "WebPage"),
                    ("name", "AnduinOS Press Kit"),
                    ("description", "Official AnduinOS Press Kit: verified project facts, boilerplate descriptions, vector and PNG logos, high-resolution screenshots, and reviewer resources."),
                    ("url", $"{PublicBaseUrl}/press"),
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
                    ("Press Kit", $"{PublicBaseUrl}/press")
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
                "https://x.com/anduin17",
                "https://www.linkedin.com/company/aiursoft-limited/",
                "https://reddit.com/r/AnduinOS/",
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
