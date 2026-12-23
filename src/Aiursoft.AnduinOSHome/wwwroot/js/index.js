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

    // Section 10 stacked native windows: hover/focus/pill brings window topmost & syncs caption
    const stackRoot = document.querySelector('[data-sec10-stack]');
    if (stackRoot) {
        const wins = Array.from(stackRoot.querySelectorAll('[data-sec10-win]'));
        const section = stackRoot.closest('section');
        const pills = Array.from(section?.querySelectorAll('[data-sec10-pick]') || []);
        const capBox = section?.querySelector('.sec10-ed-caption');
        const capTitle = section?.querySelector('[data-sec10-cap-title]');
        const capDesc = section?.querySelector('[data-sec10-cap-desc]');
        let activeWin = stackRoot.querySelector('.sec10-win.is-front') || wins[wins.length - 1];

        const promote = win => {
            if (!win || win === activeWin) return;
            activeWin = win;
            const id = win.dataset.sec10Win;
            wins.forEach(w => w.classList.toggle('is-front', w === win));
            pills.forEach(p => p.classList.toggle('is-active', p.dataset.sec10Pick === id));
            if (capTitle && capDesc) {
                capBox?.classList.add('is-updating');
                window.setTimeout(() => {
                    capTitle.textContent = win.dataset.winTitle || '';
                    capDesc.textContent = win.dataset.winDesc || '';
                    capBox?.classList.remove('is-updating');
                }, 80);
            }
        };

        pills.forEach(pill => {
            const target = () => wins.find(w => w.dataset.sec10Win === pill.dataset.sec10Pick);
            pill.addEventListener('pointerenter', e => {
                if (e.pointerType === 'mouse' || e.pointerType === 'pen') promote(target());
            });
            pill.addEventListener('click', () => promote(target()));
        });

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
