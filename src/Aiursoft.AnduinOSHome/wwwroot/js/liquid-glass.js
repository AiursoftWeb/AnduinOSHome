/* ============================================================================
 * AnduinOS Liquid Rim — Progressive-Enhancement Scroll Frost & Pointer Sheen
 * Zero dependencies · Strict-CSP safe · Respects prefers-reduced-motion
 * ============================================================================ */
(function () {
    "use strict";

    var root = document.documentElement;

    function syncScrollFrost() {
        root.classList.toggle("lg-scrolled", window.scrollY > 36);
    }

    window.addEventListener("scroll", syncScrollFrost, { passive: true });
    syncScrollFrost();

    if (window.matchMedia) {
        if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
            return;
        }
        if (!window.matchMedia("(hover: hover) and (pointer: fine)").matches) {
            return;
        }
    }

    var selector = ".app-wall-foreground, .card.bg-dark-glass, .pro-preview-pass, .sc-flow-pill, .pro-ghost-button";
    var isRtl = root.getAttribute("dir") === "rtl";
    var baseAngle = isRtl ? 225 : 135;
    var activeEl = null;
    var pendingEvent = null;
    var rafId = 0;

    function updateSpecular() {
        rafId = 0;
        if (!activeEl || !pendingEvent) {
            return;
        }
        var rect = activeEl.getBoundingClientRect();
        if (rect.width <= 0 || rect.height <= 0) {
            return;
        }
        var rx = (pendingEvent.clientX - rect.left) / rect.width;
        var ry = (pendingEvent.clientY - rect.top) / rect.height;
        var angle = baseAngle + (rx - 0.5) * 44;
        activeEl.style.setProperty("--lg-angle", angle.toFixed(1) + "deg");
        activeEl.style.setProperty("--lg-mx", (rx * 100).toFixed(1) + "%");
        activeEl.style.setProperty("--lg-my", (ry * 100).toFixed(1) + "%");
    }

    document.addEventListener("pointermove", function (ev) {
        var target = ev.target && ev.target.closest ? ev.target.closest(selector) : null;
        if (!target) {
            activeEl = null;
            return;
        }
        activeEl = target;
        pendingEvent = ev;
        if (!rafId) {
            rafId = window.requestAnimationFrame(updateSpecular);
        }
    }, { passive: true });
})();
