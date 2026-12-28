document.addEventListener('DOMContentLoaded', () => {
    function detectPlatform() {
        const detected = (navigator.userAgentData?.platform || navigator.platform || navigator.userAgent || '').toLowerCase();
        if (detected.includes('mac')) return 'macos';
        if ((detected.includes('linux') || detected.includes('x11')) && !detected.includes('android')) return 'linux';
        return 'windows';
    }

    const platformTabs = document.querySelectorAll('#platform-tabs [data-install-platform]');
    const platformBadge = document.getElementById('detected-platform-badge');
    const platformLabelMap = {
        windows: 'labelWindows',
        linux: 'labelLinux',
        macos: 'labelMacos',
        ventoy: 'labelVentoy'
    };

    function selectInstallPlatform(name) {
        const panels = document.querySelectorAll('.platform-panel');
        if (!panels.length) return;
        panels.forEach(panel => {
            panel.classList.toggle('show', panel.id === `panel-${name}`);
        });
        platformTabs.forEach(tab => {
            const active = tab.dataset.installPlatform === name;
            tab.classList.toggle('active', active);
            tab.setAttribute('aria-pressed', String(active));
        });
        if (platformBadge) {
            const labelKey = platformLabelMap[name];
            const label = labelKey ? platformBadge.dataset[labelKey] : '';
            if (label) platformBadge.textContent = label;
        }
    }

    platformTabs.forEach(button => button.addEventListener('click', () => {
        selectInstallPlatform(button.dataset.installPlatform);
    }));
    if (platformTabs.length) {
        selectInstallPlatform(detectPlatform());
    }

    const torrentTabs = document.querySelectorAll('#torrent-platform-tabs [data-torrent-platform]');
    function selectTorrentPlatform(button) {
        const name = button.dataset.torrentPlatform;
        document.querySelectorAll('.torrent-platform-panel').forEach(panel => {
            panel.classList.toggle('d-none', panel.id !== `torrent-panel-${name}`);
        });
        torrentTabs.forEach(tab => {
            const active = tab === button;
            tab.classList.toggle('active', active);
            tab.setAttribute('aria-pressed', String(active));
        });
    }
    torrentTabs.forEach(button => button.addEventListener('click', () => selectTorrentPlatform(button)));
    if (torrentTabs.length) {
        const button = document.querySelector(`#torrent-platform-tabs [data-torrent-platform="${detectPlatform()}"]`);
        if (button) selectTorrentPlatform(button);
    }

    function openDisclosureForHash(hash) {
        if (!hash || hash.length < 2) return;
        const target = document.getElementById(hash.slice(1));
        if (target && target.tagName === 'DETAILS') {
            target.open = true;
        }
    }
    openDisclosureForHash(window.location.hash);
    window.addEventListener('hashchange', () => openDisclosureForHash(window.location.hash));
    document.querySelectorAll('a[href^="#"]').forEach(link => {
        link.addEventListener('click', () => openDisclosureForHash(link.getAttribute('href')));
    });

    const modal = document.getElementById('torrent-screenshot-modal');
    const preview = document.getElementById('torrent-screenshot-preview');
    if (modal && preview) {
        modal.addEventListener('show.bs.modal', event => {
            preview.src = event.relatedTarget?.dataset.torrentImage || '';
            preview.alt = event.relatedTarget?.dataset.torrentAlt || '';
        });
        modal.addEventListener('hidden.bs.modal', () => {
            preview.src = '';
            preview.alt = '';
        });
    }

    async function copyTextToClipboard(text) {
        if (navigator.clipboard && window.isSecureContext) {
            await navigator.clipboard.writeText(text);
            return;
        }
        const textarea = document.createElement('textarea');
        textarea.value = text;
        textarea.setAttribute('readonly', '');
        textarea.style.position = 'fixed';
        textarea.style.opacity = '0';
        document.body.appendChild(textarea);
        textarea.select();
        document.execCommand('copy');
        document.body.removeChild(textarea);
    }

    document.querySelectorAll('[data-thankyou-copy-code]').forEach(button => {
        let resetTimer = null;
        button.addEventListener('click', async () => {
            const code = button.dataset.thankyouCopyCode || '';
            const copied = button.dataset.labelCopied || 'Copied!';
            const copy = button.dataset.labelCopy || 'Copy';
            if (!code) return;
            try {
                await copyTextToClipboard(code);
                button.textContent = copied;
                if (resetTimer) window.clearTimeout(resetTimer);
                resetTimer = window.setTimeout(() => { button.textContent = copy; }, 2000);
            } catch {
                // Keep text selectable when clipboard access is denied.
            }
        });
    });

    const downloadUrl = document.getElementById('thankyou-download-data')?.dataset.url;
    if (downloadUrl) setTimeout(() => { window.location.href = downloadUrl; }, 1000);
});
