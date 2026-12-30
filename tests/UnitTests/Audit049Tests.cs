namespace Aiursoft.AnduinOSHome.Tests.UnitTests;

[TestClass]
public class Audit049Tests
{
    [TestMethod]
    public void TrustViewDoesNotClaimDirectHttpsToUbuntuSecurityServers()
    {
        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var view = File.ReadAllText(Path.Combine(
            repoRoot, "src", "Aiursoft.AnduinOSHome", "Views", "Home", "Trust.cshtml"));

        Assert.DoesNotContain("System updates connect over HTTPS to Ubuntu archives", view);
        Assert.DoesNotContain("security.ubuntu.com / ports.ubuntu.com", view);
        Assert.Contains("cryptographically verified by APT from Ubuntu archives and the signed AnduinOS repository.", view);
        Assert.Contains("verified by Ubuntu's APT signing keys.", view);
    }
}
