// =====================================
//  Press Kit page — one-click copy UX
// =====================================

document.addEventListener('DOMContentLoaded', function () {
    var copiedLabel = document.querySelector('#press-loc-data span[data-key="copied"]')?.textContent?.trim() || 'Copied';
    var copyLabel = document.querySelector('#press-loc-data span[data-key="copy"]')?.textContent?.trim() || 'Copy';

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
