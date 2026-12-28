using System.Text.RegularExpressions;
using Microsoft.Playwright;
using SkiaSharp;
using static Microsoft.Playwright.Assertions;

namespace Aiursoft.AnduinOSHome.Tests.BrowserTests;

[TestClass]
public class SmokeTests : BrowserTestBase
{
    [TestMethod]
    public async Task LoginPageRendersWithLocalAssets()
    {
        const string assetRoot = "/node_modules/@aiursoft/uistack/dist/";
        var css = Page.WaitForResponseAsync(response => new Uri(response.Url).AbsolutePath == assetRoot + "css/app.css");
        var js = Page.WaitForResponseAsync(response => new Uri(response.Url).AbsolutePath == assetRoot + "js/app.js");
        await NavigateAsync("/Account/Login");
        await Expect(Page.Locator("#EmailOrUserName")).ToBeVisibleAsync();
        await Expect(Page.Locator("#Password")).ToBeVisibleAsync();
        foreach (var response in await Task.WhenAll(css, js))
        {
            Assert.IsTrue(response.Ok, $"{response.Url}: HTTP {response.Status}");
        }
    }

    [TestMethod]
    public async Task LegalAndProPagesRenderWithoutErrorsOrOverflow()
    {
        var pageErrors = new List<string>();
        Page.PageError += (_, error) => pageErrors.Add(error);

        var viewports = new[]
        {
            new ViewportSize { Width = 1440, Height = 900 },
            new ViewportSize { Width = 390, Height = 844 }
        };

        foreach (var viewport in viewports)
        {
            await Page.SetViewportSizeAsync(viewport.Width, viewport.Height);

            foreach (var path in new[] { "/refund.html", "/terms.html#11-anduinos-pro-purchases-and-official-support", "/privacy.html", "/under-the-hood", "/pro" })
            {
                await NavigateAsync(path);
                var overflow = await Page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - window.innerWidth");
                Assert.IsLessThanOrEqualTo(0, overflow, $"Horizontal overflow ({overflow}px) on {path} at {viewport.Width}x{viewport.Height}.");
            }

            await Expect(Page.Locator(".pro-hero-price")).ToContainTextAsync("USD + applicable taxes");
            var refundFaqSummary = Page.Locator("#pro-questions summary", new() { HasText = "How do refunds work?" });
            await refundFaqSummary.ClickAsync();
            await Expect(Page.Locator("#pro-questions a[href='/refund.html']")).ToBeVisibleAsync();
            await Expect(Page.Locator("#pro-questions a[href='/terms.html#11-anduinos-pro-purchases-and-official-support']")).ToBeVisibleAsync();
        }

        await Page.SetViewportSizeAsync(1440, 900);
        await NavigateAsync("/");
        var footerRefundLink = Page.Locator("footer a[href='/refund.html']");
        await Expect(footerRefundLink).ToBeVisibleAsync();
        await footerRefundLink.ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/refund\\.html$", RegexOptions.IgnoreCase));
        await Expect(Page.Locator("h1")).ToContainTextAsync("Refund Policy");

        Assert.AreEqual(0, pageErrors.Count, $"Page errors: {string.Join("; ", pageErrors)}");
    }

