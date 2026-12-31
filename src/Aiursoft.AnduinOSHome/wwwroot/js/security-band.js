/* ============================================================================
 * Section 13 (Ad #4): 60fps Boot Chain Cinema + Power-User Interactive Inspector
 *   - Semantic RTL-native stage rows synced with vertical spine pulse
 *   - Zero inline scripts or Razor expressions (strict CSP compliant)
 * ============================================================================ */
(function () {
    "use strict";

    var root = document.querySelector("[data-sec13-root]");
    if (!root) {
        return;
    }

    var tabs = Array.prototype.slice.call(root.querySelectorAll("[data-sec13-act-tab]"));
    var slides = Array.prototype.slice.call(root.querySelectorAll("[data-sec13-slide]"));
    var bars = Array.prototype.slice.call(root.querySelectorAll("[data-sec13-bar]"));

    var stageRows = Array.prototype.slice.call(root.querySelectorAll("[data-sec13-stage-row]"));
    var stageHits = Array.prototype.slice.call(root.querySelectorAll("[data-sec13-stage-hit]"));
    var spineTrack = root.querySelector("[data-sec13-spine-track]");
    var spineFill = root.querySelector("[data-sec13-spine-fill]");
    var spineOrb = root.querySelector("[data-sec13-spine-orb]");
    var tamperPill = root.querySelector("[data-sec13-tamper-pill]");
    var sealedChips = Array.prototype.slice.call(root.querySelectorAll("[data-sec13-sealed-chip]"));

    var inspector = root.querySelector("[data-sec13-inspector]");
    var inspectorPanels = Array.prototype.slice.call(root.querySelectorAll("[data-sec13-detail-panel]"));
    var inspectorStepBtns = Array.prototype.slice.call(root.querySelectorAll("[data-sec13-step-btn]"));
    var inspectorClose = root.querySelector("[data-sec13-inspector-close]");
    var openDetailsTrigger = root.querySelector("[data-sec13-open-details]");
    var inspectHint = root.querySelector("[data-sec13-inspect-hint]");

    var ACT_MS = 7200;
    var STAGE_STOPS = [0.0, 0.24, 0.48, 0.76, 1.0];
    var reducedMotion = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    var isRtl = document.documentElement.getAttribute("dir") === "rtl";

    var activeAct = 0;
    var manualLock = false;
    var inspectedIdx = -1;
    var visible = false;
    var elapsed = 0;
    var lastTs = 0;
    var rafId = 0;

    function clamp01(v) {
        return v < 0 ? 0 : v > 1 ? 1 : v;
    }

    function easeOutCubic(t) {
        t = clamp01(t);
        return 1 - Math.pow(1 - t, 3);
    }

    function setInspectedStage(idx) {
        if (!inspector) {
            return;
        }
        inspectedIdx = idx;
        var isOpen = idx >= 0;
        inspector.hidden = !isOpen;
        if (inspectHint) {
            inspectHint.hidden = isOpen;
        }
        if (openDetailsTrigger) {
            openDetailsTrigger.setAttribute("aria-expanded", isOpen ? "true" : "false");
        }

        stageRows.forEach(function (row) {
            var rIdx = Number(row.getAttribute("data-sec13-stage-row"));
            row.classList.toggle("is-inspected", isOpen && rIdx === idx);
        });

        stageHits.forEach(function (btn) {
            var bIdx = Number(btn.getAttribute("data-sec13-stage-hit"));
            btn.setAttribute("aria-expanded", isOpen && bIdx === idx ? "true" : "false");
        });

        inspectorStepBtns.forEach(function (btn) {
            var bIdx = Number(btn.getAttribute("data-sec13-step-btn"));
            var on = isOpen && bIdx === idx;
            btn.classList.toggle("is-active", on);
            btn.setAttribute("aria-selected", on ? "true" : "false");
        });

        inspectorPanels.forEach(function (panel) {
            var pIdx = Number(panel.getAttribute("data-sec13-detail-panel"));
            panel.hidden = !(isOpen && pIdx === idx);
        });

        if (isOpen) {
            manualLock = true;
            if (bars[activeAct]) {
                bars[activeAct].style.transform = "scaleX(1)";
            }
        }
    }

    function updateVisuals(progress, actIdx) {
        var isVaultAct = actIdx === 1;
        var spineP;
        if (isVaultAct) {
            spineP = 0.48 + 0.52 * easeOutCubic(clamp01(progress / 0.28));
        } else {
            spineP = easeOutCubic(clamp01(progress / 0.58));
        }

        if (spineFill) {
            spineFill.style.transform = "scaleY(" + spineP.toFixed(4) + ")";
        }

        if (spineOrb && spineTrack) {
            var trackH = spineTrack.offsetHeight || 320;
            var orbY = spineP * trackH;
            var orbAlpha = progress < 0.72 ? 1 : Math.max(0, 1 - (progress - 0.72) / 0.14);
            var orbShiftX = isRtl ? "4px" : "-4px";
            spineOrb.style.transform = "translate(" + orbShiftX + ", " + (orbY - 5).toFixed(1) + "px)";
            spineOrb.style.opacity = orbAlpha.toFixed(2);
            spineOrb.classList.toggle("is-gold", isVaultAct && spineP > 0.54);
        }

        stageRows.forEach(function (row, idx) {
            var stop = STAGE_STOPS[idx] || 0;
            var reached = spineP >= stop - 0.03 || inspectedIdx === idx;
            var dist = Math.abs(spineP - stop);
            var pulse = dist < 0.09 && progress < 0.65;
            row.classList.toggle("is-reached", reached);
            row.classList.toggle("is-pulse", pulse);
            row.classList.toggle("is-vault", isVaultAct && idx >= 3);
        });

        if (tamperPill) {
            if (!isVaultAct && progress >= 0.64 && progress <= 0.95) {
                var tp = (progress - 0.64) / 0.31;
                var approach = tp < 0.42 ? easeOutCubic(tp / 0.42) : 1 - easeOutCubic((tp - 0.42) / 0.58) * 0.28;
                var shift = (1 - approach) * 26 * (isRtl ? -1 : 1);
                var alpha = tp < 0.15 ? tp / 0.15 : tp > 0.78 ? (1 - tp) / 0.22 : 1;
                tamperPill.style.transform = "translateX(" + shift.toFixed(1) + "px)";
                tamperPill.style.opacity = clamp01(alpha).toFixed(2);
            } else {
                tamperPill.style.opacity = "0";
            }
        }

        sealedChips.forEach(function (chip, idx) {
            var threshold = 0.08 + idx * 0.06;
            chip.classList.toggle("is-lit", isVaultAct && progress >= threshold);
        });
    }

    function applyAct(actIdx) {
        activeAct = actIdx === 1 ? 1 : 0;
        elapsed = 0;
        root.setAttribute("data-sec13-active-act", String(activeAct));

        tabs.forEach(function (tab, i) {
            var on = i === activeAct;
            tab.classList.toggle("is-active", on);
            tab.setAttribute("aria-selected", on ? "true" : "false");
        });

        slides.forEach(function (slide, i) {
            var on = i === activeAct;
            slide.classList.toggle("is-active", on);
            if (on) {
                slide.removeAttribute("aria-hidden");
            } else {
                slide.setAttribute("aria-hidden", "true");
            }
        });

        bars.forEach(function (bar, i) {
            if (i === activeAct) {
                bar.style.transform = (manualLock || reducedMotion) ? "scaleX(1)" : "scaleX(0)";
            } else {
                bar.style.transform = "scaleX(0)";
            }
        });

        updateVisuals(reducedMotion || manualLock ? 0.75 : 0.08, activeAct);
    }

    function tick(now) {
        rafId = 0;
        if (!visible || reducedMotion) {
            lastTs = 0;
            return;
        }
        if (!lastTs) {
            lastTs = now;
        }
        var dt = Math.min(now - lastTs, 120);
        lastTs = now;
        elapsed += dt;

        if (elapsed >= ACT_MS) {
            if (manualLock) {
                elapsed = 0;
            } else {
                applyAct(activeAct === 0 ? 1 : 0);
                rafId = window.requestAnimationFrame(tick);
                return;
            }
        }

        var progress = clamp01(elapsed / ACT_MS);
        if (!manualLock && bars[activeAct]) {
            bars[activeAct].style.transform = "scaleX(" + progress.toFixed(4) + ")";
        }
        updateVisuals(progress, activeAct);
        rafId = window.requestAnimationFrame(tick);
    }

    function ensureRunning() {
        if (!rafId && visible && !reducedMotion) {
            lastTs = 0;
            rafId = window.requestAnimationFrame(tick);
        }
    }

    tabs.forEach(function (tab, i) {
        tab.addEventListener("click", function () {
            manualLock = true;
            applyAct(i);
            ensureRunning();
        });
    });

    stageHits.forEach(function (btn) {
        var idx = Number(btn.getAttribute("data-sec13-stage-hit"));
        btn.addEventListener("click", function () {
            setInspectedStage(inspectedIdx === idx ? -1 : idx);
        });
    });

    inspectorStepBtns.forEach(function (btn) {
        btn.addEventListener("click", function () {
            setInspectedStage(Number(btn.getAttribute("data-sec13-step-btn")));
        });
    });

    if (inspectorClose) {
        inspectorClose.addEventListener("click", function () {
            setInspectedStage(-1);
        });
    }

    if (openDetailsTrigger) {
        openDetailsTrigger.addEventListener("click", function () {
            if (inspectedIdx >= 0) {
                setInspectedStage(-1);
            } else {
                setInspectedStage(activeAct === 1 ? 3 : 0);
            }
        });
    }

    if ("IntersectionObserver" in window) {
        var obs = new IntersectionObserver(function (entries) {
            visible = !!(entries[0] && entries[0].isIntersecting);
            if (visible) {
                ensureRunning();
            } else if (rafId) {
                window.cancelAnimationFrame(rafId);
                rafId = 0;
            }
        }, { threshold: 0.18 });
        obs.observe(root);
    } else {
        visible = true;
        ensureRunning();
    }

    applyAct(0);
})();
