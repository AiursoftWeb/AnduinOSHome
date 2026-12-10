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
