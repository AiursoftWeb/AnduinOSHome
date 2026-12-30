namespace Aiursoft.AnduinOSHome.Tests.UnitTests;

[TestClass]
public class Audit050Tests
{
    [TestMethod]
    public void Laptop3DBundleDoesNotContainInaccurateTechnicalClaims()
    {
        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var bundle = File.ReadAllText(Path.Combine(
            repoRoot, "src", "Aiursoft.AnduinOSHome", "wwwroot", "js", "togo-laptop-3d.bundle.js"));

        Assert.DoesNotContain("Hardware encrypted \\xB7 Key required before boot", bundle);
        Assert.DoesNotContain("Encrypted Vault Active", bundle);
        Assert.DoesNotContain("Booting Linux kernel 7.0.0-anduinos...", bundle);

        Assert.Contains("LUKS2 encrypted \\xB7 Passphrase required before boot", bundle);
        Assert.Contains("Persistent Overlay Active", bundle);
        Assert.Contains("Booting Linux kernel 7.0.0-generic...", bundle);
    }
}