    [TestMethod]
    public async Task DetailDrawerHeaderWrapsWithoutOverlapOnNarrowViewport()
    {
        await Page.SetViewportSizeAsync(390, 844);

        await NavigateAsync("/under-the-hood#detail-installer");
        await Expect(Page.Locator(".sc-drawer.is-open")).ToBeVisibleAsync();
        var showcaseOverlaps = await Page.EvaluateAsync<bool>(@"() => {
            const header = document.querySelector('.sc-drawer-header');
            const metaRects = [...header.querySelectorAll('.sc-drawer-cat, .sc-drawer-scope')].map(el => el.getBoundingClientRect());
            const controls = header.querySelector('.sc-drawer-controls').getBoundingClientRect();
            const intersects = (a, b) => !(a.right <= b.left || b.right <= a.left || a.bottom <= b.top || b.bottom <= a.top);
            return metaRects.some(rect => intersects(rect, controls)) || header.scrollWidth > header.clientWidth;
        }");
        Assert.IsFalse(showcaseOverlaps, "Showcase drawer header overlaps its controls on a narrow viewport.");

        await NavigateAsync("/pro#pro-detail-pro-env");
        await Expect(Page.Locator(".pro-drawer.is-open")).ToBeVisibleAsync();
        var proOverlaps = await Page.EvaluateAsync<bool>(@"() => {
            const header = document.querySelector('.pro-drawer-header');
            const metaRects = [...header.querySelectorAll('.pro-drawer-cat, .pro-drawer-scope')].map(el => el.getBoundingClientRect());
            const controls = header.querySelector('.pro-drawer-controls').getBoundingClientRect();
            const intersects = (a, b) => !(a.right <= b.left || b.right <= a.left || a.bottom <= b.top || b.bottom <= a.top);
            return metaRects.some(rect => intersects(rect, controls)) || header.scrollWidth > header.clientWidth;
        }");
        Assert.IsFalse(proOverlaps, "Pro drawer header overlaps its controls on a narrow viewport.");
    }

    [TestMethod]
    public async Task PublicPagesLoadAllImagesWithoutBrokenAssets()
    {
        var failedImageResponses = new List<string>();
        Page.Response += (_, response) =>
        {
            if (response.Url.Contains("/images/", StringComparison.OrdinalIgnoreCase) && !response.Ok)
            {
                failedImageResponses.Add($"{response.Status} {response.Url}");
            }
        };

        await Page.SetViewportSizeAsync(1440, 900);

        var routes = new[]
        {
            "/",
            "/thankyou.html",
            "/under-the-hood",
            "/press",
            "/pro",
            "/trust",
            "/Compare.html"
        };

        foreach (var route in routes)
        {
            await NavigateAsync(route);

            // Force lazy images on the page to load so broken assets below the fold are caught.
            var brokenImages = await Page.EvaluateAsync<string[]>(@"async () => {
                const imgs = [...document.querySelectorAll('img')].filter(img => {
                    const style = window.getComputedStyle(img);
                    return style.display !== 'none' && style.visibility !== 'hidden' && !img.closest('[hidden]');
                });
                for (const img of imgs) {
                    if (img.loading === 'lazy') {
                        img.loading = 'eager';
                    }
                    img.scrollIntoView({ behavior: 'instant', block: 'center' });
                }
                await Promise.all(imgs.map(img => {
                    if (img.complete) return Promise.resolve();
                    return new Promise(resolve => {
                        const timer = setTimeout(resolve, 10000);
                        img.addEventListener('load', () => { clearTimeout(timer); resolve(); }, { once: true });
                        img.addEventListener('error', () => { clearTimeout(timer); resolve(); }, { once: true });
                    });
                }));
                return imgs
                    .filter(img => !img.complete || img.naturalWidth === 0)
                    .map(img => img.getAttribute('src') || img.currentSrc || '(empty src)');
            }");

            Assert.AreEqual(
                0,
                brokenImages.Length,
                $"Broken visible <img> elements on {route}: {string.Join(", ", brokenImages)}");
        }

        // Also open the updated Btrfs snapshot drawer on /under-the-hood and verify its figure loads cleanly.
        await NavigateAsync("/under-the-hood#detail-btrfs-rollback");
        await Expect(Page.Locator(".sc-drawer.is-open")).ToBeVisibleAsync();
        var drawerImgWidth = await Page.EvaluateAsync<int>(@"async () => {
            const img = document.querySelector('.sc-drawer.is-open img');
            if (!img) return 0;
            if (img.loading === 'lazy') img.loading = 'eager';
            if (!img.complete) {
                await new Promise(resolve => {
                    const timer = setTimeout(resolve, 10000);
                    img.addEventListener('load', () => { clearTimeout(timer); resolve(); }, { once: true });
                    img.addEventListener('error', () => { clearTimeout(timer); resolve(); }, { once: true });
                });
            }
            return img.naturalWidth || 0;
        }");
        Assert.IsTrue(drawerImgWidth > 0, "Expected Btrfs rollback drawer image to load with naturalWidth > 0.");

        // Verify the Aiursoft ecosystem gallery endpoint (/images/screenshot.png) serves HTTP 200.
        var galleryResponse = await Page.APIRequest.GetAsync("/images/screenshot.png");
        Assert.IsTrue(galleryResponse.Ok, $"Expected /images/screenshot.png to return HTTP 200, got {galleryResponse.Status}.");

        Assert.AreEqual(
            0,
            failedImageResponses.Count,
            $"Failed image HTTP responses: {string.Join("; ", failedImageResponses)}");
    }

