// =======================================================
//  Press Kit page — copy UX, dual bio toggle & lightbox
// =======================================================

document.addEventListener('DOMContentLoaded', function () {
    var copiedLabel = document.querySelector('#press-loc-data span[data-key="copied"]')?.textContent?.trim() || 'Copied';
    var copyLabel = document.querySelector('#press-loc-data span[data-key="copy"]')?.textContent?.trim() || 'Copy';

    // 1. One-click copy (bio, preview code, media email, brand color HEX swatches)
    document.querySelectorAll('[data-press-copy-target], [data-press-copy-text]').forEach(function (btn) {
        btn.addEventListener('click', function () {
            var textToCopy = btn.dataset.pressCopyText || '';
            if (!textToCopy && btn.dataset.pressCopyTarget) {
                var target = document.getElementById(btn.dataset.pressCopyTarget);
                if (target) {
                    textToCopy = target.textContent.trim();
                }
            }
            if (!textToCopy) return;

            var labelSpan = btn.querySelector('[data-press-copy-label]');
            var defaultText = btn.dataset.pressDefaultLabel || (labelSpan ? labelSpan.textContent.trim() : copyLabel);
            btn.dataset.pressDefaultLabel = defaultText;

            function markCopied() {
                btn.classList.add('is-copied');
                if (labelSpan) {
                    labelSpan.textContent = copiedLabel;
                }
                clearTimeout(btn._copyTimer);
                btn._copyTimer = setTimeout(function () {
                    btn.classList.remove('is-copied');
                    if (labelSpan) {
                        labelSpan.textContent = defaultText;
                    }
                }, 1800);
            }

            if (navigator.clipboard && navigator.clipboard.writeText) {
                navigator.clipboard.writeText(textToCopy).then(markCopied).catch(function () {
                    fallbackCopy(textToCopy, markCopied);
                });
            } else {
                fallbackCopy(textToCopy, markCopied);
            }
        });
    });

    // 2. Short / Standard Bio switcher
    var bioTabs = Array.from(document.querySelectorAll('[data-press-bio-tab]'));
    var bioCopyBtn = document.getElementById('press-bio-copy-btn');
    if (bioTabs.length > 0 && bioCopyBtn) {
        bioTabs.forEach(function (tab) {
            tab.addEventListener('click', function () {
                var activePanelId = tab.dataset.pressBioTab;
                if (!activePanelId) return;
                bioTabs.forEach(function (other) {
                    var panelId = other.dataset.pressBioTab;
                    var isActive = other === tab;
                    other.classList.toggle('is-active', isActive);
                    other.setAttribute('aria-selected', isActive ? 'true' : 'false');
                    var panel = panelId ? document.getElementById(panelId) : null;
                    if (panel) {
                        panel.hidden = !isActive;
                    }
                });
                bioCopyBtn.dataset.pressCopyTarget = activePanelId;
            });
        });
    }

    // 3. Screenshot Lightbox (click to zoom, keyboard Escape / ArrowLeft / ArrowRight)
    var lightbox = document.getElementById('press-lightbox');
    var triggers = Array.from(document.querySelectorAll('[data-press-lightbox-src]'));
    if (lightbox && triggers.length > 0) {
        var imgEl = document.getElementById('press-lightbox-img');
        var titleEl = document.getElementById('press-lightbox-title');
        var metaEl = document.getElementById('press-lightbox-meta');
        var downloadEl = document.getElementById('press-lightbox-download');
        var prevBtn = document.getElementById('press-lightbox-prev');
        var nextBtn = document.getElementById('press-lightbox-next');
        var closeEls = lightbox.querySelectorAll('[data-press-lightbox-close]');
        var currentIndex = 0;
        var lastFocused = null;

        function renderIndex(index) {
            currentIndex = (index + triggers.length) % triggers.length;
            var t = triggers[currentIndex];
            var src = t.dataset.pressLightboxSrc || '';
            var title = t.dataset.pressLightboxTitle || '';
            var dim = t.dataset.pressLightboxDim || '';
            var downloadName = t.dataset.pressLightboxDownload || '';

            imgEl.src = src;
            imgEl.alt = title;
            titleEl.textContent = title;
            metaEl.textContent = (dim ? dim + ' · ' : '') + (currentIndex + 1) + ' / ' + triggers.length;
            downloadEl.href = src;
            if (downloadName) {
                downloadEl.setAttribute('download', downloadName);
            }
        }

        function openLightbox(index) {
            lastFocused = document.activeElement;
            renderIndex(index);
            lightbox.hidden = false;
            document.body.style.overflow = 'hidden';
            var closeBtn = lightbox.querySelector('button[data-press-lightbox-close]');
            if (closeBtn) closeBtn.focus();
        }

        function closeLightbox() {
            if (lightbox.hidden) return;
            lightbox.hidden = true;
            document.body.style.overflow = '';
            if (lastFocused && typeof lastFocused.focus === 'function') {
                lastFocused.focus();
            }
        }

        triggers.forEach(function (trigger, idx) {
            trigger.addEventListener('click', function () {
                openLightbox(idx);
            });
        });

        closeEls.forEach(function (el) {
            el.addEventListener('click', closeLightbox);
        });

        if (prevBtn) {
            prevBtn.addEventListener('click', function () {
                renderIndex(currentIndex - 1);
            });
        }
        if (nextBtn) {
            nextBtn.addEventListener('click', function () {
                renderIndex(currentIndex + 1);
            });
        }

        document.addEventListener('keydown', function (e) {
            if (lightbox.hidden) return;
            if (e.key === 'Escape') {
                e.preventDefault();
                closeLightbox();
            } else if (e.key === 'ArrowLeft') {
                e.preventDefault();
                renderIndex(currentIndex - 1);
            } else if (e.key === 'ArrowRight') {
                e.preventDefault();
                renderIndex(currentIndex + 1);
            }
        });
    }
});

function fallbackCopy(text, onSuccess) {
    var ta = document.createElement('textarea');
    ta.value = text;
    ta.setAttribute('readonly', '');
    ta.style.position = 'fixed';
    ta.style.opacity = '0';
    document.body.appendChild(ta);
    ta.select();
    try {
        if (document.execCommand('copy')) {
            onSuccess();
        }
    } finally {
        document.body.removeChild(ta);
    }
}
