// =====================================
//  HistoryBuilds page — download links
// =====================================

let languageMap = {};

function getLocalizedHistoryText(key, fallback) {
    const element = document.querySelector(`#history-loc-data span[data-key="${key}"]`);
    return element?.textContent?.trim() || fallback;
}

document.addEventListener('DOMContentLoaded', function () {
    // Read the language map from the hidden element (single source of truth)
    var langDataEl = document.getElementById('history-lang-data');
    if (langDataEl) {
        try {
            languageMap = JSON.parse(langDataEl.dataset.allLanguages || '{}');
        } catch (e) {
            console.error('Failed to parse history language data', e);
        }
    }

    // Lazy populate language selects when accordion body opens
    var historyAccordion = document.getElementById('historyAccordion');
    if (historyAccordion) {
        historyAccordion.addEventListener('shown.bs.collapse', function (event) {
            var collapseEl = event.target;
            var container = collapseEl.querySelector('.history-download-container');
            if (!container) return;

            var langSelect = container.querySelector('.history-lang-select');
            // Only populate if not already populated
            if (langSelect && langSelect.options.length === 0) {
                populateLanguageSelect(langSelect, container);
                // Auto-render for the first language
                langSelect.dispatchEvent(new Event('change'));
            }
        });
    }

    // Wire up change events on all language selects (even future ones)
    document.addEventListener('change', function (event) {
        if (event.target.classList.contains('history-lang-select')) {
            var select = event.target;
            var container = select.closest('.history-download-container');
            if (container) {
                renderDownloadLinks(container, select.value);
            }
        }
    });

    initLifecycleGantt();
});

function initLifecycleGantt() {
    var gantt = document.getElementById('release-lifecycle-gantt');
    if (!gantt) return;

    // 1. Refresh the "Today" vertical indicator using the visitor's current date
    var startStr = gantt.dataset.timelineStart;
    var endStr = gantt.dataset.timelineEnd;
    if (startStr && endStr) {
        var startMs = Date.parse(startStr + 'T00:00:00Z');
        var endMs = Date.parse(endStr + 'T00:00:00Z');
        var now = new Date();
        var todayUtcMs = Date.UTC(now.getFullYear(), now.getMonth(), now.getDate());
        if (endMs > startMs) {
            var pct = Math.max(0, Math.min(100, ((todayUtcMs - startMs) / (endMs - startMs)) * 100));
            gantt.querySelectorAll('[data-gantt-today-marker]').forEach(function (el) {
                el.style.left = pct.toFixed(3) + '%';
            });
            var currentYear = String(now.getFullYear());
            gantt.querySelectorAll('[data-gantt-year]').forEach(function (cell) {
                cell.classList.toggle('is-current-year', cell.dataset.ganttYear === currentYear);
            });
            gantt.querySelectorAll('[data-gantt-year-col]').forEach(function (col) {
                col.classList.toggle('is-current-year', col.dataset.ganttYearCol === currentYear);
            });
        }
    }

    // 2. Interactive floating popover on hover / focus
    var popover = document.createElement('div');
    popover.className = 'gantt-popover';
    popover.setAttribute('role', 'tooltip');
    document.body.appendChild(popover);

    function showPopover(bar) {
        popover.textContent = '';

        var head = document.createElement('div');
        head.className = 'gantt-popover-head';
        var title = document.createElement('span');
        title.className = 'gantt-popover-title';
        title.textContent = 'AnduinOS ' + (bar.dataset.latest || bar.dataset.version || '');
        var badge = document.createElement('span');
        badge.className = 'badge ' + (bar.classList.contains('gantt-bar--eol') ? 'bg-secondary' : 'bg-primary');
        badge.textContent = bar.dataset.status || '';
        head.appendChild(title);
        head.appendChild(badge);
        popover.appendChild(head);

        var sub = document.createElement('div');
        sub.className = 'gantt-popover-sub';
        sub.textContent = bar.dataset.codename || '';
        popover.appendChild(sub);

        var dl = document.createElement('dl');
        dl.className = 'gantt-popover-grid';
        var rows = [
            [getLocalizedHistoryText('released', 'Release Date'), bar.dataset.released || '—'],
            [getLocalizedHistoryText('support-until', 'End of Standard Support'), bar.dataset.supportEnd || '—'],
            [getLocalizedHistoryText('ubuntu-base', 'Ubuntu Base'), bar.dataset.ubuntu || '—'],
            [getLocalizedHistoryText('kernel', 'Kernel'), bar.dataset.kernel || '—'],
            [getLocalizedHistoryText('gnome', 'GNOME'), bar.dataset.gnome || '—']
        ];
        rows.forEach(function (pair) {
            var dt = document.createElement('dt');
            dt.textContent = pair[0];
            var dd = document.createElement('dd');
            dd.textContent = pair[1];
            dl.appendChild(dt);
            dl.appendChild(dd);
        });
        popover.appendChild(dl);

        var hint = document.createElement('div');
        hint.className = 'gantt-popover-hint';
        hint.textContent = getLocalizedHistoryText('click-to-jump', 'Click to jump to downloads');
        popover.appendChild(hint);

        popover.classList.add('is-visible');
        positionPopover(bar);
    }

    function positionPopover(bar) {
        var rect = bar.getBoundingClientRect();
        var popRect = popover.getBoundingClientRect();
        var pad = 12;
        var left = rect.left + rect.width / 2 - popRect.width / 2;
        left = Math.max(pad, Math.min(window.innerWidth - popRect.width - pad, left));
        var top = rect.top - popRect.height - 10;
        if (top < pad) {
            top = rect.bottom + 10;
        }
        popover.style.left = Math.round(left) + 'px';
        popover.style.top = Math.round(top) + 'px';
    }

    function hidePopover() {
        popover.classList.remove('is-visible');
    }

    // 3. Click bar -> smoothly scroll to its download card and expand archived 1.x accordions
    gantt.querySelectorAll('[data-gantt-bar]').forEach(function (bar) {
        bar.addEventListener('mouseenter', function () { showPopover(bar); });
        bar.addEventListener('focus', function () { showPopover(bar); });
        bar.addEventListener('mouseleave', hidePopover);
        bar.addEventListener('blur', hidePopover);
        bar.addEventListener('click', function () {
            hidePopover();
            var targetId = bar.dataset.targetCard;
            var card = targetId ? document.getElementById(targetId) : null;
            if (!card) return;

            var collapseId = bar.dataset.collapseId;
            if (collapseId) {
                var collapseEl = document.getElementById(collapseId);
                if (collapseEl && !collapseEl.classList.contains('show') && window.bootstrap && window.bootstrap.Collapse) {
                    window.bootstrap.Collapse.getOrCreateInstance(collapseEl).show();
                }
            }

            card.scrollIntoView({ behavior: 'smooth', block: 'center' });
            card.classList.remove('gantt-jump-highlight');
            void card.offsetWidth;
            card.classList.add('gantt-jump-highlight');
        });
    });

    window.addEventListener('scroll', hidePopover, { passive: true });
}

