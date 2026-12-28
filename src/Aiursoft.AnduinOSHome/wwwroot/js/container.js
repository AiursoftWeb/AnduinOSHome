document.addEventListener('DOMContentLoaded', () => {
    const command = 'sudo docker run -it aiursoft/anduinos bash';

    async function copyCommand() {
        if (navigator.clipboard && window.isSecureContext) {
            await navigator.clipboard.writeText(command);
            return;
        }
        const textarea = document.createElement('textarea');
        textarea.value = command;
        textarea.setAttribute('readonly', '');
        textarea.style.position = 'fixed';
        textarea.style.opacity = '0';
        document.body.appendChild(textarea);
        textarea.select();
        document.execCommand('copy');
        document.body.removeChild(textarea);
    }

    document.querySelectorAll('.container-copy-btn').forEach(button => {
        let resetTimer = null;
        button.addEventListener('click', async () => {
            try {
                await copyCommand();
                const icon = button.querySelector('i');
                if (icon) {
                    icon.className = 'fas fa-check text-success me-1';
                }
                button.classList.add('text-success');
                if (resetTimer) {
                    window.clearTimeout(resetTimer);
                }
                resetTimer = window.setTimeout(() => {
                    if (icon) {
                        icon.className = 'far fa-copy me-1';
                    }
                    button.classList.remove('text-success');
                }, 1800);
            } catch {
                // Keep command text selectable via user-select: all when clipboard is blocked.
            }
        });
    });
});
