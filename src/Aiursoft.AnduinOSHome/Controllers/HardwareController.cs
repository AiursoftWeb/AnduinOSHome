using Aiursoft.AnduinOSHome.Configuration;
using Aiursoft.AnduinOSHome.Entities;
using Aiursoft.AnduinOSHome.Models.HardwareViewModels;
using Aiursoft.AnduinOSHome.Models.HomeViewModels;
using Aiursoft.AnduinOSHome.Services;
using Aiursoft.AnduinOSHome.Services.FileStorage;
using Aiursoft.UiStack.Layout;
using Aiursoft.WebTools.Attributes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Aiursoft.AnduinOSHome.Controllers;

[LimitPerMin]
public class HardwareController(AnduinOSHomeDbContext db, HardwareCatalog catalog, StorageService storage) : Controller
{
    public async Task<IActionResult> Index(int page = 1, string? search = null, HardwareDeviceType? deviceType = null,
        string? architecture = null, bool teamOnly = false)
    {
        if (!ModelState.IsValid || page < 1 || page > 100000 || search?.Length > 100 ||
            architecture?.Length > 30 || (deviceType.HasValue && !Enum.IsDefined(deviceType.Value)))
            return BadRequest();
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        architecture = string.IsNullOrWhiteSpace(architecture) ? null : architecture.Trim();
        var items = await catalog.PublishedAsync(page: page, search: search, deviceType: deviceType,
            architecture: architecture, teamOnly: teamOnly);
        return this.SimpleView(new HardwareIndexModel
        {
            Items = items.Take(24).ToList(), Page = page, HasNextPage = items.Count > 24,
            Search = search, DeviceType = deviceType, Architecture = architecture, TeamOnly = teamOnly,
            Architectures = await catalog.PublishedArchitecturesAsync(),
            Seo = new UiStackSeoViewModel
            {
                JsonLdScripts = SeoStructuredDataBuilder.BuildHardwareIndexScripts()
            }
        });
    }

    [HttpGet("/hardware/{slug}")]
    public async Task<IActionResult> Details(
        string slug,
        [FromServices] IOptions<ReleaseArtifactsOptions> releaseArtifacts)
    {
        var device = await db.Set<Hardware>().AsNoTracking().Include(x => x.Translations)
            .SingleOrDefaultAsync(x => x.Slug == slug && x.Publication == HardwarePublication.Published);
        if (device == null)
        {
            return NotFound();
        }

        var text = HardwareCatalog.TextFor(device);
        var productImageUrl = string.IsNullOrWhiteSpace(device.ProductImagePath)
            ? null
            : storage.RelativePathToInternetUrl(device.ProductImagePath);

        var model = new HardwareDetailsModel
        {
            Device = device,
            Text = text,
            Seo = new UiStackSeoViewModel
            {
                JsonLdScripts = SeoStructuredDataBuilder.BuildHardwareDetailsScripts(device, text, productImageUrl)
            }
        };

        if (model.DownloadArchitectureKey is { } archKey &&
            releaseArtifacts.Value.Versions.TryGetValue(VersionData.Resolute.LatestPatch, out var resoluteArtifacts) &&
            resoluteArtifacts.TryGetValue(archKey, out var artifact))
        {
            model.DownloadIsoSize = artifact.IsoSize;
        }

        return this.SimpleView(model);
    }
}