    [TestMethod]
    public async Task UndoableUpdatesPreviewTogglesStateWithoutOverflow()
    {
        var pageErrors = new List<string>();
        Page.PageError += (_, error) => pageErrors.Add(error);

        foreach (var viewport in new[] { new ViewportSize { Width = 1440, Height = 900 }, new ViewportSize { Width = 390, Height = 844 } })
        {
            await Page.SetViewportSizeAsync(viewport.Width, viewport.Height);
            await NavigateAsync("/");

            var root = Page.Locator("[data-sec11-root]");
            var tab0 = root.Locator("[data-sec11-act-tab='0']");
            var tab1 = root.Locator("[data-sec11-act-tab='1']");
            var slide0 = root.Locator("[data-sec11-slide='0']");
            var slide1 = root.Locator("[data-sec11-slide='1']");
            var artwork = root.Locator(".sec11-art-svg");

            await root.ScrollIntoViewIfNeededAsync();
            await Expect(artwork).ToBeVisibleAsync();
            await Expect(tab0).ToBeVisibleAsync();
            await Expect(tab1).ToBeVisibleAsync();
            await Expect(slide0).ToHaveClassAsync(new Regex(@"\bis-active\b"));

            await tab1.ClickAsync();
            await Expect(root).ToHaveAttributeAsync("data-sec11-active-act", "1");
            await Expect(tab1).ToHaveAttributeAsync("aria-selected", "true");
            await Expect(slide1).ToHaveClassAsync(new Regex(@"\bis-active\b"));

            await tab0.ClickAsync();
            await Expect(root).ToHaveAttributeAsync("data-sec11-active-act", "0");
            await Expect(tab0).ToHaveAttributeAsync("aria-selected", "true");
            await Expect(slide0).ToHaveClassAsync(new Regex(@"\bis-active\b"));

            var overflow = await Page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - window.innerWidth");
            Assert.IsLessThanOrEqualTo(0, overflow, $"Horizontal overflow ({overflow}px) on / at {viewport.Width}x{viewport.Height}.");
        }

        Assert.AreEqual(0, pageErrors.Count, $"Page errors: {string.Join("; ", pageErrors)}");
    }

    [TestMethod]
    public async Task PerformanceSmoothnessCinemaTogglesActsWithoutOverflow()
    {
        var pageErrors = new List<string>();
        Page.PageError += (_, error) => pageErrors.Add(error);

        foreach (var viewport in new[] { new ViewportSize { Width = 1440, Height = 900 }, new ViewportSize { Width = 390, Height = 844 } })
        {
            await Page.SetViewportSizeAsync(viewport.Width, viewport.Height);
            await NavigateAsync("/");

            var root = Page.Locator("[data-sec12-root]");
            var tab0 = root.Locator("[data-sec12-act-tab='0']");
            var tab1 = root.Locator("[data-sec12-act-tab='1']");
            var slide0 = root.Locator("[data-sec12-slide='0']");
            var slide1 = root.Locator("[data-sec12-slide='1']");
            var scene0 = root.Locator("[data-sec12-scene='0']");
            var scene1 = root.Locator("[data-sec12-scene='1']");
            var artwork = root.Locator(".sec12-art-svg");

            await root.ScrollIntoViewIfNeededAsync();
            await Expect(artwork).ToBeVisibleAsync();
            await Expect(tab0).ToBeVisibleAsync();
            await Expect(tab1).ToBeVisibleAsync();
            await Expect(slide0).ToHaveClassAsync(new Regex(@"\bis-active\b"));
            await Expect(scene0).ToHaveClassAsync(new Regex(@"\bis-active\b"));

            await tab1.ClickAsync();
            await Expect(root).ToHaveAttributeAsync("data-sec12-active-act", "1");
            await Expect(tab1).ToHaveAttributeAsync("aria-selected", "true");
            await Expect(slide1).ToHaveClassAsync(new Regex(@"\bis-active\b"));
            await Expect(scene1).ToHaveClassAsync(new Regex(@"\bis-active\b"));

            await tab0.ClickAsync();
            await Expect(root).ToHaveAttributeAsync("data-sec12-active-act", "0");
            await Expect(tab0).ToHaveAttributeAsync("aria-selected", "true");
            await Expect(slide0).ToHaveClassAsync(new Regex(@"\bis-active\b"));
            await Expect(scene0).ToHaveClassAsync(new Regex(@"\bis-active\b"));

            var overflow = await Page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - window.innerWidth");
            Assert.IsLessThanOrEqualTo(0, overflow, $"Horizontal overflow ({overflow}px) on / at {viewport.Width}x{viewport.Height}.");
        }

        Assert.AreEqual(0, pageErrors.Count, $"Page errors: {string.Join("; ", pageErrors)}");
    }

