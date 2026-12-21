//=====================================
//         The Image Gallery
//=====================================
document.addEventListener('DOMContentLoaded', (() => {
    document.querySelectorAll('img[gallery]').forEach(x => {
        x.addEventListener('click', function () {
            igl_show(this)
        });
    });
}));

function igl_show(img) {
    var iglmodal = document.getElementById('iglmodal');
    var iglmodalImg = document.getElementById('iglmodal-img');
    iglmodal.style.display = 'flex';
    iglmodalImg.src = img.src.replace('_comp', '').replace('.webp', '.png');
    iglmodalImg.onclick = function (event) {
        event.stopPropagation();
    };
}

function igl_hide() {
    document.getElementById('iglmodal').style.display = 'none';
}

document.addEventListener('DOMContentLoaded', () => {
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

    initTogoLaptop3d();
});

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
    const DURATION = 4800;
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

    document.getElementById('togo-replay-btn')?.addEventListener('click', () => {
        hasPlayed = true;
        startPlay();
    });
    document.getElementById('togo-reset-btn')?.addEventListener('click', () => {
        dragYaw = 0;
        dragPitch = 0;
        stage.setOrbitTarget(0, 0);
        ensureLoop();
    });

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
