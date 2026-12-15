using System.Net;
using Aiursoft.AnduinOSHome.Configuration;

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
        $"ProPreview:FeedbackUrl={CustomFeedbackUrl}"
    ];

    [TestMethod]
    public async Task GetProWhenPreviewEnabledRendersPreviewPassAndPreservesLegalPricing()
    {
        var response = await Http.GetAsync("/pro");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        var decoded = WebUtility.HtmlDecode(html);

        // Preview UI rendered
        Assert.Contains("id=\"pro-preview\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"pro-status-pill\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"pro-compare-preview-pill\"", html, StringComparison.Ordinal);
        Assert.Contains("data-pro-copy-code=\"11111-11111-11111-11111\"", html, StringComparison.Ordinal);
        Assert.Contains("11111-11111-11111-11111", html, StringComparison.Ordinal);
        Assert.Contains("30-day Public Preview", decoded, StringComparison.Ordinal);
        Assert.Contains("New installation", decoded, StringComparison.Ordinal);
        Assert.Contains("Already on AnduinOS 2?", decoded, StringComparison.Ordinal);
        Assert.Contains("Everything you install stays yours", decoded, StringComparison.Ordinal);
        Assert.Contains("Community feedback, no official tickets", decoded, StringComparison.Ordinal);
        Assert.Contains(CustomFeedbackUrl, html, StringComparison.Ordinal);
        Assert.Contains("How does the 30-day Public Preview work?", decoded, StringComparison.Ordinal);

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
    public void ProPreviewOptionsValidationChecksEnabledConfiguration()
    {
        Assert.IsTrue(new ProPreviewOptions { Enabled = false, ActivationCode = "", DurationDays = 0, FeedbackUrl = "" }.IsValid());
        Assert.IsTrue(new ProPreviewOptions { Enabled = true }.IsValid());
        Assert.IsFalse(new ProPreviewOptions { Enabled = true, ActivationCode = "   " }.IsValid());
        Assert.IsFalse(new ProPreviewOptions { Enabled = true, DurationDays = 0 }.IsValid());
        Assert.IsFalse(new ProPreviewOptions { Enabled = true, DurationDays = 400 }.IsValid());
        Assert.IsFalse(new ProPreviewOptions { Enabled = true, FeedbackUrl = "not-a-url" }.IsValid());
        Assert.IsFalse(new ProPreviewOptions { Enabled = true, FeedbackUrl = "javascript:alert(1)" }.IsValid());
    }
}
