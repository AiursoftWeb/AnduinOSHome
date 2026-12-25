//=====================================
//         The Image Gallery
//=====================================
let pageInitialized = false;
let heroInitStarted = false;

function initPageInteractions() {
    if (pageInitialized) {
        return;
    }
    pageInitialized = true;

    document.querySelectorAll('img[gallery]').forEach(x => {
        x.addEventListener('click', function () {
            igl_show(this.src.replace('_comp', '').replace('.webp', '.png'));
        });
    });

    document.querySelectorAll('[data-gallery-full]').forEach(card => {
        const openFull = () => {
            if (card.dataset.galleryFull) {
                igl_show(card.dataset.galleryFull);
            }
        };
        card.addEventListener('click', openFull);
        card.addEventListener('keydown', event => {
            if (event.key === 'Enter' || event.key === ' ') {
                event.preventDefault();
                openFull();
            }
        });
    });

    document.addEventListener('keydown', event => {
        if (event.key === 'Escape') {
            igl_hide();
        }
    });

    document.getElementById('iglmodal')?.addEventListener('click', igl_hide);
    document.querySelectorAll('[data-requirement-panel]').forEach(button => {
        button.addEventListener('click', () => {
            document.querySelectorAll('[data-requirement-panel]').forEach(tab => {
                const active = tab === button;
                tab.classList.toggle('active', active);
                document.getElementById(tab.dataset.requirementPanel)?.classList.toggle('show', active);
            });
        });
    });

    if (!heroInitStarted) {
        heroInitStarted = true;
        initHeroLaptop3d();
    }
    initTogoLaptop3d();

    // Section 10: 4 solid stacked windows by default (hover = topmost); dropdown selects 1 solo full-width window
    const stageRoot = document.querySelector('[data-sec10-stage-root]');
    if (stageRoot) {
        const stackEl = stageRoot.querySelector('[data-sec10-stack]');
        const soloEl = stageRoot.querySelector('[data-sec10-solo]');
        const soloWin = stageRoot.querySelector('[data-sec10-solo-win]');
        const soloImg = stageRoot.querySelector('[data-sec10-solo-img]');
        const wins = Array.from(stackEl?.querySelectorAll('[data-sec10-win]') || []);
        const section = stageRoot.closest('section');
        const selectEl = section?.querySelector('[data-sec10-select]');
        const capBox = section?.querySelector('.sec10-ed-caption');
        const capTitle = section?.querySelector('[data-sec10-cap-title]');
        const capDesc = section?.querySelector('[data-sec10-cap-desc]');
        let activeWin = stackEl?.querySelector('.sec10-win.is-front') || wins[wins.length - 1];

        const setCaption = (title, desc) => {
            if (!capTitle || !capDesc) return;
            capBox?.classList.add('is-updating');
            window.setTimeout(() => {
                capTitle.textContent = title || '';
                capDesc.textContent = desc || '';
                capBox?.classList.remove('is-updating');
            }, 80);
        };

        const promote = win => {
            if (!win || win === activeWin) return;
            activeWin = win;
            wins.forEach(w => w.classList.toggle('is-front', w === win));
            setCaption(win.dataset.winTitle, win.dataset.winDesc);
        };

        wins.forEach(win => {
            win.addEventListener('pointerenter', e => {
                if (e.pointerType === 'mouse' || e.pointerType === 'pen') {
                    promote(win);
                }
            });
            win.addEventListener('focus', () => promote(win));
            win.addEventListener('click', () => {
                if (win !== activeWin) {
                    promote(win);
                } else if (win.dataset.winFull) {
                    igl_show(win.dataset.winFull);
                }
            });
            win.addEventListener('keydown', e => {
                if (e.key === 'Enter' || e.key === ' ') {
                    e.preventDefault();
                    if (win !== activeWin) {
                        promote(win);
                    } else if (win.dataset.winFull) {
                        igl_show(win.dataset.winFull);
                    }
                }
            });
        });

        if (selectEl && stackEl && soloEl && soloImg) {
            selectEl.addEventListener('change', () => {
                const opt = selectEl.selectedOptions[0];
                const val = selectEl.value;
                if (!val || !opt) {
                    soloEl.hidden = true;
                    stackEl.hidden = false;
                    if (activeWin) {
                        setCaption(activeWin.dataset.winTitle, activeWin.dataset.winDesc);
                    }
                    return;
                }
                soloImg.src = opt.dataset.img || '';
                soloImg.alt = opt.dataset.title || '';
                soloWin.dataset.winFull = opt.dataset.img || '';
                stackEl.hidden = true;
                soloEl.hidden = false;
                setCaption(opt.dataset.title, opt.dataset.desc);
            });
        }

        if (soloWin) {
            const openSoloFull = () => {
                if (soloWin.dataset.winFull) {
                    igl_show(soloWin.dataset.winFull);
                }
            };
            soloWin.addEventListener('click', openSoloFull);
            soloWin.addEventListener('keydown', e => {
                if (e.key === 'Enter' || e.key === ' ') {
                    e.preventDefault();
                    openSoloFull();
                }
            });
        }
    }

    // Section 11: Auto-playing 2-act dual-track SVG cinema (System rollback -> Personal file auto-snapshots)
    const sec11Root = document.querySelector('[data-sec11-root]');
    if (sec11Root) {
        const SVG_NS = 'http://www.w3.org/2000/svg';
        const tabs = Array.from(sec11Root.querySelectorAll('[data-sec11-act-tab]'));
        const slides = Array.from(sec11Root.querySelectorAll('[data-sec11-slide]'));
        const bars = [
            sec11Root.querySelector('[data-sec11-bar="0"]'),
            sec11Root.querySelector('[data-sec11-bar="1"]'),
        ];
        const badgeSys = sec11Root.querySelector('[data-sec11-badge="sys"]');
        const badgeHome = sec11Root.querySelector('[data-sec11-badge="home"]');
        const railSys = sec11Root.querySelector('[data-sec11-rail-sys]');
        const railHome = sec11Root.querySelector('[data-sec11-rail-home]');
        const headSys = sec11Root.querySelector('[data-sec11-head-sys]');
        const headHome = sec11Root.querySelector('[data-sec11-head-home]');
        const fxLayer = sec11Root.querySelector('[data-sec11-fx-layer]');
        const nodesLayer = sec11Root.querySelector('[data-sec11-nodes-layer]');

        if (fxLayer && nodesLayer) {
            const Y_SYS = 148;
            const Y_HOME = 322;
            const PLAYHEAD_X = 460;
            const STEP = 112;
            const ACT_DUR = 8.8;
            const TOTAL_DUR = ACT_DUR * 2;
            const ANOMALY_LIFT = 46;

            const svgEl = (tag, attrs) => {
                const el = document.createElementNS(SVG_NS, tag);
                for (const [k, v] of Object.entries(attrs)) {
                    el.setAttribute(k, String(v));
                }
                return el;
            };

            const clamp01 = (v) => Math.max(0, Math.min(1, v));
            const smoothstep = (a, b, x) => {
                const t = clamp01((x - a) / (b - a));
                return t * t * (3 - 2 * t);
            };
            const easeOutCubic = (x) => 1 - Math.pow(1 - clamp01(x), 3);

            // Build reusable FX elements (anomaly curve, amber node, aura, rewind arc, arrow, sonar pulse, heal segment)
            const safeAura = svgEl('circle', { r: 72, fill: 'url(#sec11GlowSafe)', opacity: 0 });
            const warnAura = svgEl('circle', { r: 64, fill: 'url(#sec11GlowWarn)', opacity: 0 });
            const spikePath = svgEl('path', {
                stroke: '#f59e0b',
                'stroke-width': 3.4,
                'stroke-linecap': 'round',
                fill: 'none',
                opacity: 0,
            });
            const healLine = svgEl('line', {
                stroke: '#34d399',
                'stroke-width': 3.4,
                'stroke-linecap': 'round',
                opacity: 0,
            });
            const rewindArc = svgEl('path', {
                stroke: '#34d399',
                'stroke-width': 3.2,
                'stroke-linecap': 'round',
                fill: 'none',
                opacity: 0,
            });
            const rewindArrow = svgEl('path', {
                stroke: '#6ee7b7',
                'stroke-width': 3,
                'stroke-linecap': 'round',
                'stroke-linejoin': 'round',
                fill: 'none',
                opacity: 0,
            });
            const sonarRing = svgEl('circle', {
                r: 14,
                stroke: '#34d399',
                'stroke-width': 2.2,
                fill: 'none',
                opacity: 0,
            });
            const warnGroup = svgEl('g', { opacity: 0 });
            warnGroup.append(
                svgEl('circle', { cx: 0, cy: 0, r: 13.5, fill: '#2a1d0d', stroke: '#f59e0b', 'stroke-width': 2.8 }),
                svgEl('path', { d: 'M0 -5.5 V1.5', stroke: '#fcd34d', 'stroke-width': 2.4, 'stroke-linecap': 'round' }),
                svgEl('circle', { cx: 0, cy: 5.5, r: 1.4, fill: '#fcd34d' })
            );

            fxLayer.append(safeAura, warnAura, spikePath, healLine, rewindArc, rewindArrow, sonarRing, warnGroup);

            // Pool of 16 green checkmark node groups (8 upper + 8 lower) so DOM stays allocation-free at 60fps
            const makeCheckNode = (isHome) => {
                const g = svgEl('g', { opacity: 0 });
                g.append(
                    svgEl('circle', {
                        cx: 0,
                        cy: 0,
                        r: 12.5,
                        fill: isHome ? '#0b2420' : '#0d262b',
                        stroke: '#34d399',
                        'stroke-width': 2.6,
                    }),
                    svgEl('path', {
                        d: 'M-5 0.4 L-1.5 3.9 L5.6 -3.5',
                        stroke: '#6ee7b7',
                        'stroke-width': 2.3,
                        'stroke-linecap': 'round',
                        'stroke-linejoin': 'round',
                        fill: 'none',
                    })
                );
                nodesLayer.append(g);
                return g;
            };
            const sysPool = Array.from({ length: 8 }, () => makeCheckNode(false));
            const homePool = Array.from({ length: 8 }, () => makeCheckNode(true));

            // Map local act time (0..8.8s) to continuous beat camera position (0..5 beats):
            // 0.0-3.0s: cruise 0->3 beats (stamps 3 green checks)
            // 3.0-4.0s: ease-out 3->4 beats into anomaly peak
            // 4.0-6.5s: PAUSED at beat 4 while rewind arc sweeps & amber anomaly vanishes
            // 6.5-8.8s: smooth resume 4->5 beats (stamps fresh green check & cruises seamlessly into next act)
            function actBeatPosition(lt) {
                if (lt <= 3.0) {
                    return lt;
                }
                if (lt <= 4.0) {
                    const p = lt - 3.0;
                    return 3.0 + (1 - Math.pow(1 - p, 2.2));
                }
                if (lt <= 6.5) {
                    return 4.0;
                }
                const p = (lt - 6.5) / 2.3;
                return 4.0 + p * p * (3 - 2 * p);
            }

            let activeAct = -1;
            function syncActUi(actIndex, actProgress) {
                if (actIndex !== activeAct) {
                    activeAct = actIndex;
                    sec11Root.setAttribute('data-sec11-active-act', String(actIndex));
                    tabs.forEach((tab, idx) => {
                        const active = idx === actIndex;
                        tab.classList.toggle('is-active', active);
                        tab.setAttribute('aria-selected', active ? 'true' : 'false');
                    });
                    slides.forEach((slide, idx) => {
                        const active = idx === actIndex;
                        slide.classList.toggle('is-active', active);
                        slide.setAttribute('aria-hidden', active ? 'false' : 'true');
                    });
                }
                bars.forEach((bar, idx) => {
                    if (!bar) return;
                    const fill = idx === actIndex ? clamp01(actProgress) : 0;
                    bar.style.transform = `scaleX(${fill.toFixed(4)})`;
                });
            }

            function renderTimeline(tSec) {
                const cycleT = ((tSec % TOTAL_DUR) + TOTAL_DUR) % TOTAL_DUR;
                const act = cycleT < ACT_DUR ? 0 : 1;
                const lt = act === 0 ? cycleT : cycleT - ACT_DUR;
                const beatPos = actBeatPosition(lt); // 0..5 within this act
                const camWorldX = beatPos * STEP;

                syncActUi(act, lt / ACT_DUR);

                const targetY = act === 0 ? Y_SYS : Y_HOME;
                const warnY = targetY - ANOMALY_LIFT;
                const targetRail = act === 0 ? railSys : railHome;
                const calmRail = act === 0 ? railHome : railSys;
                const targetHead = act === 0 ? headSys : headHome;
                const calmHead = act === 0 ? headHome : headSys;
                const targetBadge = act === 0 ? badgeSys : badgeHome;
                const calmBadge = act === 0 ? badgeHome : badgeSys;

                // Drama phases during beat 3->4 and the pause window (lt 3.0..6.5s)
                const spikeGrow = smoothstep(3.0, 3.95, lt);
                const arcDraw = smoothstep(4.25, 5.15, lt);
                const warnFade = 1 - smoothstep(5.05, 5.8, lt);
                const healGrow = smoothstep(5.75, 6.35, lt);
                const arcFade = 1 - smoothstep(5.95, 6.45, lt);
                const sonarP = clamp01((lt - 5.1) / 1.15);

                const inAnomalyWindow = lt >= 3.0 && lt < 6.45;
                const anomalyActive = inAnomalyWindow && warnFade > 0.02;
                const beat4Healed = lt >= 6.2;

                // Update lane badge subtle status glow
                if (calmBadge) {
                    calmBadge.classList.remove('is-warn', 'is-recovered');
                }
                if (targetBadge) {
                    targetBadge.classList.toggle('is-warn', lt >= 3.45 && lt < 5.3);
                    targetBadge.classList.toggle('is-recovered', lt >= 5.3 && lt < 7.2);
                }

                // Screen x of beat 3 (safe checkpoint) and beat 4 (anomaly point)
                const b3X = PLAYHEAD_X + (3 * STEP - camWorldX);
                const b4X = PLAYHEAD_X + (4 * STEP - camWorldX);

                // Calm track rail always reaches cleanly to playhead
                if (calmRail) calmRail.setAttribute('x2', String(PLAYHEAD_X));
                if (calmHead) {
                    calmHead.setAttribute('cx', String(PLAYHEAD_X));
                    calmHead.setAttribute('cy', String(act === 0 ? Y_HOME : Y_SYS));
                    calmHead.setAttribute('fill', act === 0 ? '#34d399' : '#38bdf8');
                }

                // Affected track rail stops at beat 3 while anomaly is active (or while healing smoothly back to beat 4)
                let targetRailEnd = PLAYHEAD_X;
                if (lt >= 3.0 && lt < 5.75) {
                    targetRailEnd = Math.min(PLAYHEAD_X, b3X);
                } else if (lt >= 5.75 && lt < 6.35) {
                    targetRailEnd = b3X + (b4X - b3X) * healGrow;
                }
                if (targetRail) targetRail.setAttribute('x2', String(targetRailEnd));

                // Leading dot on affected track follows spike tip during climb, fades cleanly behind amber '!' node, then returns to rail
                if (targetHead) {
                    if (lt >= 3.0 && lt < 5.25) {
                        const headX = b3X + (b4X - b3X) * spikeGrow;
                        const headY = targetY - ANOMALY_LIFT * smoothstep(0.1, 0.95, spikeGrow);
                        const hideBehindWarn = 1 - smoothstep(3.45, 3.8, lt);
                        targetHead.setAttribute('cx', headX.toFixed(1));
                        targetHead.setAttribute('cy', headY.toFixed(1));
                        targetHead.setAttribute('fill', '#f59e0b');
                        targetHead.setAttribute('opacity', hideBehindWarn.toFixed(3));
                    } else {
                        targetHead.setAttribute('cx', String(Math.min(PLAYHEAD_X, targetRailEnd)));
                        targetHead.setAttribute('cy', String(targetY));
                        targetHead.setAttribute('fill', '#34d399');
                        targetHead.setAttribute('opacity', '1');
                    }
                }
                if (calmHead) {
                    const nearCalmBeat4 = lt >= 3.7 && lt < 6.75;
                    calmHead.setAttribute('opacity', nearCalmBeat4 ? '0' : '1');
                }

                // Render anomaly curve, amber node, rewind arc, and sonar pulse
                if (anomalyActive) {
                    const dSpike = `M ${b3X.toFixed(1)} ${targetY} C ${(b3X + 42).toFixed(1)} ${targetY}, ${(b3X + 68).toFixed(1)} ${warnY}, ${b4X.toFixed(1)} ${warnY}`;
                    spikePath.setAttribute('d', dSpike);
                    const approxLen = 140;
                    spikePath.setAttribute('stroke-dasharray', String(approxLen));
                    spikePath.setAttribute('stroke-dashoffset', String((1 - spikeGrow) * approxLen));
                    spikePath.setAttribute('opacity', (warnFade * 0.96).toFixed(3));

                    const warnPop = easeOutCubic(smoothstep(3.55, 4.05, lt));
                    const warnScale = warnPop * (0.7 + 0.3 * warnFade);
                    warnGroup.setAttribute('transform', `translate(${b4X.toFixed(1)}, ${warnY.toFixed(1)}) scale(${warnScale.toFixed(3)})`);
                    warnGroup.setAttribute('opacity', (warnPop * warnFade).toFixed(3));

                    warnAura.setAttribute('cx', b4X.toFixed(1));
                    warnAura.setAttribute('cy', warnY.toFixed(1));
                    warnAura.setAttribute('opacity', (warnPop * warnFade * 0.95).toFixed(3));
                } else {
                    spikePath.setAttribute('opacity', '0');
                    warnGroup.setAttribute('opacity', '0');
                    warnAura.setAttribute('opacity', '0');
                }

                // Rewind arc sweeping back from amber node to safe beat 3 checkpoint
                if (arcDraw > 0.01 && arcFade > 0.01) {
                    const ax1 = b4X;
                    const ay1 = warnY;
                    const ax2 = b3X + 8;
                    const ay2 = targetY - 15;
                    const cx1 = b4X - 24;
                    const cy1 = warnY - 46;
                    const cx2 = b3X + 34;
                    const cy2 = warnY - 42;
                    rewindArc.setAttribute('d', `M ${ax1.toFixed(1)} ${ay1.toFixed(1)} C ${cx1.toFixed(1)} ${cy1.toFixed(1)}, ${cx2.toFixed(1)} ${cy2.toFixed(1)}, ${ax2.toFixed(1)} ${ay2.toFixed(1)}`);
                    const arcLen = 185;
                    rewindArc.setAttribute('stroke-dasharray', String(arcLen));
                    rewindArc.setAttribute('stroke-dashoffset', ((1 - arcDraw) * arcLen).toFixed(1));
                    rewindArc.setAttribute('opacity', arcFade.toFixed(3));

                    const arrOp = smoothstep(0.82, 1.0, arcDraw) * arcFade;
                    rewindArrow.setAttribute('d', `M ${(ax2 - 8).toFixed(1)} ${(ay2 - 9).toFixed(1)} L ${ax2.toFixed(1)} ${ay2.toFixed(1)} L ${(ax2 + 10).toFixed(1)} ${(ay2 - 6).toFixed(1)}`);
                    rewindArrow.setAttribute('opacity', arrOp.toFixed(3));
                } else {
                    rewindArc.setAttribute('opacity', '0');
                    rewindArrow.setAttribute('opacity', '0');
                }

                // Expanding emerald sonar pulse + safe aura around beat 3 checkpoint
                if (lt >= 5.05 && lt < 6.45) {
                    safeAura.setAttribute('cx', b3X.toFixed(1));
                    safeAura.setAttribute('cy', String(targetY));
                    safeAura.setAttribute('opacity', (Math.sin(clamp01((lt - 5.05) / 1.35) * Math.PI) * 0.95).toFixed(3));

                    sonarRing.setAttribute('cx', b3X.toFixed(1));
                    sonarRing.setAttribute('cy', String(targetY));
                    sonarRing.setAttribute('r', (14 + sonarP * 32).toFixed(1));
                    sonarRing.setAttribute('opacity', ((1 - sonarP) * 0.9).toFixed(3));
                } else {
                    safeAura.setAttribute('opacity', '0');
                    sonarRing.setAttribute('opacity', '0');
                }

                // Fresh emerald heal line connecting beat 3 -> beat 4
                if (lt >= 5.75 && lt < 6.45) {
                    healLine.setAttribute('x1', b3X.toFixed(1));
                    healLine.setAttribute('y1', String(targetY));
                    healLine.setAttribute('x2', (b3X + (b4X - b3X) * healGrow).toFixed(1));
                    healLine.setAttribute('y2', String(targetY));
                    healLine.setAttribute('opacity', '1');
                } else {
                    healLine.setAttribute('opacity', '0');
                }

                // Position pooled green checkmark nodes for visible integer beats [-4 .. +5]
                const firstBeat = Math.floor(beatPos) - 4;
                for (let slot = 0; slot < sysPool.length; slot++) {
                    const beatIdx = firstBeat + slot;
                    const screenX = PLAYHEAD_X + (beatIdx * STEP - camWorldX);
                    const reached = beatPos >= beatIdx - 0.22;
                    const pop = reached ? easeOutCubic(clamp01((beatPos - (beatIdx - 0.22)) / 0.24)) : 0;

                    const placeNode = (el, y, hideForAnomaly, healPop) => {
                        if (!reached || screenX < -30 || screenX > PLAYHEAD_X + 18 || hideForAnomaly) {
                            el.setAttribute('opacity', '0');
                            return;
                        }
                        const sc = 0.65 + 0.35 * (healPop !== null ? healPop : pop);
                        const op = healPop !== null ? healPop : pop;
                        el.setAttribute('transform', `translate(${screenX.toFixed(1)}, ${y}) scale(${sc.toFixed(3)})`);
                        el.setAttribute('opacity', op.toFixed(3));
                    };

                    const sysIsBeat4 = act === 0 && beatIdx === 4;
                    const homeIsBeat4 = act === 1 && beatIdx === 4;
                    const healNodePop = smoothstep(6.05, 6.42, lt);

                    placeNode(
                        sysPool[slot],
                        Y_SYS,
                        sysIsBeat4 && !beat4Healed,
                        sysIsBeat4 && beat4Healed ? healNodePop : null
                    );
                    placeNode(
                        homePool[slot],
                        Y_HOME,
                        homeIsBeat4 && !beat4Healed,
                        homeIsBeat4 && beat4Healed ? healNodePop : null
                    );
                }
            }

            const prefersReduced = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
            let elapsed = 0;
            let lastTs = null;
            let rafId = null;
            let inView = true;

            function tick(ts) {
                rafId = null;
                if (lastTs !== null) {
                    elapsed = (elapsed + Math.min(0.08, (ts - lastTs) / 1000)) % TOTAL_DUR;
                }
                lastTs = ts;
                renderTimeline(elapsed);
                if (inView && !prefersReduced) {
                    rafId = requestAnimationFrame(tick);
                }
            }

            function startLoop() {
                if (prefersReduced || rafId !== null) return;
                lastTs = null;
                rafId = requestAnimationFrame(tick);
            }

            function stopLoop() {
                if (rafId !== null) {
                    cancelAnimationFrame(rafId);
                    rafId = null;
                }
                lastTs = null;
            }

            tabs.forEach((tab) => {
                tab.addEventListener('click', () => {
                    const targetAct = Number(tab.dataset.sec11ActTab) === 1 ? 1 : 0;
                    elapsed = targetAct * ACT_DUR + (prefersReduced ? 5.1 : 0.01);
                    renderTimeline(elapsed);
                });
            });

            if (prefersReduced) {
                elapsed = 5.1;
                renderTimeline(elapsed);
            } else if ('IntersectionObserver' in window) {
                const observer = new IntersectionObserver((entries) => {
                    inView = entries.some((e) => e.isIntersecting);
                    if (inView) {
                        startLoop();
                    } else {
                        stopLoop();
                    }
                }, { threshold: 0.1 });
                observer.observe(sec11Root);
                renderTimeline(0);
            } else {
                startLoop();
            }
        }
    }
}