    [TestMethod]
    public async Task LocalLoginGrantsAccessToProtectedPage()
    {
        await SignInThroughBrowserAsync();
        await NavigateAsync("/Manage/Index");
        await Expect(Page).ToHaveURLAsync(new Regex("/Manage/Index$", RegexOptions.IgnoreCase));
        await Expect(Page.Locator("h1.h3")).ToBeVisibleAsync();
    }

    [TestMethod]
    public async Task AvatarCanBeUploadedAndReplacedThroughTheBrowser()
    {
        await SignInThroughBrowserAsync();
        var changeAvatar = Page.Locator("a[href='/Manage/ChangeAvatar']");
        await changeAvatar.ClickAsync();
        await UploadAndSaveAvatarAsync("first-avatar.png", SKColors.Blue);
        await changeAvatar.ClickAsync();
        await ExpectCurrentAvatarAsync("first-avatar.png");

        await UploadAndSaveAvatarAsync("replacement-avatar.png", SKColors.Red);
        await changeAvatar.ClickAsync();
        await ExpectCurrentAvatarAsync("replacement-avatar.png");
    }

    [TestMethod]
    public async Task HomePageFaqAccordionExpandsItemsWithoutOverflow()
    {
        var pageErrors = new List<string>();
        Page.PageError += (_, error) => pageErrors.Add(error);

        var viewports = new[]
        {
            new ViewportSize { Width = 1440, Height = 900 },
            new ViewportSize { Width = 390, Height = 844 }
        };

        foreach (var viewport in viewports)
        {
            await Page.SetViewportSizeAsync(viewport.Width, viewport.Height);
            await NavigateAsync("/");

            var triggers = Page.Locator("#accordionFaq .faq-trigger");
            await Expect(triggers).ToHaveCountAsync(8);

            await triggers.Nth(0).ClickAsync();
            await Expect(triggers.Nth(0)).ToHaveAttributeAsync("aria-expanded", "true");
            await Expect(Page.Locator("#collapseFaq0 a[href='/pro']")).ToBeVisibleAsync();

            await triggers.Nth(7).ClickAsync();
            await Expect(triggers.Nth(7)).ToHaveAttributeAsync("aria-expanded", "true");
            await Expect(Page.Locator("#collapseFaq7 a[href='/MigrateFrom1x.html']")).ToBeVisibleAsync();

            var overflow = await Page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - window.innerWidth");
            Assert.IsLessThanOrEqualTo(0, overflow, $"Horizontal overflow ({overflow}px) on FAQ at {viewport.Width}x{viewport.Height}.");
        }

        Assert.AreEqual(0, pageErrors.Count, $"Page errors: {string.Join("; ", pageErrors)}");
    }

