namespace Aiursoft.AnduinOSHome.Tests.UnitTests;

[TestClass]
public class Audit047Tests
{
    [TestMethod]
    public void UnderTheHoodHardwareSecurityRowIsLabeledPreinstalledNotOnByDefault()
    {
        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var view = File.ReadAllText(Path.Combine(
            repoRoot, "src", "Aiursoft.AnduinOSHome", "Views", "Home", "UnderTheHood.cshtml"));

        var idx = view.IndexOf("data-detail-id=\"hardware-security\"", StringComparison.Ordinal);
        Assert.IsTrue(idx >= 0, "hardware-security row not found");
        var slice = view.Substring(idx, 900);
        Assert.Contains("@Localizer[\"Preinstalled\"]", slice);
        Assert.DoesNotContain("@Localizer[\"On by default\"]", slice);
    }
}