// Kick off Hero 3D immediately if #hero-laptop-stage is already in DOM,
// so slow networks don't wait on synchronous uistack app.js before booting the 3D hero.
if (document.getElementById('hero-laptop-stage') && !heroInitStarted) {
    heroInitStarted = true;
    initHeroLaptop3d();
}

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', initPageInteractions);
} else {
    initPageInteractions();
}

function igl_show(fullSrc) {
    var iglmodal = document.getElementById('iglmodal');
    var iglmodalImg = document.getElementById('iglmodal-img');
    iglmodal.style.display = 'flex';
    iglmodalImg.src = fullSrc;
    iglmodalImg.onclick = function (event) {
        event.stopPropagation();
    };
}

function igl_hide() {
    document.getElementById('iglmodal').style.display = 'none';
}

async function initHeroLaptop3d() {
    const stageEl = document.getElementById('hero-laptop-stage');
    const sectionEl = document.getElementById('hero-section');
    if (!stageEl || !sectionEl || !stageEl.dataset.moduleUrl) {
        return;
    }

    let stage;
    try {
        const mod = await import(stageEl.dataset.moduleUrl);
        stage = mod.createLaptopStage(stageEl, {
            allowOrbit: true,
            showUsb: false,
            showToast: false,
            bootProfile: 'desktop',
            defaultYaw: 0.46,
            defaultPitch: 0.18,
            cameraDistance: 7.15,
            lookAtOffsetX: -1.35,
            lookAtY: 0.72,
            gridSize: 38,
            gridDivisions: 52,
            gridOpacity: 0.30,
            fogDensity: 0.055,
            desktopUrl: stageEl.dataset.desktopUrl || '/sc.webp',
            logoUrl: stageEl.dataset.logoUrl || '/logo.svg',
            heroWindows: [
                { url: '/images/hero-apps/driver-center.webp', x: 320, y: 36,  w: 465, h: 300 },
                { url: '/images/hero-apps/control-panel.webp', x: 355, y: 158, w: 465, h: 309 },
                { url: '/images/hero-apps/appearance.webp',    x: 745, y: 44,  w: 475, h: 320 },
                { url: '/images/hero-apps/transfers.webp',     x: 420, y: 438, w: 460, h: 290 },
                { url: '/images/hero-apps/terminal.webp',      x: 765, y: 452, w: 475, h: 236 },
                { url: '/images/hero-apps/steam.webp',         x: 575, y: 196, w: 525, h: 305 },
            ],
        });
        stageEl.classList.add('is-ready');
    } catch {
        return;
    }

    const reducedMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const DURATION = 9800;
    let progress = reducedMotion ? 1 : 0;
    let playing = !reducedMotion;
    let startTime = performance.now();
    let inView = true;
    let rafId = null;

    if (reducedMotion) {
        stage.setProgress(1);
    }

    function ensureLoop() {
        if (rafId !== null) {
            return;
        }
        rafId = requestAnimationFrame(loop);
    }

    function loop(now) {
        rafId = null;
        if (playing) {
            progress = Math.min(1, (now - startTime) / DURATION);
            stage.setProgress(progress);
            if (progress >= 1) {
                playing = false;
            }
        }
        stage.render();
        if (inView || playing) {
            rafId = requestAnimationFrame(loop);
        }
    }

    const visObserver = new IntersectionObserver(entries => {
        inView = entries.some(e => e.isIntersecting);
        if (inView) {
            ensureLoop();
        }
    }, { threshold: 0.01 });
    visObserver.observe(sectionEl);

    // Drag to rotate + subtle pointer parallax on desktop
    let dragging = false;
    let lastX = 0;
    let lastY = 0;
    let dragYaw = 0;
    let dragPitch = 0;

    stageEl.addEventListener('pointerdown', e => {
        dragging = true;
        lastX = e.clientX;
        lastY = e.clientY;
        stageEl.setPointerCapture(e.pointerId);
        ensureLoop();
    });
    stageEl.addEventListener('pointermove', e => {
        if (!dragging) {
            return;
        }
        dragYaw = Math.max(-0.9, Math.min(0.7, dragYaw - (e.clientX - lastX) * 0.005));
        dragPitch = Math.max(-0.12, Math.min(0.45, dragPitch + (e.clientY - lastY) * 0.004));
        lastX = e.clientX;
        lastY = e.clientY;
        stage.setOrbitTarget(dragYaw, dragPitch);
    });
    const stopDrag = () => { dragging = false; };
    stageEl.addEventListener('pointerup', stopDrag);
    stageEl.addEventListener('pointercancel', stopDrag);

    ensureLoop();
}

