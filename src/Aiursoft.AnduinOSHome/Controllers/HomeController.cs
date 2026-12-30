using Aiursoft.AnduinOSHome.Configuration;
using Aiursoft.AnduinOSHome.Models.HomeViewModels;
using Aiursoft.AnduinOSHome.Services;
using Aiursoft.UiStack.Layout;
using Aiursoft.WebTools.Attributes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Aiursoft.AnduinOSHome.Controllers;

[LimitPerMin]
public class HomeController : Controller
{
    private const string TorrentSuffix = "-torrent";
    private const string LegacyFastTrackChannel = "fast-track";
    private readonly ReleaseArtifactsOptions _releaseArtifacts;
    private readonly ProPreviewOptions _proPreview;
    private readonly DistroWatchRatingService _distroWatchRating;

    public HomeController(
        IOptions<ReleaseArtifactsOptions> releaseArtifacts,
        IOptions<ProPreviewOptions> proPreview,
        DistroWatchRatingService distroWatchRating)
    {
        _releaseArtifacts = releaseArtifacts.Value;
        _proPreview = proPreview.Value;
        _distroWatchRating = distroWatchRating;
    }

    public IActionResult Index()
    {
        var resoluteArtifacts = _releaseArtifacts.Versions[VersionData.Resolute.LatestPatch];
        return this.SimpleView(new IndexViewModel
        {
            ResoluteArtifacts = resoluteArtifacts,
            StonkingArtifacts = _releaseArtifacts.Versions[VersionData.Stonking.LatestPatch],
            PreviewEnabled = _proPreview.Enabled,
            PreviewActivationCode = _proPreview.ActivationCode,
            PreviewDurationDays = _proPreview.DurationDays,
            PreviewEndsOn = _proPreview.ParsedEndsOn,
            DistroWatchRating = _distroWatchRating.GetCachedRating(),
            Seo = new UiStackSeoViewModel
            {
                JsonLdScripts = SeoStructuredDataBuilder.BuildHomeScripts(resoluteArtifacts)
            }
        });
    }

    [Route("/compare")]
    public IActionResult CompareRedirect()
    {
        return RedirectPermanent("/Compare.html");
    }

    [Route("/Compare.html")]
    public IActionResult Compare()
    {
        return this.SimpleView(new CompareViewModel
        {
            Seo = new UiStackSeoViewModel
            {
                JsonLdScripts = SeoStructuredDataBuilder.BuildCompareScripts()
            }
        });
    }

    [Route("/pro")]
    public IActionResult Pro()
    {
        return this.SimpleView(new ProViewModel
        {
            PreviewEnabled = _proPreview.Enabled,
            PreviewActivationCode = _proPreview.ActivationCode,
            PreviewDurationDays = _proPreview.DurationDays,
            PreviewEndsOn = _proPreview.ParsedEndsOn,
            PreviewFeedbackUrl = _proPreview.FeedbackUrl,
            BuyUrl = _proPreview.BuyUrl,
            Seo = new UiStackSeoViewModel
            {
                JsonLdScripts = SeoStructuredDataBuilder.BuildProScripts(_proPreview.Enabled)
            }
        });
    }

    [Route("/trust")]
    public IActionResult Trust()
    {
        return this.SimpleView(new TrustViewModel
        {
            Seo = new UiStackSeoViewModel
            {
                JsonLdScripts = SeoStructuredDataBuilder.BuildTrustScripts()
            }
        });
    }

    [Route("/under-the-hood")]
    public IActionResult UnderTheHood()
    {
        return this.SimpleView(new UnderTheHoodViewModel
        {
            Seo = new UiStackSeoViewModel
            {
                JsonLdScripts = SeoStructuredDataBuilder.BuildUnderTheHoodScripts()
            }
        });
    }

    [Route("/press")]
    public IActionResult Press()
    {
        return this.SimpleView(new PressViewModel
        {
            ResoluteArtifacts = _releaseArtifacts.Versions[VersionData.Resolute.LatestPatch],
            StonkingArtifacts = _releaseArtifacts.Versions[VersionData.Stonking.LatestPatch],
            PreviewEnabled = _proPreview.Enabled,
            PreviewActivationCode = _proPreview.ActivationCode,
            PreviewDurationDays = _proPreview.DurationDays,
            PreviewEndsOn = _proPreview.ParsedEndsOn,
            PreviewFeedbackUrl = _proPreview.FeedbackUrl,
            DistroWatchRating = _distroWatchRating.GetCachedRating(),
            Seo = new UiStackSeoViewModel
            {
                JsonLdScripts = SeoStructuredDataBuilder.BuildPressScripts()
            }
        });
    }

    [Route("/press.html")]
    public IActionResult PressRedirect() => RedirectPermanent("/press");

    [Route("/privacy.html")]
    public IActionResult Privacy()
    {
        return this.SimpleView(new PrivacyViewModel());
    }

