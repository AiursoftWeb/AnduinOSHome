using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Aiursoft.AnduinOSHome.Tests.BrowserTests;

[TestClass]
public class RtlLayoutTests : BrowserTestBase
{
    private const string ArabicCultureCookieName = ".AspNetCore.Culture";
    private const string ArabicCultureCookieValue = "c%3Dar-SA%7Cuic%3Dar-SA";

    [TestMethod]
    public async Task ArabicRtlPublicPagesRenderWithoutOverflowOrCoreOverlap()
    {
        var pageErrors = new List<string>();
        Page.PageError += (_, error) => pageErrors.Add(error);

        await EnableArabicRtlAsync();

        var viewports = new[]
        {
            new ViewportSize { Width = 1440, Height = 900 },
            new ViewportSize { Width = 390, Height = 844 }
        };

        var routes = new[] { "/", "/pro", "/under-the-hood", "/Compare.html", "/trust" };

        foreach (var viewport in viewports)
        {
            await Page.SetViewportSizeAsync(viewport.Width, viewport.Height);
            foreach (var route in routes)
            {
                await NavigateAsync(route);
                var dir = await Page.EvaluateAsync<string>("() => document.documentElement.dir");
                Assert.AreEqual("rtl", dir, $"Expected dir='rtl' on {route} for ar-SA.");

                var overflow = await Page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - window.innerWidth");
                Assert.IsLessThanOrEqualTo(0, overflow, $"Horizontal overflow ({overflow}px) on {route} in ar-SA at {viewport.Width}x{viewport.Height}.");
            }
        }

        // Desktop 1440x900 deep RTL geometry assertions
        await Page.SetViewportSizeAsync(1440, 900);

        // 1. Homepage: Hero 3D mirror, AI section split symmetry, and directional arrows
        await NavigateAsync("/");
        await Page.WaitForFunctionAsync("() => document.querySelector('#hero-section')?.classList.contains('is-3d-ready') || document.querySelector('#hero-section')?.classList.contains('is-3d-fallback')",
            null, new PageWaitForFunctionOptions { Timeout = 10_000 });
        await Page.Locator("#sec13-security-trust .sec13-stage-btn").First.ClickAsync();
        await Expect(Page.Locator("#sec13-tech-inspector")).ToBeVisibleAsync();
        var homeMetrics = await Page.EvaluateAsync<HomeRtlMetrics>(@"() => {
            const vw = window.innerWidth;
            const heroCopy = document.querySelector('.hero-cyber-copy').getBoundingClientRect();
            const heroStage = document.getElementById('hero-laptop-stage');
            const stageApi = heroStage && heroStage.__heroStage ? heroStage.__heroStage : null;
            const aiSection = document.querySelector('.ai-section:not(#togo-section)');
            const aiBg = aiSection.querySelector('.ai-immersive-bg').getBoundingClientRect();
            const aiCopyCol = aiSection.querySelector('.col-lg-6.offset-lg-6').getBoundingClientRect();
            const hwArrow = document.querySelector('#system-req-hardware-link .faq-link-arrow');
            const cmpArrow = document.querySelector('#compare-distributions-link svg:last-of-type');
            const sec13Arrow = document.querySelector('#sec13-tech-inspector .sec13-dir-arrow');
            const isFlipped = el => {
                if (!el) return false;
                const t = getComputedStyle(el).transform || '';
                if (t.includes('scaleX(-1)')) return true;
                const m = t.match(/matrix\(([^,]+),/);
                return m ? parseFloat(m[1]) < 0 : false;
            };
            return {
                viewportWidth: vw,
                heroCopyLeft: heroCopy.left,
                heroCopyRight: heroCopy.right,
                hasHero3dStage: Boolean(stageApi),
                hero3dIsRtl: stageApi ? Boolean(stageApi.isRtl) : false,
                hero3dYaw: stageApi ? stageApi.defaultYaw : 0,
                hero3dLookAtX: stageApi ? stageApi.lookAtOffsetX : 0,
                aiBgLeft: aiBg.left,
                aiBgRight: aiBg.right,
                aiCopyLeft: aiCopyCol.left,
                aiCopyRight: aiCopyCol.right,
                hwArrowFlipped: isFlipped(hwArrow),
                cmpArrowFlipped: isFlipped(cmpArrow),
                sec13ArrowFlipped: isFlipped(sec13Arrow)
            };
        }");

        Assert.IsGreaterThan(homeMetrics.ViewportWidth * 0.45, homeMetrics.HeroCopyLeft,
            $"Expected RTL hero copy on the right half (left={homeMetrics.HeroCopyLeft}, vw={homeMetrics.ViewportWidth}).");
        Assert.IsLessThanOrEqualTo(homeMetrics.ViewportWidth, homeMetrics.HeroCopyRight,
            $"Expected RTL hero copy within viewport right edge (right={homeMetrics.HeroCopyRight}, vw={homeMetrics.ViewportWidth}).");
        if (homeMetrics.HasHero3dStage)
        {
            Assert.IsTrue(homeMetrics.Hero3dIsRtl, "Expected homepage 3D stage to detect RTL.");
            Assert.IsLessThan(0.0, homeMetrics.Hero3dYaw, "Expected homepage 3D defaultYaw < 0 in RTL.");
            Assert.IsGreaterThan(0.0, homeMetrics.Hero3dLookAtX, "Expected homepage 3D lookAtOffsetX > 0 in RTL.");
        }

        Assert.IsGreaterThan(homeMetrics.ViewportWidth * 0.35, homeMetrics.AiBgLeft,
            $"Expected .ai-immersive-bg shifted to right half in RTL (left={homeMetrics.AiBgLeft}, vw={homeMetrics.ViewportWidth}).");
        Assert.IsGreaterThanOrEqualTo(homeMetrics.ViewportWidth - 2, homeMetrics.AiBgRight,
            $"Expected .ai-immersive-bg anchored to right edge in RTL (right={homeMetrics.AiBgRight}, vw={homeMetrics.ViewportWidth}).");
        Assert.IsGreaterThanOrEqualTo(0.0, homeMetrics.AiCopyLeft,
            $"Expected AI text column inside viewport left edge (left={homeMetrics.AiCopyLeft}).");
        Assert.IsLessThanOrEqualTo(homeMetrics.ViewportWidth * 0.55, homeMetrics.AiCopyRight,
            $"Expected AI text column on left half in RTL (right={homeMetrics.AiCopyRight}, vw={homeMetrics.ViewportWidth}).");
        Assert.IsTrue(homeMetrics.HwArrowFlipped, "Expected hardware link .faq-link-arrow to flip horizontally in RTL.");
        Assert.IsTrue(homeMetrics.CmpArrowFlipped, "Expected compare CTA arrow-right SVG to flip horizontally in RTL.");
        Assert.IsTrue(homeMetrics.Sec13ArrowFlipped, "Expected #sec13 directional arrow to flip horizontally in RTL.");

        // 2. /pro: Hero 3D mirror, left-docked RTL drawer, and flipped arrows
        await NavigateAsync("/pro#pro-detail-pro-env");
        await Expect(Page.Locator(".pro-drawer.is-open")).ToBeVisibleAsync();
        await Page.WaitForFunctionAsync("() => document.querySelector('#pro-hero-section')?.classList.contains('is-3d-ready') || document.querySelector('#pro-hero-section')?.classList.contains('is-3d-fallback')",
            null, new PageWaitForFunctionOptions { Timeout = 10_000 });
        await Page.WaitForTimeoutAsync(400);

        var proMetrics = await Page.EvaluateAsync<ProRtlMetrics>(@"() => {
            const vw = window.innerWidth;
            const heroCopy = document.querySelector('.pro-hero-copy').getBoundingClientRect();
            const stage = document.getElementById('pro-hero-laptop-stage');
            const stageApi = stage && stage.__proHeroStage ? stage.__proHeroStage : null;
            const drawer = document.querySelector('.pro-drawer.is-open').getBoundingClientRect();
            const header = document.querySelector('.pro-drawer-header');
            const metaRects = [...header.querySelectorAll('.pro-drawer-cat, .pro-drawer-scope')].map(el => el.getBoundingClientRect());
            const controls = header.querySelector('.pro-drawer-controls').getBoundingClientRect();
            const intersects = (a, b) => !(a.right <= b.left || b.right <= a.left || a.bottom <= b.top || b.bottom <= a.top);
            const isFlipped = el => {
                if (!el) return false;
                const t = getComputedStyle(el).transform || '';
                if (t.includes('scaleX(-1)')) return true;
                const m = t.match(/matrix\(([^,]+),/);
                return m ? parseFloat(m[1]) < 0 : false;
            };
            const dirArrows = [...document.querySelectorAll('.pro-dir-arrow')];
            const prevSvg = document.querySelector('[data-pro-drawer-prev] svg');
            const nextSvg = document.querySelector('[data-pro-drawer-next] svg');
            return {
                viewportWidth: vw,
                heroCopyLeft: heroCopy.left,
                hasPro3dStage: Boolean(stageApi),
                pro3dIsRtl: stageApi ? Boolean(stageApi.isRtl) : false,
                pro3dYaw: stageApi ? stageApi.defaultYaw : 0,
                pro3dLookAtX: stageApi ? stageApi.lookAtOffsetX : 0,
                drawerLeft: drawer.left,
                drawerRight: drawer.right,
                drawerHeaderOverlaps: metaRects.some(r => intersects(r, controls)),
                dirArrowCount: dirArrows.length,
                allDirArrowsFlipped: dirArrows.length > 0 && dirArrows.every(isFlipped),
                drawerNavFlipped: isFlipped(prevSvg) && isFlipped(nextSvg)
            };
        }");

        Assert.IsGreaterThan(proMetrics.ViewportWidth * 0.45, proMetrics.HeroCopyLeft,
            $"Expected /pro RTL hero copy on right half (left={proMetrics.HeroCopyLeft}).");
        if (proMetrics.HasPro3dStage)
        {
            Assert.IsTrue(proMetrics.Pro3dIsRtl, "Expected /pro 3D stage to detect RTL.");
            Assert.IsLessThan(0.0, proMetrics.Pro3dYaw, "Expected /pro 3D defaultYaw < 0 in RTL.");
            Assert.IsGreaterThan(0.0, proMetrics.Pro3dLookAtX, "Expected /pro 3D lookAtOffsetX > 0 in RTL.");
        }

        Assert.IsLessThanOrEqualTo(2.0, proMetrics.DrawerLeft,
            $"Expected /pro drawer docked on left edge in RTL (left={proMetrics.DrawerLeft}).");
        Assert.IsLessThan(proMetrics.ViewportWidth - 100.0, proMetrics.DrawerRight,
            $"Expected /pro drawer width constrained on left in RTL (right={proMetrics.DrawerRight}).");
        Assert.IsFalse(proMetrics.DrawerHeaderOverlaps, "Expected /pro drawer header not to overlap in RTL.");
        Assert.IsGreaterThanOrEqualTo(12, proMetrics.DirArrowCount, "Expected directional arrow classes on /pro.");
        Assert.IsTrue(proMetrics.AllDirArrowsFlipped, "Expected all .pro-dir-arrow elements on /pro to flip horizontally in RTL.");
        Assert.IsTrue(proMetrics.DrawerNavFlipped, "Expected /pro drawer prev/next chevrons to flip horizontally in RTL.");

        // 3. /under-the-hood: Left-docked RTL drawer and flipped inspect/ledger arrows
        await NavigateAsync("/under-the-hood#detail-installer");
        await Expect(Page.Locator(".sc-drawer.is-open")).ToBeVisibleAsync();
        await Page.WaitForTimeoutAsync(400);

        var uthMetrics = await Page.EvaluateAsync<UthRtlMetrics>(@"() => {
            const vw = window.innerWidth;
            const drawer = document.querySelector('.sc-drawer.is-open').getBoundingClientRect();
            const isFlipped = el => {
                if (!el) return false;
                const t = getComputedStyle(el).transform || '';
                const m = t.match(/matrix\(([^,]+),/);
                return m ? parseFloat(m[1]) < 0 : false;
            };
            const inspectArrows = [...document.querySelectorAll('.sc-shot-meta svg')];
            const rowArrow = document.querySelector('.sc-row-arrow');
            const prevSvg = document.querySelector('[data-sc-drawer-prev] svg');
            const nextSvg = document.querySelector('[data-sc-drawer-next] svg');
            return {
                viewportWidth: vw,
                drawerLeft: drawer.left,
                drawerRight: drawer.right,
                inspectArrowCount: inspectArrows.length,
                allInspectArrowsFlipped: inspectArrows.length >= 6 && inspectArrows.every(isFlipped),
                rowArrowFlipped: isFlipped(rowArrow),
                drawerNavFlipped: isFlipped(prevSvg) && isFlipped(nextSvg)
            };
        }");

        Assert.IsLessThanOrEqualTo(2.0, uthMetrics.DrawerLeft,
            $"Expected /under-the-hood drawer docked on left edge in RTL (left={uthMetrics.DrawerLeft}).");
        Assert.IsLessThan(uthMetrics.ViewportWidth - 100.0, uthMetrics.DrawerRight,
            $"Expected /under-the-hood drawer constrained on left in RTL (right={uthMetrics.DrawerRight}).");
        Assert.IsTrue(uthMetrics.AllInspectArrowsFlipped,
            $"Expected all 6+ Inspect arrows on /under-the-hood to flip in RTL (count={uthMetrics.InspectArrowCount}).");
        Assert.IsTrue(uthMetrics.RowArrowFlipped, "Expected ledger row chevron to flip in RTL.");
        Assert.IsTrue(uthMetrics.DrawerNavFlipped, "Expected /under-the-hood drawer prev/next chevrons to flip in RTL.");

        // 4. /Compare.html: Logical text-align and left-docked RTL detail dialog
        await NavigateAsync("/Compare.html");
        var firstStatusButton = Page.Locator(".comparison-status").First;
        await firstStatusButton.ClickAsync();
        await Expect(Page.Locator(".comparison-dialog[open]")).ToBeVisibleAsync();
        await Page.WaitForTimeoutAsync(320);

        var compareMetrics = await Page.EvaluateAsync<CompareRtlMetrics>(@"() => {
            const vw = window.innerWidth;
            const methAlign = getComputedStyle(document.querySelector('.comparison-methodology')).textAlign;
            const statusAlign = getComputedStyle(document.querySelector('.comparison-status')).textAlign;
            const expandAlign = getComputedStyle(document.querySelector('.comparison-expand-button')).textAlign;
            const dialogRect = document.querySelector('.comparison-dialog[open]').getBoundingClientRect();
            return {
                viewportWidth: vw,
                methodologyAlign: methAlign,
                statusAlign: statusAlign,
                expandAlign: expandAlign,
                dialogLeft: dialogRect.left,
                dialogRight: dialogRect.right
            };
        }");

        Assert.AreNotEqual("left", compareMetrics.MethodologyAlign, "Expected .comparison-methodology to use logical start alignment.");
        Assert.AreNotEqual("left", compareMetrics.StatusAlign, "Expected .comparison-status to use logical start alignment.");
        Assert.AreNotEqual("left", compareMetrics.ExpandAlign, "Expected .comparison-expand-button to use logical start alignment.");
        Assert.IsLessThanOrEqualTo(2.0, compareMetrics.DialogLeft,
            $"Expected /Compare.html detail dialog docked on left edge in RTL (left={compareMetrics.DialogLeft}).");
        Assert.IsLessThan(compareMetrics.ViewportWidth - 100.0, compareMetrics.DialogRight,
            $"Expected /Compare.html detail dialog constrained on left in RTL (right={compareMetrics.DialogRight}).");

        Assert.AreEqual(0, pageErrors.Count, $"Page errors during RTL regression check: {string.Join("; ", pageErrors)}");
    }

    private async Task EnableArabicRtlAsync()
    {
        await Page.Context.AddCookiesAsync(
        [
            new Cookie
            {
                Name = ArabicCultureCookieName,
                Value = ArabicCultureCookieValue,
                Url = Http.BaseAddress!.AbsoluteUri
            }
        ]);
    }

    private async Task NavigateAsync(string path)
    {
        var response = await Page.GotoAsync(path);
        Assert.IsNotNull(response);
        Assert.IsTrue(response.Ok, $"{path}: HTTP {response.Status}");
    }

    private sealed class HomeRtlMetrics
    {
        public double ViewportWidth { get; set; }
        public double HeroCopyLeft { get; set; }
        public double HeroCopyRight { get; set; }
        public bool HasHero3dStage { get; set; }
        public bool Hero3dIsRtl { get; set; }
        public double Hero3dYaw { get; set; }
        public double Hero3dLookAtX { get; set; }
        public double AiBgLeft { get; set; }
        public double AiBgRight { get; set; }
        public double AiCopyLeft { get; set; }
        public double AiCopyRight { get; set; }
        public bool HwArrowFlipped { get; set; }
        public bool CmpArrowFlipped { get; set; }
        public bool Sec13ArrowFlipped { get; set; }
    }

    private sealed class ProRtlMetrics
    {
        public double ViewportWidth { get; set; }
        public double HeroCopyLeft { get; set; }
        public bool HasPro3dStage { get; set; }
        public bool Pro3dIsRtl { get; set; }
        public double Pro3dYaw { get; set; }
        public double Pro3dLookAtX { get; set; }
        public double DrawerLeft { get; set; }
        public double DrawerRight { get; set; }
        public bool DrawerHeaderOverlaps { get; set; }
        public int DirArrowCount { get; set; }
        public bool AllDirArrowsFlipped { get; set; }
        public bool DrawerNavFlipped { get; set; }
    }

    private sealed class UthRtlMetrics
    {
        public double ViewportWidth { get; set; }
        public double DrawerLeft { get; set; }
        public double DrawerRight { get; set; }
        public int InspectArrowCount { get; set; }
        public bool AllInspectArrowsFlipped { get; set; }
        public bool RowArrowFlipped { get; set; }
        public bool DrawerNavFlipped { get; set; }
    }

    private sealed class CompareRtlMetrics
    {
        public double ViewportWidth { get; set; }
        public string MethodologyAlign { get; set; } = string.Empty;
        public string StatusAlign { get; set; } = string.Empty;
        public string ExpandAlign { get; set; } = string.Empty;
        public double DialogLeft { get; set; }
        public double DialogRight { get; set; }
    }
}
