using System.Text.RegularExpressions;

namespace Aiursoft.AnduinOSHome.Tests.UnitTests;

[TestClass]
public class LocalizationArchitectureTests
{
    private static readonly Regex MetaDescriptionTagRegex = new(
        @"<meta\b[^>]*(?:name=""(?:description|twitter:description)""|property=""og:description"")[^>]*>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex ContentAttrRegex = new(
        @"\bcontent=""([^""]*)""",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    [TestMethod]
    public void RazorViewsDoNotEmbedJavaScript()
    {
        var views = Path.Combine(GetProjectRoot(), "src", "Aiursoft.AnduinOSHome", "Views");
        foreach (var path in Directory.EnumerateFiles(views, "*.cshtml", SearchOption.AllDirectories))
        {
            var source = File.ReadAllText(path);
            Assert.IsFalse(Regex.IsMatch(source, @"<script\b(?![^>]*\bsrc\s*=)[^>]*>", RegexOptions.IgnoreCase), path);
            Assert.IsFalse(Regex.IsMatch(source, @"\son(?:click|change|input|submit)\s*=", RegexOptions.IgnoreCase), path);
        }
    }

    [TestMethod]
    public void PublicViewsLocalizeMetaDescriptions()
    {
        var views = Path.Combine(GetProjectRoot(), "src", "Aiursoft.AnduinOSHome", "Views");
        var matchedTags = 0;
        foreach (var path in Directory.EnumerateFiles(views, "*.cshtml", SearchOption.AllDirectories))
        {
            var source = File.ReadAllText(path);
            foreach (Match tag in MetaDescriptionTagRegex.Matches(source))
            {
                matchedTags++;
                var contentMatch = ContentAttrRegex.Match(tag.Value);
                Assert.IsTrue(contentMatch.Success, $"Missing content attribute in {path}: {tag.Value}");
                var content = contentMatch.Groups[1].Value;
                var isLocalized = content.Contains("@Localizer[", StringComparison.Ordinal) ||
                                  content.Contains("@Model.Text.Description", StringComparison.Ordinal);
                Assert.IsTrue(isLocalized, $"Hardcoded non-localized meta description in {path}: {tag.Value}");
            }
        }

        Assert.IsTrue(matchedTags >= 15, $"Expected at least 15 localized meta description tags, found {matchedTags}.");
    }

    [TestMethod]
    public void BrowserScriptsDoNotContainRazorLocalizationCalls()
    {
        var root = Path.Combine(GetProjectRoot(), "src", "Aiursoft.AnduinOSHome", "wwwroot");
        foreach (var path in Directory.EnumerateFiles(root, "*.js", SearchOption.AllDirectories)
                     .Where(path => !path.Contains("node_modules", StringComparison.Ordinal)))
        {
            var source = File.ReadAllText(path);
            Assert.DoesNotContain("@Localizer[", source, StringComparison.Ordinal);
            Assert.DoesNotContain("@Html.", source, StringComparison.Ordinal);
        }
    }

    private static string GetProjectRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "src", "Aiursoft.AnduinOSHome")))
        {
            directory = directory.Parent;
        }
        return directory?.FullName ?? throw new DirectoryNotFoundException("Project root not found.");
    }
}
