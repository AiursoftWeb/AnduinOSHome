namespace Aiursoft.AnduinOSHome.Tests.UnitTests;

[TestClass]
public class Audit048Tests
{
    [TestMethod]
    public void IndexAndJsonLdPrivacyCopyUsesAccurateOsScope()
    {
        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var index = File.ReadAllText(Path.Combine(
            repoRoot, "src", "Aiursoft.AnduinOSHome", "Views", "Home", "Index.cshtml"));
        var seo = File.ReadAllText(Path.Combine(
            repoRoot, "src", "Aiursoft.AnduinOSHome", "Services", "SeoStructuredDataBuilder.cs"));

        Assert.DoesNotContain("to any organization by default", index);
        Assert.Contains("AnduinOS itself collects no usage statistics or diagnostic reports.", index);
        Assert.Contains("No. AnduinOS has no ads, no OS telemetry, and no forced sign-in.", index);
        Assert.Contains("No. AnduinOS has no ads, no OS telemetry, and no forced sign-in.", seo);
    }
}
