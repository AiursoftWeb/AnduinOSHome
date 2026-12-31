(() => {
    'use strict';

    const root = document.querySelector('.pro-experience');
    if (!root) return;

    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    const sections = root.querySelectorAll('[data-pro-reveal]');
    let observer;

    function configureMotion() {
        observer?.disconnect();
        sections.forEach(section => section.classList.remove('pro-awaiting-reveal'));
        root.classList.remove('pro-motion');
        if (reducedMotion.matches || !('IntersectionObserver' in window)) return;

        observer = new IntersectionObserver(entries => {
            entries.forEach(entry => {
                if (!entry.isIntersecting) return;
                entry.target.classList.remove('pro-awaiting-reveal');
                observer.unobserve(entry.target);
            });
        }, { threshold: 0, rootMargin: '0px 0px 24px 0px' });

        root.classList.add('pro-motion');
        sections.forEach(section => {
            // Content already on screen never flashes or waits for an animation.
            if (section.getBoundingClientRect().top > window.innerHeight) {
                section.classList.add('pro-awaiting-reveal');
                observer.observe(section);
            }
        });
    }

    // Keep native anchors and details usable without JavaScript.
    root.querySelectorAll('a[href^="#pro-"]').forEach(link => {
        link.addEventListener('click', event => {
            if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
            root.querySelector(link.getAttribute('href'))?.classList.remove('pro-awaiting-reveal');
        });
    });

    reducedMotion.addEventListener('change', configureMotion);
    configureMotion();

    // Expandable Official Support overview panel inside #pro-support
    const supportToggle = root.querySelector('[data-pro-support-toggle]');
    const supportPanel = root.querySelector('[data-pro-support-panel]');
    if (supportToggle && supportPanel) {
        supportToggle.addEventListener('click', () => {
            const expanded = supportToggle.getAttribute('aria-expanded') === 'true';
            const next = !expanded;
            supportToggle.setAttribute('aria-expanded', next ? 'true' : 'false');
            supportPanel.classList.toggle('is-open', next);
            supportPanel.setAttribute('aria-hidden', next ? 'false' : 'true');
            if (next) {
                supportPanel.removeAttribute('inert');
            } else {
                supportPanel.setAttribute('inert', '');
            }
        });
    }

    // One-click copy for Public Preview activation code
    root.querySelectorAll('[data-pro-copy-code]').forEach(copyBtn => {
        let resetTimer = null;
        const labelEl = copyBtn.querySelector('[data-pro-copy-label]');
        const statusEl = copyBtn.parentElement?.querySelector('[data-pro-copy-status]');
        const defaultLabel = copyBtn.getAttribute('data-label-copy') || labelEl?.textContent || 'Copy code';
        const copiedLabel = copyBtn.getAttribute('data-label-copied') || 'Copied';

        async function copyText(text) {
            if (navigator.clipboard && typeof navigator.clipboard.writeText === 'function') {
                try {
                    await navigator.clipboard.writeText(text);
                    return;
                } catch {
                    // Fall through to legacy selection copy when clipboard permission is denied.
                }
            }
            const textarea = document.createElement('textarea');
            textarea.value = text;
            textarea.setAttribute('readonly', '');
            textarea.style.position = 'fixed';
            textarea.style.opacity = '0';
            document.body.appendChild(textarea);
            textarea.select();
            const ok = document.execCommand('copy');
            document.body.removeChild(textarea);
            if (!ok) {
                throw new Error('Copy command failed');
            }
        }

        copyBtn.addEventListener('click', async () => {
            const code = copyBtn.getAttribute('data-pro-copy-code') || '';
            if (!code) return;
            try {
                await copyText(code);
                copyBtn.classList.add('is-copied');
                if (labelEl) labelEl.textContent = copiedLabel;
                if (statusEl) statusEl.textContent = copiedLabel;
                if (resetTimer) window.clearTimeout(resetTimer);
                resetTimer = window.setTimeout(() => {
                    copyBtn.classList.remove('is-copied');
                    if (labelEl) labelEl.textContent = defaultLabel;
                    if (statusEl) statusEl.textContent = '';
                }, 2200);
            } catch {
                // Keep text selectable even if clipboard permissions are blocked.
                const codeEl = copyBtn.parentElement?.querySelector('[data-pro-code-display]');
                if (codeEl && window.getSelection) {
                    const range = document.createRange();
                    range.selectNodeContents(codeEl);
                    const selection = window.getSelection();
                    selection?.removeAllRanges();
                    selection?.addRange(range);
                }
            }
        });
    });

    // Public Preview modal for Buy CTA during preview
    const buyModal = root.querySelector('[data-pro-modal]');
    const buyBackdrop = root.querySelector('[data-pro-modal-backdrop]');
    if (buyModal && buyBackdrop) {
        const buyCloseBtn = buyModal.querySelector('[data-pro-modal-close]');
        const buyJumpLink = buyModal.querySelector('[data-pro-modal-jump]');
        let lastBuyOpener = null;

        function openBuyModal(opener) {
            lastBuyOpener = opener || null;
            buyModal.setAttribute('aria-hidden', 'false');
            buyModal.classList.add('is-open');
            buyBackdrop.classList.add('is-open');
            document.body.classList.add('pro-modal-open');
            buyCloseBtn?.focus({ preventScroll: true });
        }

        function closeBuyModal(restoreFocus = true) {
            if (!buyModal.classList.contains('is-open')) return;
            buyModal.classList.remove('is-open');
            buyBackdrop.classList.remove('is-open');
            buyModal.setAttribute('aria-hidden', 'true');
            document.body.classList.remove('pro-modal-open');
            if (restoreFocus && lastBuyOpener && typeof lastBuyOpener.focus === 'function') {
                lastBuyOpener.focus({ preventScroll: true });
            }
        }

        root.querySelectorAll('[data-pro-buy-trigger]').forEach(btn => {
            btn.addEventListener('click', () => openBuyModal(btn));
        });
        buyCloseBtn?.addEventListener('click', () => closeBuyModal(true));
        buyBackdrop.addEventListener('click', () => closeBuyModal(true));
        buyModal.addEventListener('click', event => {
            if (event.target === buyModal) closeBuyModal(true);
        });
        buyJumpLink?.addEventListener('click', () => {
            closeBuyModal(false);
            root.querySelector('#pro-preview')?.classList.remove('pro-awaiting-reveal');
        });
        document.addEventListener('keydown', event => {
            if (event.key === 'Escape' && buyModal.classList.contains('is-open')) {
                event.preventDefault();
                closeBuyModal(true);
            }
        });
    }

    // Right-side flyout detail drawer for recovery & rollback architecture
    const drawer = root.querySelector('[data-pro-drawer]');
    const backdrop = root.querySelector('[data-pro-backdrop]');
    if (!drawer || !backdrop) return;

    const catEl = drawer.querySelector('[data-pro-drawer-cat]');
    const scopeEl = drawer.querySelector('[data-pro-drawer-scope]');
    const counterEl = drawer.querySelector('[data-pro-drawer-counter]');
    const bodyEl = drawer.querySelector('[data-pro-drawer-body]');
    const closeBtn = drawer.querySelector('[data-pro-drawer-close]');
    const prevBtn = drawer.querySelector('[data-pro-drawer-prev]');
    const nextBtn = drawer.querySelector('[data-pro-drawer-next]');

    const primaryTriggers = Array.from(root.querySelectorAll('.pro-ledger-row[data-pro-detail-id]'));
    const allTriggers = Array.from(root.querySelectorAll('[data-pro-detail-id]'));
    const payloadMap = new Map();
    root.querySelectorAll('.pro-drawer-payload[data-pro-payload-id]').forEach(el => {
        payloadMap.set(el.getAttribute('data-pro-payload-id'), el);
    });

    let activeId = null;
    let lastFocused = null;

    function setExpandedState(id) {
        allTriggers.forEach(btn => {
            const isMatch = btn.getAttribute('data-pro-detail-id') === id;
            if (btn.hasAttribute('aria-expanded')) {
                btn.setAttribute('aria-expanded', isMatch ? 'true' : 'false');
            }
        });
    }

    function openDetail(id, openerEl, updateHash = true) {
        const payload = payloadMap.get(id);
        if (!payload) return;

        if (openerEl) lastFocused = openerEl;
        activeId = id;
        setExpandedState(id);

        const idx = primaryTriggers.findIndex(b => b.getAttribute('data-pro-detail-id') === id);
        if (catEl) catEl.textContent = payload.getAttribute('data-category') || '';
        if (scopeEl) {
            const scope = payload.getAttribute('data-scope') || '';
            scopeEl.textContent = scope;
            scopeEl.hidden = !scope;
        }
        if (counterEl) {
            counterEl.textContent = idx >= 0 ? `${idx + 1} / ${primaryTriggers.length}` : '';
        }

        bodyEl.replaceChildren();
        Array.from(payload.childNodes).forEach(node => {
            bodyEl.appendChild(node.cloneNode(true));
        });
        bodyEl.scrollTop = 0;

        if (window.lucide && typeof window.lucide.createIcons === 'function') {
            window.lucide.createIcons({ root: bodyEl });
        }

        drawer.setAttribute('aria-hidden', 'false');
        drawer.classList.add('is-open');
        backdrop.classList.add('is-open');
        document.body.classList.add('pro-drawer-open');

        if (updateHash && window.history && typeof window.history.replaceState === 'function') {
            window.history.replaceState(null, '', `#pro-detail-${id}`);
        }

        closeBtn?.focus({ preventScroll: true });
    }

    function closeDetail(updateHash = true) {
        if (!activeId) return;
        activeId = null;
        setExpandedState(null);
        drawer.classList.remove('is-open');
        backdrop.classList.remove('is-open');
        drawer.setAttribute('aria-hidden', 'true');
        document.body.classList.remove('pro-drawer-open');

        if (updateHash && window.location.hash.startsWith('#pro-detail-') && window.history?.replaceState) {
            window.history.replaceState(null, '', window.location.pathname + window.location.search);
        }

        if (lastFocused && typeof lastFocused.focus === 'function') {
            lastFocused.focus({ preventScroll: true });
        }
    }

    function stepDetail(delta) {
        if (!activeId || primaryTriggers.length === 0) return;
        const idx = primaryTriggers.findIndex(b => b.getAttribute('data-pro-detail-id') === activeId);
        const nextIdx = idx < 0 ? 0 : (idx + delta + primaryTriggers.length) % primaryTriggers.length;
        const nextBtnEl = primaryTriggers[nextIdx];
        const nextId = nextBtnEl.getAttribute('data-pro-detail-id');
        openDetail(nextId, nextBtnEl);
    }

    allTriggers.forEach(trigger => {
        trigger.addEventListener('click', () => {
            const id = trigger.getAttribute('data-pro-detail-id');
            if (id) openDetail(id, trigger);
        });
    });

    closeBtn?.addEventListener('click', () => closeDetail());
    backdrop.addEventListener('click', () => closeDetail());
    prevBtn?.addEventListener('click', () => stepDetail(-1));
    nextBtn?.addEventListener('click', () => stepDetail(1));

    document.addEventListener('keydown', event => {
        if (!activeId) return;
        const isRtl = document.documentElement.dir === 'rtl' || getComputedStyle(root).direction === 'rtl';
        if (event.key === 'Escape') {
            event.preventDefault();
            closeDetail();
        } else if (event.key === 'ArrowLeft') {
            event.preventDefault();
            stepDetail(isRtl ? 1 : -1);
        } else if (event.key === 'ArrowRight') {
            event.preventDefault();
            stepDetail(isRtl ? -1 : 1);
        }
    });

    if (window.location.hash.startsWith('#pro-detail-')) {
        const hashId = window.location.hash.slice('#pro-detail-'.length);
        if (payloadMap.has(hashId)) {
            const matchingBtn = root.querySelector(`[data-pro-detail-id="${CSS.escape(hashId)}"]`);
            openDetail(hashId, matchingBtn, false);
        }
    }

    // Full-bleed 3D Pro Hero stage: LUKS2 passphrase unlock -> systemd boot logs -> serene NZ desktop -> USB data stream to SSD -> Offline Updater -> unplug & freeze
    async function initProHeroLaptop3d() {
        const stageEl = document.getElementById('pro-hero-laptop-stage');
        const sectionEl = document.getElementById('pro-hero-section');
        if (!stageEl || !sectionEl || !stageEl.dataset.moduleUrl) {
            return;
        }

        const DURATION = 19000;
        let progress = reducedMotion.matches ? 1 : 0;
        let playing = !reducedMotion.matches;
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
        const defaultYaw = isRtl ? -0.40 : 0.40;
        const lookAtOffsetX = isRtl ? 0.98 : -0.98;

        try {
            const mod = await import(stageEl.dataset.moduleUrl);
            stage = mod.createProLaptopStage(stageEl, {
                allowOrbit: true,
                defaultYaw,
                defaultPitch: 0.23,
                cameraDistance: 7.05,
                lookAtOffsetX,
                lookAtY: 0.70,
                gridSize: 40,
                gridDivisions: 54,
                gridOpacity: 0.26,
                fogDensity: 0.048,
                desktopUrl: stageEl.dataset.desktopUrl || '/images/pro/pro-desktop-nz.webp',
                logoUrl: stageEl.dataset.logoUrl || '/logo.svg',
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
            if (rafId !== null) return;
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

        if ('IntersectionObserver' in window) {
            const visObserver = new IntersectionObserver(entries => {
                inView = entries.some(e => e.isIntersecting);
                if (inView) {
                    ensureLoop();
                } else if (rafId !== null) {
                    cancelAnimationFrame(rafId);
                    rafId = null;
                }
            }, { threshold: 0.01 });
            visObserver.observe(sectionEl);
        }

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
            if (!dragging) return;
            dragYaw = Math.max(-0.85, Math.min(0.85, dragYaw - (e.clientX - lastX) * 0.005));
            dragPitch = Math.max(-0.14, Math.min(0.45, dragPitch + (e.clientY - lastY) * 0.004));
            lastX = e.clientX;
            lastY = e.clientY;
            stage.setOrbitTarget(dragYaw, dragPitch);
        });
        const stopDrag = () => { dragging = false; };
        stageEl.addEventListener('pointerup', stopDrag);
        stageEl.addEventListener('pointercancel', stopDrag);

        // Expose a clean read-only hook for automated keyframe capture / QA
        stageEl.__proHeroStage = {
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

    initProHeroLaptop3d();
})();