function initTogoLaptop3d() {
    const stageEl = document.getElementById('togo-laptop-stage');
    const sectionEl = document.getElementById('togo-section');
    if (!stageEl || !sectionEl || !stageEl.dataset.moduleUrl) {
        return;
    }

    let initialized = false;
    const loadObserver = new IntersectionObserver(entries => {
        if (initialized || !entries.some(e => e.isIntersecting)) {
            return;
        }
        initialized = true;
        loadObserver.disconnect();
        mountTogoLaptop3d(stageEl, sectionEl);
    }, { rootMargin: '400px 0px' });

    loadObserver.observe(sectionEl);
}

async function mountTogoLaptop3d(stageEl, sectionEl) {
    let stage;
    try {
        const mod = await import(stageEl.dataset.moduleUrl);
        stage = mod.createLaptopStage(stageEl, {
            allowOrbit: true,
            desktopUrl: stageEl.dataset.desktopUrl || '/sc.webp',
            logoUrl: stageEl.dataset.logoUrl || '/logo.svg',
        });
        stageEl.classList.add('is-ready');
    } catch {
        // Keep static fallback screenshot visible if WebGL is unavailable
        return;
    }

    const reducedMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const DURATION = 5200;
    let progress = reducedMotion ? 1 : 0;
    let playing = false;
    let startTime = 0;
    let hasPlayed = reducedMotion;
    let inView = false;
    let rafId = null;

    if (reducedMotion) {
        stage.setProgress(1);
    }

    function startPlay() {
        playing = true;
        startTime = performance.now();
        ensureLoop();
    }

    function ensureLoop() {
        if (rafId !== null) {
            return;
        }
        rafId = requestAnimationFrame(loop);
    }

    function loop(now) {
        rafId = null;
        if (playing) {
            progress = Math.min(1, (now - startTime) / DURATION);
            stage.setProgress(progress);
            if (progress >= 1) {
                playing = false;
            }
        }
        stage.render();
        if (inView || playing) {
            rafId = requestAnimationFrame(loop);
        }
    }

    // Trigger opening animation once when section enters viewport
    const playObserver = new IntersectionObserver(entries => {
        if (entries.some(e => e.isIntersecting) && !hasPlayed) {
            hasPlayed = true;
            startPlay();
        }
    }, { threshold: 0.25 });
    playObserver.observe(sectionEl);

    // Pause WebGL render loop automatically when scrolled off-screen to save GPU & battery
    const visObserver = new IntersectionObserver(entries => {
        inView = entries.some(e => e.isIntersecting);
        if (inView) {
            ensureLoop();
        }
    }, { threshold: 0.01 });
    visObserver.observe(sectionEl);

    // Drag to inspect 3D angle
    let dragging = false;
    let lastX = 0;
    let lastY = 0;
    let dragYaw = 0;
    let dragPitch = 0;

    stageEl.addEventListener('pointerdown', e => {
        dragging = true;
        lastX = e.clientX;
        lastY = e.clientY;
        stageEl.setPointerCapture(e.pointerId);
        ensureLoop();
    });
    stageEl.addEventListener('pointermove', e => {
        if (!dragging) {
            return;
        }
        dragYaw = Math.max(-0.85, Math.min(0.85, dragYaw - (e.clientX - lastX) * 0.006));
        dragPitch = Math.max(-0.18, Math.min(0.55, dragPitch + (e.clientY - lastY) * 0.005));
        lastX = e.clientX;
        lastY = e.clientY;
        stage.setOrbitTarget(dragYaw, dragPitch);
    });
    const stopDrag = () => { dragging = false; };
    stageEl.addEventListener('pointerup', stopDrag);
    stageEl.addEventListener('pointercancel', stopDrag);

    const modeCards = sectionEl.querySelectorAll('[data-togo-mode]');
    const selectMode = card => {
        modeCards.forEach(c => c.classList.toggle('is-active', c === card));
        stage.setMode(card.dataset.togoMode);
        ensureLoop();
    };
    modeCards.forEach(card => {
        card.addEventListener('click', () => selectMode(card));
        card.addEventListener('keydown', e => {
            if (e.key === 'Enter' || e.key === ' ') {
                e.preventDefault();
                selectMode(card);
            }
        });
    });
}
