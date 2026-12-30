using System.Globalization;
using System.Net;
using Aiursoft.AnduinOSHome.Configuration;
using Microsoft.Extensions.Localization;

namespace Aiursoft.AnduinOSHome.Tests.IntegrationTests;

[TestClass]
public class ProPreviewTests : TestBase
{
    private const string CustomFeedbackUrl = "https://github.com/Anduin2017/AnduinOS/discussions/999";

    protected override string[] ServerArguments =>
    [
        "ProPreview:Enabled=true",
        "ProPreview:ActivationCode=11111-11111-11111-11111",
        "ProPreview:DurationDays=30",
        "ProPreview:EndsOn=2027-02-01",
        $"ProPreview:FeedbackUrl={CustomFeedbackUrl}"
    ];

    [TestMethod]
    public async Task GetProWhenPreviewEnabledRendersPreviewPassAndPreservesLegalPricing()
    {
        var response = await Http.GetAsync("/pro");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        var decoded = WebUtility.HtmlDecode(html);

        // Preview UI, early permanent purchase link, and Try Pro Free -> Public Preview modal rendered
        Assert.Contains("id=\"pro-preview\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"pro-preview-upgrade\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"pro-buy-modal\"", html, StringComparison.Ordinal);
        Assert.Contains("data-pro-buy-trigger", html, StringComparison.Ordinal);
        Assert.Contains("Try Pro Free", decoded, StringComparison.Ordinal);
        Assert.Contains("Buy AnduinOS 2 Pro", decoded, StringComparison.Ordinal);
        Assert.Contains("Buy Pro ($29 + tax)", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Buy Pro ($29)<", decoded, StringComparison.Ordinal);
        Assert.Contains("href=\"https://licenses.anduinos.com/Buy\"", html, StringComparison.Ordinal);
        Assert.Contains("AnduinOS 2 Pro is in Public Preview", decoded, StringComparison.Ordinal);
        Assert.Contains("class=\"pro-status-pill\"", html, StringComparison.Ordinal);
        Assert.Contains("data-pro-copy-code=\"11111-11111-11111-11111\"", html, StringComparison.Ordinal);
        Assert.Contains("11111-11111-11111-11111", html, StringComparison.Ordinal);
        Assert.Contains("30-day Public Preview", decoded, StringComparison.Ordinal);
        Assert.Contains("Feb 1, 2027", decoded, StringComparison.Ordinal);
        Assert.Contains("Activate before Feb 1, 2027", decoded, StringComparison.Ordinal);
        Assert.Contains("New install", decoded, StringComparison.Ordinal);
        Assert.Contains("Already on AnduinOS 2?", decoded, StringComparison.Ordinal);
        Assert.Contains(CustomFeedbackUrl, html, StringComparison.Ordinal);
        Assert.Contains("How does the 30-day Public Preview work?", decoded, StringComparison.Ordinal);
        Assert.Contains("Change Code…", decoded, StringComparison.Ordinal);
        Assert.Contains("Switch to Pro…", decoded, StringComparison.Ordinal);
        Assert.Contains("no need to reinstall or wait for the preview to expire", decoded, StringComparison.Ordinal);
        Assert.Contains("Try Pro features free for 30 days", decoded, StringComparison.Ordinal);
        Assert.DoesNotContain("Try all Pro features", decoded, StringComparison.Ordinal);
        Assert.Contains("Explore the preview", decoded, StringComparison.Ordinal);

        // /Compare.html reflects active public preview, tax-inclusive pricing note, and random-key encrypted swap
        var compareResponse = await Http.GetAsync("/Compare.html");
        compareResponse.EnsureSuccessStatusCode();
        var compareHtml = await compareResponse.Content.ReadAsStringAsync();
        var diskEncStart = compareHtml.IndexOf("<template id=\"comparison-detail-disk-encryption-anduinos\">", StringComparison.Ordinal);
        var diskEncEnd = compareHtml.IndexOf("</template>", diskEncStart, StringComparison.Ordinal);
        Assert.IsTrue(diskEncStart >= 0 && diskEncEnd > diskEncStart);
        var diskEncDetail = WebUtility.HtmlDecode(compareHtml[diskEncStart..diskEncEnd]);
        Assert.Contains("US$29 + applicable taxes one-time purchase, with a 30-day public preview", diskEncDetail, StringComparison.Ordinal);
        Assert.Contains("encrypts system and personal files with LUKS2, and encrypts disk swap with a per-boot random key", diskEncDetail, StringComparison.Ordinal);
        Assert.DoesNotContain("personal files and disk swap with LUKS2", diskEncDetail, StringComparison.Ordinal);

        // Localized preview FAQ upgrade guidance resolves in Views.Home.Pro resources
        const string upgradeKey = "Ready to upgrade during or after the preview? Open About AnduinOS, click Change Code…, and enter a permanent code to switch to permanent Pro in place — no need to reinstall or wait for the preview to expire.";
        var factory = GetService<IStringLocalizerFactory>();
        var proLocalizer = factory.Create("Views.Home.Pro", typeof(Startup).Assembly.GetName().Name!);
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("zh-CN");
            var zhUpgrade = proLocalizer[upgradeKey];
            Assert.IsFalse(zhUpgrade.ResourceNotFound, "Expected zh-CN resource for preview upgrade FAQ.");
            Assert.Contains("更换激活码", zhUpgrade.Value, StringComparison.Ordinal);

            CultureInfo.CurrentUICulture = new CultureInfo("ar-SA");
            var arUpgrade = proLocalizer[upgradeKey];
            Assert.IsFalse(arUpgrade.ResourceNotFound, "Expected ar-SA resource for preview upgrade FAQ.");
            Assert.Contains("تغيير الرمز…", arUpgrade.Value, StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalUiCulture;
        }

        // No draft / in-development wording remaining
        Assert.DoesNotContain("In development", decoded, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("not yet available", decoded, StringComparison.OrdinalIgnoreCase);

        // Existing approved pricing, official support, and legal links stay intact (Paddle compliance)
        Assert.Contains("USD + applicable taxes", html, StringComparison.Ordinal);
        Assert.Contains("One-time purchase", html, StringComparison.Ordinal);
        Assert.Contains("licenses.anduinos.com/MyLicenses", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/refund.html\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/terms.html#11-anduinos-pro-purchases-and-official-support\"", html, StringComparison.Ordinal);

        // Forbidden naming guardrails preserved
        Assert.DoesNotContain("AnduinOS 2.0 Pro", html, StringComparison.Ordinal);
        Assert.DoesNotContain("AnduinOS Community", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Community Edition", html, StringComparison.Ordinal);
        Assert.DoesNotContain("free community edition", decoded, StringComparison.OrdinalIgnoreCase);
    }

    [TestMethod]
    public async Task HomeAndThankYouRenderProPreviewEntryWhenEnabled()
    {
        var homeResponse = await Http.GetAsync("/");
        homeResponse.EnsureSuccessStatusCode();
        var homeHtml = await homeResponse.Content.ReadAsStringAsync();
        Assert.Contains("id=\"home-pro-preview-banner\"", homeHtml, StringComparison.Ordinal);
        Assert.Contains("11111-11111-11111-11111", homeHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("src=\"#\"", homeHtml, StringComparison.Ordinal);

        var tyResponse = await Http.GetAsync("/thankyou.html");
        tyResponse.EnsureSuccessStatusCode();
        var tyHtml = await tyResponse.Content.ReadAsStringAsync();
        Assert.Contains("id=\"thankyou-pro-preview\"", tyHtml, StringComparison.Ordinal);
        Assert.Contains("11111-11111-11111-11111", tyHtml, StringComparison.Ordinal);
    }

    [TestMethod]
    public void ProPreviewDateFormattingMatchesCultureConventions()
    {
        var date = new DateOnly(2027, 2, 1);
        Assert.AreEqual("Feb 1, 2027", ProPreviewOptions.FormatEndsOn(date, new CultureInfo("en-US")));
        Assert.AreEqual("2027年2月1日", ProPreviewOptions.FormatEndsOn(date, new CultureInfo("zh-CN")));
        Assert.AreEqual("1 de fev. de 2027", ProPreviewOptions.FormatEndsOn(date, new CultureInfo("pt-BR")));
    }

    [TestMethod]
    public void ProPreviewOptionsValidationChecksEnabledConfiguration()
    {
        Assert.IsTrue(new ProPreviewOptions { Enabled = false, ActivationCode = "", DurationDays = 0, FeedbackUrl = "", BuyUrl = "https://licenses.anduinos.com/Buy" }.IsValid());
        Assert.IsFalse(new ProPreviewOptions { Enabled = false, BuyUrl = "not-a-url" }.IsValid());
        Assert.IsFalse(new ProPreviewOptions { Enabled = false, BuyUrl = "javascript:alert(1)" }.IsValid());
        Assert.IsTrue(new ProPreviewOptions { Enabled = true }.IsValid());
        Assert.IsTrue(new ProPreviewOptions { Enabled = true, EndsOn = "2027-02-01" }.IsValid());
        Assert.IsFalse(new ProPreviewOptions { Enabled = true, EndsOn = "not-a-date" }.IsValid());
        Assert.IsFalse(new ProPreviewOptions { Enabled = true, EndsOn = "2027/02/01" }.IsValid());
        Assert.IsFalse(new ProPreviewOptions { Enabled = true, ActivationCode = "   " }.IsValid());
        Assert.IsFalse(new ProPreviewOptions { Enabled = true, DurationDays = 0 }.IsValid());
        Assert.IsFalse(new ProPreviewOptions { Enabled = true, DurationDays = 400 }.IsValid());
        Assert.IsFalse(new ProPreviewOptions { Enabled = true, FeedbackUrl = "not-a-url" }.IsValid());
        Assert.IsFalse(new ProPreviewOptions { Enabled = true, FeedbackUrl = "javascript:alert(1)" }.IsValid());
    }
}
