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
})();