function populateLanguageSelect(selectEl, container) {
    var allowedCodes = (container.dataset.languages || '').split(',').filter(Boolean);

    if (allowedCodes.length === 0) {
        // Fallback: show all languages
        allowedCodes = Object.keys(languageMap);
    }

    selectEl.innerHTML = '';
    allowedCodes.forEach(function (code) {
        var name = languageMap[code] || code;
        var opt = document.createElement('option');
        opt.value = code;
        opt.textContent = name;
        selectEl.appendChild(opt);
    });

    // Select the first language by default
    if (allowedCodes.length > 0) {
        selectEl.value = allowedCodes[0];
    }
}

function renderDownloadLinks(container, langCode) {
    var linksDiv = container.querySelector('.history-download-links');
    if (!linksDiv) return;

    var version = container.dataset.version;
    var latest  = container.dataset.latest;
    var singleIso = container.dataset.singleIso === 'true';

    linksDiv.innerHTML = '';

    var base;
    if (singleIso) {
        base = 'https://download.anduinos.com/' + version + '/' + latest + '/AnduinOS-' + latest;
    } else {
        base = 'https://download.anduinos.com/' + version + '/' + latest + '/AnduinOS-' + latest + '-' + langCode;
    }

    var providesIso = container.dataset.providesIso === 'true';

    // ISO button
    if (providesIso) {
        appendLink(linksDiv, base + '.iso', getLocalizedHistoryText('iso', 'ISO'), 'btn-primary');
    }

    // Torrent button
    appendLink(linksDiv, base + '.torrent', getLocalizedHistoryText('torrent', 'Torrent'),
        providesIso ? 'btn-outline-primary' : 'btn-primary');

    // Checksum button
    appendLink(linksDiv, base + '.sha256', getLocalizedHistoryText('checksum', 'Checksum'), 'btn-outline-primary');
}

function appendLink(container, href, label, btnClass) {
    var a = document.createElement('a');
    a.href      = href;
    a.target    = '_blank';
    a.className = 'btn btn-lg btn-pill ' + btnClass;
    a.textContent = label;
    a.addEventListener('click', function (e) {
        setTimeout(function () {
            top.location.href = '/thankyou.html';
        }, 500);
    });
    container.appendChild(a);
}