    [TestMethod]
    public async Task HomeAndComparePagesRenderWithoutOverflowAcrossViewports()
    {
        var pageErrors = new List<string>();
        Page.PageError += (_, error) => pageErrors.Add(error);

        var viewports = new[]
        {
            new ViewportSize { Width = 1440, Height = 900 },
            new ViewportSize { Width = 820, Height = 1180 },
            new ViewportSize { Width = 390, Height = 844 }
        };

        foreach (var viewport in viewports)
        {
            await Page.SetViewportSizeAsync(viewport.Width, viewport.Height);
            foreach (var path in new[] { "/", "/Compare.html" })
            {
                await NavigateAsync(path);
                var overflow = await Page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - window.innerWidth");
                Assert.IsLessThanOrEqualTo(0, overflow, $"Horizontal overflow ({overflow}px) on {path} at {viewport.Width}x{viewport.Height}.");
            }
        }

        // Verify overflow-x: clip on .comparison-page keeps mobile sticky column headers working.
        await Page.SetViewportSizeAsync(390, 844);
        await NavigateAsync("/Compare.html");
        await Page.EvaluateAsync("() => document.querySelectorAll('.comparison-row')[4]?.scrollIntoView({ behavior: 'instant', block: 'center' })");
        var stickyTop = await Page.EvaluateAsync<double>("() => document.querySelector('.comparison-mobile-columns').getBoundingClientRect().top");
        Assert.IsTrue(stickyTop >= -1 && stickyTop <= 2, $"Expected mobile comparison column bar to stick to top (got top={stickyTop}).");

        Assert.AreEqual(0, pageErrors.Count, $"Page errors: {string.Join("; ", pageErrors)}");
    }

    private async Task SignInThroughBrowserAsync()
    {
        await NavigateAsync("/Manage/Index");
        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Login\\?", RegexOptions.IgnoreCase));

        var form = Page.Locator("form").Filter(new() { Has = Page.Locator("#EmailOrUserName") });
        await form.Locator("#EmailOrUserName").FillAsync("admin@default.com");
        await form.Locator("#Password").FillAsync("Admin@123456!");
        await form.Locator("button[type=submit]").ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Manage/Index(?:\\?.*)?$", RegexOptions.IgnoreCase));
    }

    private async Task UploadAndSaveAvatarAsync(string name, SKColor color)
    {
        using var bitmap = new SKBitmap(32, 32);
        bitmap.Erase(color);
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        var avatarPath = $"avatar/{name}";
        var form = Page.Locator("form[action='/Manage/ChangeAvatar']");
        var uploader = form.Locator(".dropify-wrapper");
        await Expect(uploader).ToBeVisibleAsync();

        var upload = await Page.RunAndWaitForResponseAsync(
            () => uploader.Locator("input[type=file]").SetInputFilesAsync(new FilePayload
            {
                Name = name,
                MimeType = "image/png",
                Buffer = png.ToArray()
            }),
            response => response.Request.Method == "POST" && new Uri(response.Url).AbsolutePath == "/upload/avatar");
        Assert.IsTrue(upload.Ok, $"Avatar upload returned HTTP {upload.Status}.");
        await Expect(uploader.Locator(".dropify-render img[src^='data:image/png']")).ToBeVisibleAsync();
        await Expect(form.Locator("input[name=AvatarUrl]")).ToHaveValueAsync(avatarPath);

        await form.Locator("button[type=submit]").ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Manage(?:/Index)?\\?Message=ChangeAvatarSuccess$", RegexOptions.IgnoreCase));
        await Expect(Page.Locator(".alert-success[role=alert]")).ToBeVisibleAsync();
    }

    private async Task ExpectCurrentAvatarAsync(string name)
    {
        var avatar = Page.Locator($"img.rounded-circle[src$='/download/avatar/{name}?w=256&square=true']");
        await Expect(avatar).ToBeVisibleAsync();
        await Expect(avatar).ToHaveJSPropertyAsync("complete", true);
        Assert.IsTrue(await avatar.EvaluateAsync<int>("img => img.naturalWidth") > 0,
            $"The saved avatar {name} did not load as an image.");
    }

    private async Task NavigateAsync(string path)
    {
        var response = await Page.GotoAsync(path);
        Assert.IsNotNull(response);
        Assert.IsTrue(response.Ok, $"{path}: HTTP {response.Status}");
    }
}
