document.addEventListener('DOMContentLoaded', () => {
    const select = document.getElementById('billerSelect');
    const input = document.getElementById('accountInput');
    const formText = document.getElementById('formatHelp');
    if (!select || !input) return;

    const patterns = {
        network: { placeholder: 'Phone number (no leading 0)', help: 'Digits only, no leading 0 (e.g. 712345678)' },
        electricity: { placeholder: 'EL-123-456-789', help: 'Format: EL-123-456-789' },
        water: { placeholder: 'WT-123-456-789', help: 'Format: WT-123-456-789' },
        gas: { placeholder: 'GS-123-456-789', help: 'Format: GS-123-456-789' },
        transport: { placeholder: 'TR-123-456', help: 'Example: TR-123-456' }
    };

    select.addEventListener('change', () => {
        const opt = select.options[select.selectedIndex];
        if (!opt || !opt.value) {
            input.disabled = true;
            input.value = '';
            input.placeholder = 'Select a biller first';
            formText.textContent = 'Select a biller to see format rules.';
            return;
        }
        input.disabled = false;

        const rawServiceType = opt.textContent.match(/\(([^)]+)\)\s*$/);
        const svc = rawServiceType ? rawServiceType[1].trim().toLowerCase() : '';
        const pattern = patterns[svc];
        if (pattern) {
            input.placeholder = pattern.placeholder;
            formText.textContent = pattern.help;
        } else {
            input.placeholder = 'Enter account/reference';
            formText.textContent = 'No specific pattern.';
        }
    });
});