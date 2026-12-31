(() => {
    'use strict';

    const root = document.querySelector('.aos-showcase');
    if (!root) return;

    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    const sections = root.querySelectorAll('[data-showcase-reveal]');
    let observer;

    function configureMotion() {
        observer?.disconnect();
        sections.forEach(el => el.classList.remove('aos-awaiting-reveal'));
        root.classList.remove('aos-motion');
        if (reducedMotion.matches || !('IntersectionObserver' in window)) return;

        observer = new IntersectionObserver(entries => {
            entries.forEach(entry => {
                if (!entry.isIntersecting) return;
                entry.target.classList.remove('aos-awaiting-reveal');
                observer.unobserve(entry.target);
            });
        }, { threshold: 0, rootMargin: '0px 0px 24px 0px' });

        root.classList.add('aos-motion');
        sections.forEach(el => {
            if (el.getBoundingClientRect().top > window.innerHeight) {
                el.classList.add('aos-awaiting-reveal');
                observer.observe(el);
            }
        });
    }

    root.querySelectorAll('a[href^="#"]').forEach(link => {
        link.addEventListener('click', event => {
            if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
            const targetId = link.getAttribute('href');
            if (!targetId || targetId.length < 2) return;
            const target = root.querySelector(targetId);
            if (target) {
                target.classList.remove('aos-awaiting-reveal');
                target.querySelectorAll('[data-showcase-reveal]').forEach(child => child.classList.remove('aos-awaiting-reveal'));
            }
        });
    });

    reducedMotion.addEventListener('change', configureMotion);
    configureMotion();

    // Right-side flyout detail drawer
    const drawer = root.querySelector('[data-sc-drawer]');
    const backdrop = root.querySelector('[data-sc-backdrop]');
    if (!drawer || !backdrop) return;

    const catEl = drawer.querySelector('[data-sc-drawer-cat]');
    const scopeEl = drawer.querySelector('[data-sc-drawer-scope]');
    const counterEl = drawer.querySelector('[data-sc-drawer-counter]');
    const bodyEl = drawer.querySelector('[data-sc-drawer-body]');
    const closeBtn = drawer.querySelector('[data-sc-drawer-close]');
    const prevBtn = drawer.querySelector('[data-sc-drawer-prev]');
    const nextBtn = drawer.querySelector('[data-sc-drawer-next]');

    // Primary ordered list of detail items (from ledger rows with data-detail-id)
    const primaryTriggers = Array.from(root.querySelectorAll('.sc-ledger-row[data-detail-id]'));
    const allTriggers = Array.from(root.querySelectorAll('[data-detail-id]'));
    const payloadMap = new Map();
    root.querySelectorAll('.sc-drawer-payload[data-payload-id]').forEach(el => {
        payloadMap.set(el.getAttribute('data-payload-id'), el);
    });

    let activeId = null;
    let lastFocused = null;

    function setExpandedState(id) {
        allTriggers.forEach(btn => {
            const isMatch = btn.getAttribute('data-detail-id') === id;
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

        const idx = primaryTriggers.findIndex(b => b.getAttribute('data-detail-id') === id);
        if (catEl) catEl.textContent = payload.getAttribute('data-category') || '';
        if (scopeEl) {
            const scope = payload.getAttribute('data-scope') || '';
            scopeEl.textContent = scope;
            scopeEl.hidden = !scope;
        }
        if (counterEl) {
            counterEl.textContent = idx >= 0 ? `${idx + 1} / ${primaryTriggers.length}` : '';
        }

        // Safely clone server-rendered nodes into drawer body
        bodyEl.replaceChildren();
        Array.from(payload.childNodes).forEach(node => {
            bodyEl.appendChild(node.cloneNode(true));
        });
        bodyEl.scrollTop = 0;

        const focusTargetKey = openerEl?.getAttribute?.('data-detail-focus');
        if (focusTargetKey) {
            const focusEl = bodyEl.querySelector(`[data-sc-focus-target="${CSS.escape(focusTargetKey)}"]`);
            if (focusEl) {
                requestAnimationFrame(() => {
                    focusEl.scrollIntoView({ block: 'start', behavior: 'instant' });
                });
            }
        }

        if (window.lucide && typeof window.lucide.createIcons === 'function') {
            window.lucide.createIcons({ root: bodyEl });
        }

        drawer.setAttribute('aria-hidden', 'false');
        drawer.classList.add('is-open');
        backdrop.classList.add('is-open');
        document.body.classList.add('sc-drawer-open');

        if (updateHash && window.history && typeof window.history.replaceState === 'function') {
            window.history.replaceState(null, '', `#detail-${id}`);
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
        document.body.classList.remove('sc-drawer-open');

        if (updateHash && window.location.hash.startsWith('#detail-') && window.history?.replaceState) {
            window.history.replaceState(null, '', window.location.pathname + window.location.search);
        }

        if (lastFocused && typeof lastFocused.focus === 'function') {
            lastFocused.focus({ preventScroll: true });
        }
    }

    function stepDetail(delta) {
        if (!activeId || primaryTriggers.length === 0) return;
        const idx = primaryTriggers.findIndex(b => b.getAttribute('data-detail-id') === activeId);
        const nextIdx = idx < 0 ? 0 : (idx + delta + primaryTriggers.length) % primaryTriggers.length;
        const nextBtnEl = primaryTriggers[nextIdx];
        const nextId = nextBtnEl.getAttribute('data-detail-id');
        openDetail(nextId, nextBtnEl);
    }

    allTriggers.forEach(trigger => {
        trigger.addEventListener('click', () => {
            const id = trigger.getAttribute('data-detail-id');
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

    // Deep link support (#detail-<id>)
    if (window.location.hash.startsWith('#detail-')) {
        const hashId = window.location.hash.slice('#detail-'.length);
        if (payloadMap.has(hashId)) {
            const matchingBtn = root.querySelector(`[data-detail-id="${CSS.escape(hashId)}"]`);
            openDetail(hashId, matchingBtn, false);
        }
    }
})();
