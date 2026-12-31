namespace Aiursoft.AnduinOSHome.Tests.IntegrationTests;

[TestClass]
public class FrontendResourcesTests : TestBase
{
    [TestMethod]
    [DataRow("css/app.css", "text/css")]
    [DataRow("js/app.js", "text/javascript")]
    [DataRow("fonts/poppins-latin-400-normal.woff2", "font/woff2")]
    [DataRow("img/flags/cn.png", "image/png")]
    public async Task ServesApplicationUiStackAssets(string path, string contentType)
    {
        var response = await Http.GetAsync($"/node_modules/@aiursoft/uistack/dist/{path}");
        response.EnsureSuccessStatusCode();
        Assert.AreEqual(contentType, response.Content.Headers.ContentType?.MediaType);
        Assert.IsGreaterThan(0, (await response.Content.ReadAsByteArrayAsync()).Length);
    }

    [TestMethod]
    public async Task ServesTogoLaptop3dBundle()
    {
        var response = await Http.GetAsync("/js/togo-laptop-3d.bundle.js");
        response.EnsureSuccessStatusCode();
        Assert.AreEqual("text/javascript", response.Content.Headers.ContentType?.MediaType);
        Assert.IsGreaterThan(0, (await response.Content.ReadAsByteArrayAsync()).Length);
    }

    [TestMethod]
    [DataRow("/css/liquid-glass.css", "text/css")]
    [DataRow("/js/liquid-glass.js", "text/javascript")]
    [DataRow("/css/security-band.css", "text/css")]
    [DataRow("/js/security-band.js", "text/javascript")]
    public async Task ServesLiquidGlassAssets(string path, string contentType)
    {
        var response = await Http.GetAsync(path);
        response.EnsureSuccessStatusCode();
        Assert.AreEqual(contentType, response.Content.Headers.ContentType?.MediaType);
        Assert.IsGreaterThan(0, (await response.Content.ReadAsByteArrayAsync()).Length);
    }
}
