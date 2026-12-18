// Show/hide password toggle. Click any [data-toggle-password] button.
document.addEventListener('click', function (e) {
    var btn = e.target.closest ? e.target.closest('[data-toggle-password]') : null;
    if (!btn) return;
    var selector = btn.getAttribute('data-toggle-password');
    var input = selector ? document.querySelector(selector) : btn.parentElement.querySelector('input');
    if (!input) return;
    var show = input.type === 'password';
    input.type = show ? 'text' : 'password';
    var icon = btn.querySelector('i');
    if (icon) {
        icon.classList.toggle('bi-eye', !show);
        icon.classList.toggle('bi-eye-slash', show);
    }
    btn.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
    btn.setAttribute('title', show ? 'Hide password' : 'Show password');
    btn.setAttribute('aria-pressed', show ? 'true' : 'false');
});
