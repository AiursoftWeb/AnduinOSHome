using System.Globalization;
using System.IO.Compression;
using System.Text;
using Aiursoft.AnduinOSHome.Models.HomeViewModels;
using Aiursoft.Scanner.Abstractions;

namespace Aiursoft.AnduinOSHome.Services;

public sealed class PressKitArchiveService : ISingletonDependency
{
    private sealed record PressAssetEntry(string WebRootRelativePath, string ArchivePath, CompressionLevel Compression);

    private static readonly PressAssetEntry[] Assets =
    [
        // Brand marks
        new("logo.svg", "logos/anduinos-logo.svg", CompressionLevel.Optimal),
        new("images/press/anduinos-logo-1024.png", "logos/anduinos-logo-1024.png", CompressionLevel.NoCompression),
        new("apple-touch-icon.png", "logos/anduinos-icon-180.png", CompressionLevel.NoCompression),

        // Unwatermarked screenshots (ordered to match /press gallery)
        new("sc.webp", "screenshots/01-anduinos-desktop.webp", CompressionLevel.NoCompression),
        new("images/press/installer-6grid.webp", "screenshots/02-anduinos-installer-6grid.webp", CompressionLevel.NoCompression),
        new("images/home-suite/control-panel.webp", "screenshots/03-anduinos-control-panel.webp", CompressionLevel.NoCompression),
        new("images/home-suite/driver-center.webp", "screenshots/04-anduinos-driver-center.webp", CompressionLevel.NoCompression),
        new("images/home-suite/snapshots.webp", "screenshots/05-anduinos-snapshots.webp", CompressionLevel.NoCompression),
        new("images/home-suite/virtual-memory.webp", "screenshots/06-anduinos-virtual-memory.webp", CompressionLevel.NoCompression),
        new("images/home-suite/firewall.webp", "screenshots/07-anduinos-firewall.webp", CompressionLevel.NoCompression),
        new("images/home-suite/yubikey.webp", "screenshots/08-anduinos-yubikey.webp", CompressionLevel.NoCompression),
        new("images/home-suite/appearance.webp", "screenshots/09-anduinos-appearance.webp", CompressionLevel.NoCompression),
        new("images/home-suite/torrent-client.webp", "screenshots/10-anduinos-torrent-client.webp", CompressionLevel.NoCompression),
        new("images/pro/pro-desktop-nz.webp", "screenshots/11-anduinos-pro-desktop.webp", CompressionLevel.NoCompression),
        new("images/press/offline-updater-pro.png", "screenshots/12-anduinos-pro-offline-updater.png", CompressionLevel.NoCompression),
        new("images/pro/encryption-preview.png", "screenshots/13-anduinos-pro-encryption.png", CompressionLevel.NoCompression),
        new("images/pro/recovery-preview.png", "screenshots/14-anduinos-pro-recovery.png", CompressionLevel.NoCompression),
        new("images/pro/support-portal-preview.webp", "screenshots/15-anduinos-pro-support-portal.webp", CompressionLevel.NoCompression)
    ];

    private readonly IWebHostEnvironment _environment;
    private readonly Lazy<byte[]> _cachedArchive;

    public PressKitArchiveService(IWebHostEnvironment environment)
    {
        _environment = environment;
        _cachedArchive = new Lazy<byte[]>(BuildArchiveBytes, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public byte[] GetArchiveBytes() => _cachedArchive.Value;

    private byte[] BuildArchiveBytes()
    {
        using var memoryStream = new MemoryStream(capacity: 1_600_000);
        using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var readmeEntry = archive.CreateEntry("README.txt", CompressionLevel.Optimal);
            using (var readmeStream = readmeEntry.Open())
            using (var writer = new StreamWriter(readmeStream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
            {
                writer.Write(BuildReadmeText());
            }

            foreach (var asset in Assets)
            {
                var fileInfo = _environment.WebRootFileProvider.GetFileInfo(asset.WebRootRelativePath);
                if (!fileInfo.Exists)
                {
                    var physicalPath = Path.Combine(_environment.WebRootPath, asset.WebRootRelativePath);
                    if (!File.Exists(physicalPath))
                    {
                        throw new FileNotFoundException($"Press Kit asset not found: {asset.WebRootRelativePath}", physicalPath);
                    }

                    var fallbackEntry = archive.CreateEntry(asset.ArchivePath, asset.Compression);
                    using var dst = fallbackEntry.Open();
                    using var src = File.OpenRead(physicalPath);
                    src.CopyTo(dst);
                    continue;
                }

                var entry = archive.CreateEntry(asset.ArchivePath, asset.Compression);
                using var targetStream = entry.Open();
                using var sourceStream = fileInfo.CreateReadStream();
                sourceStream.CopyTo(targetStream);
            }
        }

        return memoryStream.ToArray();
    }

    private static string BuildReadmeText()
    {
        var lts = VersionData.Resolute;
        var latest = VersionData.Stonking;
        return $"""
                AnduinOS Official Press Kit
                ===========================
                All logos and screenshots in this archive are unwatermarked and free for
                editorial, news, review, and video thumbnail use.

                Spelling: "AnduinOS" (capital A, O, S).
                Operator: AIURSOFT LIMITED (Hong Kong · BR 79541265).
                Independence: Independent project; not affiliated with Microsoft or Canonical.

                Current Releases
                ----------------
                - LTS Release:     AnduinOS {lts.LatestPatch} LTS (Ubuntu {lts.UbuntuBase}, supported through {lts.FormatSupportEndMonth(CultureInfo.InvariantCulture)})
                - Current Release: AnduinOS {latest.LatestPatch} (Ubuntu {latest.UbuntuBase}, supported through {latest.FormatSupportEndMonth(CultureInfo.InvariantCulture)})
                - Architectures:   AMD64 & ARM64 (UEFI · Secure Boot)
                - Pricing:         Free & Open Source (GPLv3); optional AnduinOS 2 Pro is US$29 + applicable taxes (one-time, up to 7 PCs, 1 year official support)

                Brand Colors
                ------------
                - AnduinOS Blue: #357CF4
                - Sky Highlight: #5BAEFD
                - Obsidian Dark: #111621
                - Pro Gold:      #E9CF93

                Short Bio
                ---------
                AnduinOS is an open-source, Ubuntu-based Linux desktop distribution focused on a clean, reliable experience — replacing Snap with Flatpak and shipping built-in system tools, automatic rollback snapshots, and zero built-in telemetry.

                Standard Bio
                ------------
                AnduinOS is an independent, open-source Linux desktop distribution based on Ubuntu LTS and maintained by AIURSOFT LIMITED (Hong Kong). Designed for a clean, familiar desktop experience—especially for users switching from Windows—it replaces Snap with Flatpak, includes native system tools such as Driver Center, Control Panel, and Btrfs rollback snapshots, and ships with zero built-in telemetry. AnduinOS 2 is free under GPLv3, with an optional AnduinOS 2 Pro tier (US$29 + applicable taxes, one-time, up to 7 PCs) adding full-disk encryption, an independent recovery environment, offline updates, and one year of official support.

                Links & Media Contact
                ---------------------
                - Press Kit:      https://www.anduinos.com/press
                - Website:        https://www.anduinos.com/
                - Pro Edition:    https://www.anduinos.com/pro
                - Under the Hood: https://www.anduinos.com/under-the-hood
                - Documentation:  https://docs.anduinos.com
                - Media Contact:  leadership@aiursoft.com
                """;
    }
}
