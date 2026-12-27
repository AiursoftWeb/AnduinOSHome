using Aiursoft.AnduinOSHome.Configuration;

namespace Aiursoft.AnduinOSHome.Tests.UnitTests;

[TestClass]
public class ReleaseArtifactTests
{
    [TestMethod]
    public void AcceptsCompleteHttpsArtifactSet()
    {
        var artifact = CreateArtifact("https://cf.anduinos.com/AnduinOS-2.0.3-amd64.sha256");

        Assert.IsTrue(artifact.HasValidUrls());
        Assert.AreEqual("AnduinOS-2.0.3-amd64.iso", artifact.IsoFileName);
    }

    [TestMethod]
    public void RejectsCdnRootAsChecksumUrl()
    {
        var artifact = CreateArtifact("https://cf.anduinos.com/");

        Assert.IsFalse(artifact.HasValidUrls());
    }

    [TestMethod]
    public void RejectsReleaseMissingIsoSize()
    {
        var options = new ReleaseArtifactsOptions
        {
            Versions = new Dictionary<string, Dictionary<string, ReleaseArtifact>>(StringComparer.Ordinal)
            {
                [Models.HomeViewModels.VersionData.Resolute.LatestPatch] = new()
                {
                    ["amd64"] = CreateArtifact("https://cf.anduinos.com/AnduinOS-2.0.7-amd64.sha256", ""),
                    ["arm64"] = CreateArtifact("https://cf.anduinos.com/AnduinOS-2.0.7-arm64.sha256", "2.49 GB")
                },
                [Models.HomeViewModels.VersionData.Stonking.LatestPatch] = new()
                {
                    ["amd64"] = CreateArtifact("https://cf.anduinos.com/AnduinOS-2.1.1-amd64.sha256", "2.52 GB"),
                    ["arm64"] = CreateArtifact("https://cf.anduinos.com/AnduinOS-2.1.1-arm64.sha256", "2.59 GB")
                }
            }
        };

        Assert.IsFalse(options.IsValid());
    }

    private static ReleaseArtifact CreateArtifact(string checksumUrl, string isoSize = "2.47 GB")
    {
        return new ReleaseArtifact
        {
            IsoUrl = "https://cf.anduinos.com/AnduinOS-2.0.3-amd64.iso",
            TorrentUrl = "https://cf.anduinos.com/AnduinOS-2.0.3-amd64.torrent",
            ChecksumUrl = checksumUrl,
            IsoSize = isoSize
        };
    }
}
