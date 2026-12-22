const form = document.getElementById('refresh-statistics-form');
const button = document.getElementById('refresh-statistics-button');
const label = document.getElementById('refresh-statistics-label');
const initialLabel = label.textContent;

form.addEventListener('submit', event => {
    if (button.disabled) {
        event.preventDefault();
        return;
    }

    button.disabled = true;
    form.setAttribute('aria-busy', 'true');
    label.textContent = 'Odświeżanie…';
});

window.addEventListener('pageshow', () => {
    button.disabled = false;
    form.removeAttribute('aria-busy');
    label.textContent = initialLabel;
});
