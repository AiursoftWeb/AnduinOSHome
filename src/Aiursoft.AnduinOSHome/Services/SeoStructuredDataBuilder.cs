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
                "Yes—AnduinOS 2 is free, open-source (GPLv3), and complete on its own. Without buying Pro, you still get the full desktop, all built-in visual tools, full security updates, automatic pre-update Btrfs snapshots, ongoing maintenance, and community support. AnduinOS 2 Pro is an optional one-time purchase of US$29 plus applicable taxes (not a subscription, covering the 2.x series on up to 7 active PCs). It adds full-disk encryption, an independent offline recovery environment when the desktop won't boot, offline update packages, extra wallpapers, and one year of official private ticket support (up to 4 Urgent 24/7 tickets with a 25-minute initial response target and 25 Standard tickets with a 24-hour target). Both editions share the same free ISO, so you can start free and upgrade anytime without reinstalling."
            ),
            (
                "What apps and games can I run on AnduinOS?",
                "AnduinOS is built on Ubuntu LTS, so most Linux software that runs on Ubuntu works right away. You can install everyday browsers, office suites, and developer tools from the Software Center (Flatpak / Flathub) or standard APT packages. Gaming is supported through Steam and Proton, and NVIDIA graphics drivers can be installed in one click from Driver Center. Note that some Windows-exclusive apps (such as Adobe Creative Cloud) and games that rely on kernel-level anti-cheat are not natively supported on Linux."
            ),
            (
                "Can I try AnduinOS without erasing Windows, or dual-boot?",
                "Yes. Booting from a USB drive lets you test-drive the full desktop in live mode without changing a single file on your PC. You can also install AnduinOS To Go onto an external drive and carry your system anywhere. When you are ready to install, AnduinOS supports installing alongside Windows for dual-boot as well as UEFI Secure Boot on supported hardware. As with any OS installation, back up important files first."
            ),
            (
                "What if an update breaks something—will I lose my personal files?",
                "Free AnduinOS 2 automatically takes Btrfs snapshots before major updates and keeps rolling snapshots of your personal files—so if an update or driver ever causes trouble, you can undo it without touching your documents. If a broken update ever prevents your desktop from starting at all, AnduinOS 2 Pro adds an independent recovery environment that lets you roll back without needing a USB stick, while keeping your personal files intact."
            ),
            (
                "Does AnduinOS collect my data, show ads, or require an account?",
                "No. AnduinOS has zero ads, zero tracking telemetry, and no forced account sign-in. You can download the ISO and use AnduinOS every day completely anonymously, and our packaging and scripts are open-source for anyone to audit. An AIURSOFT account is only needed if you choose to buy or manage an AnduinOS 2 Pro license or submit private official support tickets."
            ),
            (
                "How do I get help or contact the AnduinOS team?",
                "For free and community help, start with the official documentation at https://docs.anduinos.com/, GitHub Discussions at https://github.com/Anduin2017/AnduinOS/discussions, or our Discord server at https://discord.gg/YGBzvmyBrR. Because AnduinOS is Ubuntu-based, most general Ubuntu and APT troubleshooting guides apply here as well. AnduinOS 2 Pro owners get one year of private official ticket support through the Licensing Center at https://licenses.anduinos.com/MySupport, where you can privately attach diagnostic logs and screenshots. For business, press, or partnership inquiries, email leadership@aiursoft.com."
            ),
            (
                "Who is behind AnduinOS, and is it built to last?",
                "AnduinOS is developed and maintained by AIURSOFT LIMITED, founded by Anduin. It is built on an Ubuntu LTS foundation with clear release lifecycles, reproducible builds, and transparent security practices. Optional AnduinOS 2 Pro purchases fund ongoing engineering, infrastructure, and official support—giving the project a sustainable business model instead of relying on ads or burnout."
            ),
            (
                "I'm already on AnduinOS 1.x—how do I upgrade to 2.0?",
                "If you are running AnduinOS 1.3.x or 1.4.x, update to the latest 1.3.9 or 1.4.2 release first, back up your important data, and then run do_anduinos_upgrade inside tmux as described in our step-by-step migration guide at https://www.anduinos.com/MigrateFrom1x.html."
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
