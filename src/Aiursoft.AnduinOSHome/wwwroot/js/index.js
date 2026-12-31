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
        const dotsPattern = sec11Root.querySelector('[data-sec11-dots]');
        const fxLayer = sec11Root.querySelector('[data-sec11-fx-layer]');
        const nodesLayer = sec11Root.querySelector('[data-sec11-nodes-layer]');

        if (fxLayer && nodesLayer) {
            const Y_SYS = 98;
            const Y_HOME = 236;
            const PLAYHEAD_X = 460;
            const STEP = 112;
            const ACT_DUR = 15.0;
            const TOTAL_DUR = ACT_DUR * 2;
            const ANOMALY_LIFT = 36;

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

            // Pool of 16 green checkmark node groups (8 upper + 8 lower) so DOM stays allocation-free at 60/120fps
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

            // Exact C2-continuous camera position over ACT_DUR = 15.0s (5.0 beats total, calm V = 0.50 beats/s = 56 px/s):
            // 0.0-6.6s:   steady constant cruise at 0.50 beats/s (0 -> 3.30 beats; stamps 3 calm green checks every 2.0s)
            // 6.6-9.4s:   cosine ease-out decel 0.50 -> 0 beats/s (3.30 -> 4.00 beats, zero jerk into stop)
            // 9.4-12.2s:  calm pause at beat 4.00 while rewind arc sweeps & amber anomaly dissolves cleanly
            // 12.2-13.8s: cosine ease-in accel 0 -> 0.50 beats/s (4.00 -> 4.40 beats)
            // 13.8-15.0s: steady constant cruise at 0.50 beats/s (4.40 -> 5.00 beats; seamless C2 wrap into next act!)
            function actBeatPosition(lt) {
                if (lt <= 6.6) {
                    return 0.5 * lt;
                }
                if (lt <= 9.4) {
                    const u = (lt - 6.6) / 2.8;
                    return 3.3 + 1.4 * (0.5 * u + Math.sin(Math.PI * u) / (2 * Math.PI));
                }
                if (lt <= 12.2) {
                    return 4.0;
                }
                if (lt <= 13.8) {
                    const u = (lt - 12.2) / 1.6;
                    return 4.0 + 0.8 * (0.5 * u - Math.sin(Math.PI * u) / (2 * Math.PI));
                }
                return 4.4 + 0.5 * (lt - 13.8);
            }

            // Exact De Casteljau cubic Bezier prefix [0..p] where x control points are uniformly spaced,
            // guaranteeing the growing curve tip is pixel-locked to PLAYHEAD_X with zero dasharray drift.
            function partialSCurve(x0, y0, x3, y3, p) {
                const x1 = x0 + (x3 - x0) / 3;
                const x2 = x0 + (2 * (x3 - x0)) / 3;
                const y1 = y0;
                const y2 = y3;
                const lerp = (a, b, t) => a + (b - a) * t;
                const ax = lerp(x0, x1, p), ay = lerp(y0, y1, p);
                const bx = lerp(x1, x2, p), by = lerp(y1, y2, p);
                const cx = lerp(x2, x3, p), cy = lerp(y2, y3, p);
                const dx = lerp(ax, bx, p), dy = lerp(ay, by, p);
                const ex = lerp(bx, cx, p), ey = lerp(by, cy, p);
                const fx = lerp(dx, ex, p), fy = lerp(dy, ey, p);
                return {
                    d: `M ${x0.toFixed(3)} ${y0.toFixed(3)} C ${ax.toFixed(3)} ${ay.toFixed(3)}, ${dx.toFixed(3)} ${dy.toFixed(3)}, ${fx.toFixed(3)} ${fy.toFixed(3)}`,
                    tipX: fx,
                    tipY: fy,
                };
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

                // Gently pan the subtle background dot grid in lockstep with camera motion
                if (dotsPattern) {
                    const dotShift = -((act * 5 * STEP + camWorldX) % 24);
                    dotsPattern.setAttribute('patternTransform', `translate(${dotShift.toFixed(3)}, 0)`);
                }

                const targetY = act === 0 ? Y_SYS : Y_HOME;
                const warnY = targetY - ANOMALY_LIFT;
                const targetRail = act === 0 ? railSys : railHome;
                const calmRail = act === 0 ? railHome : railSys;
                const targetHead = act === 0 ? headSys : headHome;
                const calmHead = act === 0 ? headHome : headSys;
                const targetBadge = act === 0 ? badgeSys : badgeHome;
                const calmBadge = act === 0 ? badgeHome : badgeSys;

                // Pixel-locked spike climb (beatPos 3.0..4.0), then calm pause choreography (lt 9.4..12.2s)
                const spikeGrow = clamp01(beatPos - 3.0);
                const arcDraw = smoothstep(9.75, 10.75, lt);
                const warnFade = 1 - smoothstep(10.65, 11.4, lt);
                const healGrow = smoothstep(11.3, 12.0, lt);
                const arcFade = 1 - smoothstep(11.55, 12.15, lt);
                const sonarP = clamp01((lt - 10.7) / 1.25);

                const inAnomalyWindow = beatPos >= 3.0 && lt < 12.15;
                const anomalyActive = inAnomalyWindow && warnFade > 0.01 && spikeGrow > 0.001;
                const beat4Healed = lt >= 11.85;

                // Update lane badge subtle status glow
                if (calmBadge) {
                    calmBadge.classList.remove('is-warn', 'is-recovered');
                }
                if (targetBadge) {
                    targetBadge.classList.toggle('is-warn', lt >= 8.2 && lt < 10.85);
                    targetBadge.classList.toggle('is-recovered', lt >= 10.85 && lt < 13.4);
                }

                // Exact subpixel screen x of beat 3 (safe checkpoint) and beat 4 (anomaly point)
                const b3X = PLAYHEAD_X + (3 * STEP - camWorldX);
                const b4X = PLAYHEAD_X + (4 * STEP - camWorldX);

                // Calm track rail always reaches cleanly to playhead
                if (calmRail) calmRail.setAttribute('x2', String(PLAYHEAD_X));
                if (calmHead) {
                    calmHead.setAttribute('cx', String(PLAYHEAD_X));
                    calmHead.setAttribute('cy', String(act === 0 ? Y_HOME : Y_SYS));
                    calmHead.setAttribute('fill', act === 0 ? '#34d399' : '#38bdf8');
                    const nearCalmBeat4 = beatPos >= 3.8 && lt < 12.55;
                    calmHead.setAttribute('opacity', nearCalmBeat4 ? '0' : '1');
                }

                // Affected track rail stops cleanly at beat 3 while anomaly is active, then heals smoothly to beat 4
                let targetRailEnd = PLAYHEAD_X;
                if (beatPos >= 3.0 && lt < 11.3) {
                    targetRailEnd = Math.min(PLAYHEAD_X, b3X);
                } else if (lt >= 11.3 && lt < 12.0) {
                    targetRailEnd = b3X + (b4X - b3X) * healGrow;
                }
                if (targetRail) targetRail.setAttribute('x2', targetRailEnd.toFixed(3));

                // Render anomaly curve, amber node, rewind arc, and sonar pulse
                if (anomalyActive) {
                    const seg = partialSCurve(b3X, targetY, b4X, warnY, spikeGrow);
                    spikePath.setAttribute('d', seg.d);
                    spikePath.removeAttribute('stroke-dasharray');
                    spikePath.removeAttribute('stroke-dashoffset');
                    spikePath.setAttribute('opacity', (warnFade * 0.96).toFixed(3));

                    const warnPop = easeOutCubic(smoothstep(0.82, 1.0, spikeGrow));
                    const warnScale = warnPop * (0.72 + 0.28 * warnFade);
                    warnGroup.setAttribute('transform', `translate(${b4X.toFixed(3)}, ${warnY.toFixed(3)}) scale(${warnScale.toFixed(3)})`);
                    warnGroup.setAttribute('opacity', (warnPop * warnFade).toFixed(3));

                    warnAura.setAttribute('cx', b4X.toFixed(3));
                    warnAura.setAttribute('cy', warnY.toFixed(3));
                    warnAura.setAttribute('opacity', (warnPop * warnFade * 0.95).toFixed(3));

                    if (targetHead) {
                        const hideBehindWarn = 1 - smoothstep(0.75, 0.94, spikeGrow);
                        targetHead.setAttribute('cx', seg.tipX.toFixed(3));
                        targetHead.setAttribute('cy', seg.tipY.toFixed(3));
                        targetHead.setAttribute('fill', '#f59e0b');
                        targetHead.setAttribute('opacity', (hideBehindWarn * warnFade).toFixed(3));
                    }
                } else {
                    spikePath.setAttribute('opacity', '0');
                    warnGroup.setAttribute('opacity', '0');
                    warnAura.setAttribute('opacity', '0');
                    if (targetHead) {
                        const hideDuringHealDone = lt >= 11.85 && lt < 12.55;
                        targetHead.setAttribute('cx', Math.min(PLAYHEAD_X, targetRailEnd).toFixed(3));
                        targetHead.setAttribute('cy', String(targetY));
                        targetHead.setAttribute('fill', '#34d399');
                        targetHead.setAttribute('opacity', hideDuringHealDone ? '0' : '1');
                    }
                }

                // Rewind arc sweeping back from amber node to safe beat 3 checkpoint
                if (arcDraw > 0.005 && arcFade > 0.005) {
                    const ax1 = b4X;
                    const ay1 = warnY;
                    const ax2 = b3X + 8;
                    const ay2 = targetY - 14;
                    const cx1 = b4X - 24;
                    const cy1 = warnY - 36;
                    const cx2 = b3X + 34;
                    const cy2 = warnY - 34;
                    rewindArc.setAttribute('d', `M ${ax1.toFixed(3)} ${ay1.toFixed(3)} C ${cx1.toFixed(3)} ${cy1.toFixed(3)}, ${cx2.toFixed(3)} ${cy2.toFixed(3)}, ${ax2.toFixed(3)} ${ay2.toFixed(3)}`);
                    const arcLen = 172;
                    rewindArc.setAttribute('stroke-dasharray', String(arcLen));
                    rewindArc.setAttribute('stroke-dashoffset', ((1 - arcDraw) * arcLen).toFixed(2));
                    rewindArc.setAttribute('opacity', arcFade.toFixed(3));

                    const arrOp = smoothstep(0.82, 1.0, arcDraw) * arcFade;
                    rewindArrow.setAttribute('d', `M ${(ax2 - 8).toFixed(3)} ${(ay2 - 9).toFixed(3)} L ${ax2.toFixed(3)} ${ay2.toFixed(3)} L ${(ax2 + 10).toFixed(3)} ${(ay2 - 6).toFixed(3)}`);
                    rewindArrow.setAttribute('opacity', arrOp.toFixed(3));
                } else {
                    rewindArc.setAttribute('opacity', '0');
                    rewindArrow.setAttribute('opacity', '0');
                }

                // Expanding emerald sonar pulse + safe aura around beat 3 checkpoint
                if (lt >= 10.65 && lt < 12.15) {
                    safeAura.setAttribute('cx', b3X.toFixed(3));
                    safeAura.setAttribute('cy', String(targetY));
                    safeAura.setAttribute('opacity', (Math.sin(clamp01((lt - 10.65) / 1.45) * Math.PI) * 0.95).toFixed(3));

                    sonarRing.setAttribute('cx', b3X.toFixed(3));
                    sonarRing.setAttribute('cy', String(targetY));
                    sonarRing.setAttribute('r', (14 + sonarP * 32).toFixed(2));
                    sonarRing.setAttribute('opacity', ((1 - sonarP) * 0.9).toFixed(3));
                } else {
                    safeAura.setAttribute('opacity', '0');
                    sonarRing.setAttribute('opacity', '0');
                }

                // Fresh emerald heal line connecting beat 3 -> beat 4
                if (lt >= 11.3 && lt < 12.15) {
                    healLine.setAttribute('x1', b3X.toFixed(3));
                    healLine.setAttribute('y1', String(targetY));
                    healLine.setAttribute('x2', (b3X + (b4X - b3X) * healGrow).toFixed(3));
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
                    const reached = beatPos >= beatIdx - 0.16;
                    const pop = reached ? easeOutCubic(clamp01((beatPos - (beatIdx - 0.16)) / 0.18)) : 0;

                    const placeNode = (el, y, hideForAnomaly, healPop) => {
                        if (!reached || screenX < -30 || screenX > PLAYHEAD_X + 18 || hideForAnomaly) {
                            el.setAttribute('opacity', '0');
                            return;
                        }
                        const sc = 0.65 + 0.35 * (healPop !== null ? healPop : pop);
                        const op = healPop !== null ? healPop : pop;
                        el.setAttribute('transform', `translate(${screenX.toFixed(3)}, ${y}) scale(${sc.toFixed(3)})`);
                        el.setAttribute('opacity', op.toFixed(3));
                    };

                    const sysIsBeat4 = act === 0 && beatIdx === 4;
                    const homeIsBeat4 = act === 1 && beatIdx === 4;
                    const healNodePop = smoothstep(11.75, 12.12, lt);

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
                    elapsed = (elapsed + Math.min(0.05, (ts - lastTs) / 1000)) % TOTAL_DUR;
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
                    elapsed = targetAct * ACT_DUR + (prefersReduced ? 10.65 : 0.01);
                    renderTimeline(elapsed);
                });
            });

            if (prefersReduced) {
                elapsed = 10.65;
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

    // Section 12: Auto-playing 2-act pure SVG performance cinema (Priority Waves -> Elastic Memory Shield)
    const sec12Root = document.querySelector('[data-sec12-root]');
    if (sec12Root) {
        const SVG_NS = 'http://www.w3.org/2000/svg';
        const tabs = Array.from(sec12Root.querySelectorAll('[data-sec12-act-tab]'));
        const slides = Array.from(sec12Root.querySelectorAll('[data-sec12-slide]'));
        const scenes = Array.from(sec12Root.querySelectorAll('[data-sec12-scene]'));
        const bars = [
            sec12Root.querySelector('[data-sec12-bar="0"]'),
            sec12Root.querySelector('[data-sec12-bar="1"]'),
        ];
        const s0ActiveBadge = sec12Root.querySelector('[data-sec12-s0-badge="active"]');
        const s0BgBadge = sec12Root.querySelector('[data-sec12-s0-badge="bg"]');
        const s1DeskBadge = sec12Root.querySelector('[data-sec12-s1-badge="desk"]');
        const s1MemBadge = sec12Root.querySelector('[data-sec12-s1-badge="mem"]');
        const dotsPattern = sec12Root.querySelector('[data-sec12-dots]');

        const calmWave = sec12Root.querySelector('[data-sec12-calm-wave]');
        const calmArea = sec12Root.querySelector('[data-sec12-calm-area]');
        const calmDot = sec12Root.querySelector('[data-sec12-calm-dot]');
        const bgWave = sec12Root.querySelector('[data-sec12-bg-wave]');
        const stormWave = sec12Root.querySelector('[data-sec12-storm-wave]');
        const stormArea = sec12Root.querySelector('[data-sec12-storm-area]');
        const bgDot = sec12Root.querySelector('[data-sec12-bg-dot]');
        const shieldLine = sec12Root.querySelector('[data-sec12-shield-line]');
        const loadBarsGroup = sec12Root.querySelector('[data-sec12-load-bars]');

        const memLayer = sec12Root.querySelector('[data-sec12-mem-layer]');
        const deskAura = sec12Root.querySelector('[data-sec12-desk-aura]');
        const deskPulse = sec12Root.querySelector('[data-sec12-desk-pulse]');
        const limitAura = sec12Root.querySelector('[data-sec12-limit-aura]');
        const limitLine = sec12Root.querySelector('[data-sec12-limit-line]');
        const compressCue = sec12Root.querySelector('[data-sec12-compress-cue]');
        const memMeter = sec12Root.querySelector('[data-sec12-mem-meter]');

        if (calmWave && bgWave && memLayer && loadBarsGroup) {
            const ACT_DUR = 13.0;
            const TOTAL_DUR = ACT_DUR * 2;

            const svgEl = (tag, attrs) => {
                const el = document.createElementNS(SVG_NS, tag);
                for (const [k, v] of Object.entries(attrs)) {
                    el.setAttribute(k, String(v));
                }
                return el;
            };
            const clamp01 = (v) => Math.max(0, Math.min(1, v));
            const cosEase = (a, b, x) => {
                const u = clamp01((x - a) / (b - a));
                return 0.5 - 0.5 * Math.cos(Math.PI * u);
            };

            // Pre-allocate 14 background load equalizer bars (zero GC at 60/120fps)
            const eqBars = Array.from({ length: 14 }, (_, idx) => {
                const rect = svgEl('rect', {
                    x: (60 + idx * 38).toFixed(1),
                    y: 248,
                    width: 14,
                    height: 0,
                    rx: 4,
                    fill: 'rgba(251, 113, 133, 0.16)',
                    opacity: 0,
                });
                loadBarsGroup.append(rect);
                return rect;
            });

            // Pre-allocate 4 app memory blocks + 1 runaway rogue block
            const makeMemBlock = (isRogue) => {
                const g = svgEl('g', { opacity: 0 });
                const rect = svgEl('rect', {
                    x: 0,
                    y: 112,
                    width: 0,
                    height: 66,
                    rx: 11,
                    fill: isRogue ? 'url(#sec12AppRogue)' : 'url(#sec12AppNormal)',
                    stroke: isRogue ? '#fb7185' : 'rgba(129, 140, 248, 0.55)',
                    'stroke-width': isRogue ? 2.2 : 1.5,
                });
                const stripes = svgEl('rect', {
                    x: 0,
                    y: 112,
                    width: 0,
                    height: 66,
                    rx: 11,
                    fill: 'url(#sec12CompressStripes)',
                    opacity: 0,
                });
                const topBar = svgEl('rect', {
                    x: 10,
                    y: 123,
                    width: 0,
                    height: 4,
                    rx: 2,
                    fill: isRogue ? 'rgba(254, 205, 211, 0.8)' : 'rgba(199, 210, 254, 0.55)',
                });
                const midBar = svgEl('rect', {
                    x: 10,
                    y: 134,
                    width: 0,
                    height: 3.5,
                    rx: 1.75,
                    fill: isRogue ? 'rgba(253, 164, 175, 0.45)' : 'rgba(148, 163, 184, 0.35)',
                });
                g.append(rect, stripes, topBar, midBar);
                memLayer.append(g);
                return { g, rect, stripes, topBar, midBar };
            };
            const appBlocks = Array.from({ length: 4 }, () => makeMemBlock(false));
            const rogueBlock = makeMemBlock(true);

            // Smooth midpoint-quadratic SVG path builder for silky organic waves
            function buildSmoothWave(xs, ys) {
                let d = `M ${xs[0].toFixed(2)} ${ys[0].toFixed(2)}`;
                for (let i = 1; i < xs.length - 1; i++) {
                    const mx = (xs[i] + xs[i + 1]) * 0.5;
                    const my = (ys[i] + ys[i + 1]) * 0.5;
                    d += ` Q ${xs[i].toFixed(2)} ${ys[i].toFixed(2)}, ${mx.toFixed(2)} ${my.toFixed(2)}`;
                }
                const last = xs.length - 1;
                d += ` T ${xs[last].toFixed(2)} ${ys[last].toFixed(2)}`;
                return d;
            }

            const SAMPLES = 48;
            const X_START = 28;
            const X_END = 592;
            const xs = Array.from({ length: SAMPLES }, (_, i) => X_START + ((X_END - X_START) * i) / (SAMPLES - 1));
            const calmYs = new Array(SAMPLES);
            const bgYs = new Array(SAMPLES);

            let activeAct = -1;
            function syncActUi(actIndex, actProgress) {
                if (actIndex !== activeAct) {
                    activeAct = actIndex;
                    sec12Root.setAttribute('data-sec12-active-act', String(actIndex));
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
                    scenes.forEach((scene, idx) => {
                        scene.classList.toggle('is-active', idx === actIndex);
                    });
                    [s0ActiveBadge, s0BgBadge].forEach((b) => b && b.classList.toggle('is-visible', actIndex === 0));
                    [s1DeskBadge, s1MemBadge].forEach((b) => b && b.classList.toggle('is-visible', actIndex === 1));
                }
                bars.forEach((bar, idx) => {
                    if (!bar) return;
                    const fill = idx === actIndex ? clamp01(actProgress) : 0;
                    bar.style.transform = `scaleX(${fill.toFixed(4)})`;
                });
            }

            function renderScene0(lt, globalT) {
                // Smooth C2 storm envelope: calm -> surge (2.2-4.2s) -> sustain (4.2-8.8s) -> subside (8.8-10.8s) -> calm
                const storm = cosEase(2.2, 4.2, lt) * (1 - cosEase(8.8, 10.8, lt));

                if (dotsPattern) {
                    const shift = -((globalT * 28) % 24);
                    dotsPattern.setAttribute('patternTransform', `translate(${shift.toFixed(3)}, 0)`);
                }

                // Upper Active Window lane: ALWAYS serene, silky, undisturbed regardless of storm!
                for (let i = 0; i < SAMPLES; i++) {
                    const u = i / (SAMPLES - 1);
                    const phase = u * 7.2 - globalT * 2.1;
                    calmYs[i] = 86 + Math.sin(phase) * 4.5 + Math.sin(phase * 0.5 + 1.1) * 1.8;
                }
                const calmD = buildSmoothWave(xs, calmYs);
                calmWave.setAttribute('d', calmD);
                calmArea.setAttribute('d', `${calmD} L ${X_END} 132 L ${X_START} 132 Z`);
                if (calmDot) {
                    calmDot.setAttribute('cy', calmYs[SAMPLES - 1].toFixed(2));
                }

                // Lower Background Load lane: calm ripple morphs into intense multi-harmonic storm surge
                for (let i = 0; i < SAMPLES; i++) {
                    const u = i / (SAMPLES - 1);
                    const edgeBell = Math.sin(Math.PI * clamp01((u - 0.04) / 0.92));
                    const calmRipple = Math.sin(u * 6.5 - globalT * 1.8) * 3.2;
                    const surge =
                        (Math.abs(Math.sin(u * 13.5 - globalT * 5.8)) * 42 +
                            Math.abs(Math.sin(u * 23.0 - globalT * 8.4 + 0.7)) * 22 +
                            Math.sin(u * 9.0 - globalT * 3.9) * 10) *
                        storm *
                        edgeBell;
                    bgYs[i] = 238 + calmRipple * (1 - storm * 0.5) - surge;
                }
                const bgD = buildSmoothWave(xs, bgYs);
                bgWave.setAttribute('d', bgD);
                bgWave.setAttribute('opacity', (1 - storm * 0.75).toFixed(3));
                stormWave.setAttribute('d', bgD);
                stormWave.setAttribute('opacity', storm.toFixed(3));
                stormArea.setAttribute('d', `${bgD} L ${X_END} 258 L ${X_START} 258 Z`);
                stormArea.setAttribute('opacity', (storm * 0.95).toFixed(3));

                if (bgDot) {
                    bgDot.setAttribute('cy', bgYs[SAMPLES - 1].toFixed(2));
                    bgDot.setAttribute('fill', storm > 0.35 ? '#fb7185' : '#818cf8');
                }
                if (shieldLine) {
                    shieldLine.setAttribute('opacity', (storm * 0.92).toFixed(3));
                }

                // Background equalizer bars pulse cleanly beneath the storm
                for (let i = 0; i < eqBars.length; i++) {
                    const h = (14 + Math.abs(Math.sin(globalT * 6.2 + i * 0.85)) * 48) * storm;
                    eqBars[i].setAttribute('y', (252 - h).toFixed(2));
                    eqBars[i].setAttribute('height', h.toFixed(2));
                    eqBars[i].setAttribute('opacity', (storm * 0.85).toFixed(3));
                }

                if (s0ActiveBadge) {
                    s0ActiveBadge.classList.toggle('is-safe', storm > 0.25);
                }
                if (s0BgBadge) {
                    s0BgBadge.classList.toggle('is-storm', storm > 0.3);
                }
            }

            function renderScene1(lt) {
                // Smooth C2 choreography across lt = 0..13.0s:
                // 0.0-3.6s: 4 app blocks smoothly appear and expand toward capacity
                // 3.9-5.8s: 3 idle blocks fold & compress cleanly into glowing cyan (~46% width)
                // 6.4-8.2s: rogue runaway block surges toward 100% red limit
                // 8.2-9.8s: desktop shield pulses emerald & rogue block cleanly dissolves away
                // 9.8-13.0s: calm, spacious equilibrium
                const openP = [
                    cosEase(0.15, 1.05, lt),
                    cosEase(0.85, 1.85, lt),
                    cosEase(1.65, 2.65, lt),
                    cosEase(2.45, 3.45, lt),
                ];
                const compress = cosEase(3.9, 5.7, lt);
                const rogueGrow = cosEase(6.4, 8.05, lt);
                const rogueDissolve = cosEase(8.35, 9.65, lt);
                const rogueLife = rogueGrow * (1 - rogueDissolve);

                const baseW = [106, 110, 112, 102];
                const compW = [48, 50, 50, 102]; // First 3 idle blocks compress; active 4th stays full!
                const gap = 7;
                let cursorX = 142;

                for (let i = 0; i < 4; i++) {
                    const isCompressedSlot = i < 3;
                    const c = isCompressedSlot ? compress : 0;
                    const targetW = baseW[i] + (compW[i] - baseW[i]) * c;
                    const w = targetW * openP[i];
                    const blk = appBlocks[i];
                    if (w < 1) {
                        blk.g.setAttribute('opacity', '0');
                        continue;
                    }
                    blk.g.setAttribute('opacity', openP[i].toFixed(3));
                    blk.rect.setAttribute('x', cursorX.toFixed(2));
                    blk.rect.setAttribute('width', w.toFixed(2));
                    blk.rect.setAttribute('fill', c > 0.45 ? 'url(#sec12AppCompressed)' : 'url(#sec12AppNormal)');
                    blk.rect.setAttribute('stroke', c > 0.45 ? 'rgba(56, 189, 248, 0.78)' : 'rgba(129, 140, 248, 0.55)');

                    blk.stripes.setAttribute('x', cursorX.toFixed(2));
                    blk.stripes.setAttribute('width', w.toFixed(2));
                    blk.stripes.setAttribute('opacity', (c * 0.9).toFixed(3));

                    const innerW = Math.max(0, w - 20);
                    blk.topBar.setAttribute('x', (cursorX + 10).toFixed(2));
                    blk.topBar.setAttribute('width', (innerW * 0.72).toFixed(2));
                    blk.midBar.setAttribute('x', (cursorX + 10).toFixed(2));
                    blk.midBar.setAttribute('width', (innerW * 0.46).toFixed(2));

                    cursorX += w + gap;
                }

                // Rogue runaway app block surges from right, then is cleanly isolated & dissolved
                const rogueW = 195 * rogueLife;
                if (rogueW > 1.5) {
                    const rx = cursorX;
                    rogueBlock.g.setAttribute('opacity', clamp01(rogueGrow * (1 - rogueDissolve * 1.05)).toFixed(3));
                    rogueBlock.rect.setAttribute('x', rx.toFixed(2));
                    rogueBlock.rect.setAttribute('width', rogueW.toFixed(2));
                    const innerW = Math.max(0, rogueW - 20);
                    rogueBlock.topBar.setAttribute('x', (rx + 10).toFixed(2));
                    rogueBlock.topBar.setAttribute('width', (innerW * 0.68).toFixed(2));
                    rogueBlock.midBar.setAttribute('x', (rx + 10).toFixed(2));
                    rogueBlock.midBar.setAttribute('width', (innerW * 0.42).toFixed(2));
                    cursorX += rogueW + gap;
                } else {
                    rogueBlock.g.setAttribute('opacity', '0');
                }

                // Compression chevron cue gently pulses above compressed blocks during compression
                const cueOp = Math.sin(clamp01((lt - 3.9) / 2.1) * Math.PI);
                if (compressCue) {
                    compressCue.setAttribute('opacity', (lt >= 3.9 && lt <= 6.0 ? cueOp * 0.95 : 0).toFixed(3));
                }

                // Desktop shield sonar pulse when isolating the runaway block
                const pulseP = clamp01((lt - 8.1) / 1.45);
                if (deskPulse) {
                    if (lt >= 8.1 && lt <= 9.55) {
                        deskPulse.setAttribute('r', (22 + pulseP * 34).toFixed(2));
                        deskPulse.setAttribute('opacity', ((1 - pulseP) * 0.92).toFixed(3));
                    } else {
                        deskPulse.setAttribute('opacity', '0');
                    }
                }
                if (deskAura) {
                    const boost = lt >= 7.8 && lt <= 9.9 ? Math.sin(clamp01((lt - 7.8) / 2.1) * Math.PI) * 0.55 : 0;
                    deskAura.setAttribute('opacity', (0.42 + boost).toFixed(3));
                }

                // Right-side capacity pressure indicator & bottom hairline meter
                const usedPx = Math.min(564, Math.max(96, cursorX - 38));
                const nearLimit = clamp01((usedPx - 455) / 95);
                if (limitAura) limitAura.setAttribute('opacity', (nearLimit * 0.9).toFixed(3));
                if (limitLine) {
                    limitLine.setAttribute('stroke', nearLimit > 0.35 ? 'rgba(251, 113, 133, 0.9)' : 'rgba(251, 113, 133, 0.32)');
                }
                if (memMeter) {
                    memMeter.setAttribute('width', usedPx.toFixed(2));
                    memMeter.setAttribute('fill', nearLimit > 0.45 ? '#fb7185' : (compress > 0.5 ? '#34d399' : '#38bdf8'));
                }

                if (s1DeskBadge) {
                    s1DeskBadge.classList.toggle('is-safe', lt >= 7.6 && lt <= 10.2);
                }
                if (s1MemBadge) {
                    s1MemBadge.classList.toggle('is-storm', nearLimit > 0.45);
                    s1MemBadge.classList.toggle('is-cool', lt >= 4.0 && lt <= 6.2);
                    s1MemBadge.classList.toggle('is-safe', lt >= 9.6);
                }
            }

            function renderAll(tSec) {
                const cycleT = ((tSec % TOTAL_DUR) + TOTAL_DUR) % TOTAL_DUR;
                const act = cycleT < ACT_DUR ? 0 : 1;
                const lt = act === 0 ? cycleT : cycleT - ACT_DUR;
                syncActUi(act, lt / ACT_DUR);
                if (act === 0) {
                    renderScene0(lt, tSec);
                } else {
                    renderScene1(lt);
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
                    elapsed = (elapsed + Math.min(0.05, (ts - lastTs) / 1000)) % TOTAL_DUR;
                }
                lastTs = ts;
                renderAll(elapsed);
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
                    const targetAct = Number(tab.dataset.sec12ActTab) === 1 ? 1 : 0;
                    elapsed = targetAct * ACT_DUR + (prefersReduced ? 5.6 : 0.01);
                    renderAll(elapsed);
                });
            });

            if (prefersReduced) {
                elapsed = 5.6;
                renderAll(elapsed);
            } else if ('IntersectionObserver' in window) {
                const observer = new IntersectionObserver((entries) => {
                    inView = entries.some((e) => e.isIntersecting);
                    if (inView) {
                        startLoop();
                    } else {
                        stopLoop();
                    }
                }, { threshold: 0.1 });
                observer.observe(sec12Root);
                renderAll(0);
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

    const reducedMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const DURATION = 9800;
    let progress = reducedMotion ? 1 : 0;
    let playing = !reducedMotion;
    let startTime = performance.now();
    let inView = true;
    let rafId = null;

    let stage;
    const fallbackTimer = window.setTimeout(() => {
        if (!sectionEl.classList.contains('is-3d-ready')) {
            sectionEl.classList.add('is-3d-fallback');
        }
    }, 1200);

    const isRtl = document.documentElement.dir === 'rtl' || getComputedStyle(sectionEl).direction === 'rtl';
    const defaultYaw = isRtl ? -0.46 : 0.46;
    const lookAtOffsetX = isRtl ? 1.35 : -1.35;

    try {
        const mod = await import(stageEl.dataset.moduleUrl);
        stage = mod.createLaptopStage(stageEl, {
            allowOrbit: true,
            showUsb: false,
            showToast: false,
            bootProfile: 'desktop',
            defaultYaw,
            defaultPitch: 0.18,
            cameraDistance: 7.15,
            lookAtOffsetX,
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
        window.clearTimeout(fallbackTimer);
        stage.setProgress(progress);
        stage.render();
        sectionEl.classList.remove('is-3d-fallback');
        stageEl.classList.add('is-ready');
        sectionEl.classList.add('is-3d-ready');

        const canvas = stageEl.querySelector('canvas');
        if (canvas) {
            canvas.addEventListener('webglcontextlost', () => {
                stageEl.classList.remove('is-ready');
                sectionEl.classList.remove('is-3d-ready');
                sectionEl.classList.add('is-3d-fallback');
            });
        }
    } catch {
        window.clearTimeout(fallbackTimer);
        sectionEl.classList.add('is-3d-fallback');
        return;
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
        const minYaw = isRtl ? -0.7 : -0.9;
        const maxYaw = isRtl ? 0.9 : 0.7;
        dragYaw = Math.max(minYaw, Math.min(maxYaw, dragYaw - (e.clientX - lastX) * 0.005));
        dragPitch = Math.max(-0.12, Math.min(0.45, dragPitch + (e.clientY - lastY) * 0.004));
        lastX = e.clientX;
        lastY = e.clientY;
        stage.setOrbitTarget(dragYaw, dragPitch);
    });
    const stopDrag = () => { dragging = false; };
    stageEl.addEventListener('pointerup', stopDrag);
    stageEl.addEventListener('pointercancel', stopDrag);

    stageEl.__heroStage = {
        isRtl,
        defaultYaw,
        lookAtOffsetX,
        setProgress(p) {
            playing = false;
            progress = p;
            stage.setProgress(p);
            stage.render();
        },
        render() {
            stage.render();
        }
    };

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