    [Route("/privacy")]
    public IActionResult PrivacyRedirect() => RedirectPermanent("/privacy.html");

    [Route("/terms.html")]
    public IActionResult Terms()
    {
        return this.SimpleView(new TermsViewModel());
    }

    [Route("/terms")]
    public IActionResult TermsRedirect() => RedirectPermanent("/terms.html");

    [Route("/refund.html")]
    public IActionResult Refund()
    {
        return this.SimpleView(new RefundViewModel());
    }

    [Route("/refund")]
    public IActionResult RefundRedirect() => RedirectPermanent("/refund.html");

    [Route("/thankyou")]
    public IActionResult ThankYouRedirect() => RedirectPermanent("/thankyou.html");

    [HttpGet("/download")]
    public IActionResult DownloadRedirect() => Redirect("/#download-links");

    [Route("/thankyou.html")]
    public IActionResult ThankYou([FromQuery] string? download, [FromQuery] string? version, [FromQuery] string? channel)
    {
        if (string.IsNullOrWhiteSpace(download) &&
            string.IsNullOrWhiteSpace(version) &&
            string.IsNullOrWhiteSpace(channel))
        {
            var fallbackArtifact = _releaseArtifacts.Versions[VersionData.Resolute.LatestPatch]["amd64"];
            return this.SimpleView(new ThankYouViewModel
            {
                IsoUrl = fallbackArtifact.IsoUrl,
                ChecksumUrl = fallbackArtifact.ChecksumUrl,
                IsoFileName = fallbackArtifact.IsoFileName,
                IsoSize = fallbackArtifact.IsoSize,
                PreviewEnabled = _proPreview.Enabled,
                PreviewActivationCode = _proPreview.ActivationCode,
                PreviewDurationDays = _proPreview.DurationDays,
                PreviewEndsOn = _proPreview.ParsedEndsOn
            });
        }

        version ??= channel switch
        {
            null or "lts" => VersionData.Resolute.LatestPatch,
            LegacyFastTrackChannel => VersionData.Stonking.LatestPatch,
            _ => null
        };
        if (version is null || !_releaseArtifacts.Versions.TryGetValue(version, out var artifacts) ||
            string.IsNullOrWhiteSpace(download))
        {
            return Redirect("/thankyou.html");
        }

        var isTorrent = download.EndsWith(TorrentSuffix, StringComparison.OrdinalIgnoreCase);
        var architecture = isTorrent ? download[..^TorrentSuffix.Length] : download;
        if (!artifacts.TryGetValue(architecture, out var artifact))
        {
            return Redirect("/thankyou.html");
        }

        var model = new ThankYouViewModel
        {
            DownloadUrl = isTorrent ? artifact.TorrentUrl : artifact.IsoUrl,
            IsoUrl = artifact.IsoUrl,
            ChecksumUrl = artifact.ChecksumUrl,
            IsoFileName = artifact.IsoFileName,
            IsoSize = artifact.IsoSize,
            ReleaseVersion = version,
            IsTorrent = isTorrent,
            PreviewEnabled = _proPreview.Enabled,
            PreviewActivationCode = _proPreview.ActivationCode,
            PreviewDurationDays = _proPreview.DurationDays,
            PreviewEndsOn = _proPreview.ParsedEndsOn
        };
        return this.SimpleView(model);
    }

    [HttpGet("/press/anduinos-press-kit.zip")]
    [HttpHead("/press/anduinos-press-kit.zip")]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
    public IActionResult PressKitZip([FromServices] PressKitArchiveService archiveService)
    {
        return File(archiveService.GetArchiveBytes(), "application/zip", "anduinos-press-kit.zip");
    }

    [Route("/HistoryBuilds.html")]
    public IActionResult HistoryBuilds()
    {
        return this.SimpleView(new HistoryBuildsViewModel
        {
            Seo = new UiStackSeoViewModel
            {
                JsonLdScripts = SeoStructuredDataBuilder.BuildHistoryBuildsScripts()
            }
        });
    }

    [Route("/MigrateFrom1x.html")]
    public IActionResult MigrateFrom1x()
    {
        return this.SimpleView(new MigrateFrom1xViewModel
        {
            Seo = new UiStackSeoViewModel
            {
                JsonLdScripts = SeoStructuredDataBuilder.BuildMigrateFrom1xScripts()
            }
        });
    }

    [Route("/container")]
    public IActionResult ContainerRedirect()
    {
        return RedirectPermanent("/Container.html");
    }

    [Route("/Container.html")]
    public IActionResult Container()
    {
        return this.SimpleView(new ContainerViewModel
        {
            Seo = new UiStackSeoViewModel
            {
                JsonLdScripts = SeoStructuredDataBuilder.BuildContainerScripts()
            }
        });
    }

}
