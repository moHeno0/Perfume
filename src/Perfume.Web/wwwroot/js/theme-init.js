// Runs before first paint: applies the saved theme (or the system preference) to avoid a flash.
(function () {
    var root = document.documentElement;
    var saved = null;

    try { saved = localStorage.getItem('pf-theme'); } catch (e) { /* storage blocked */ }

    // Only trust the two known values; anything else (stale/corrupt) falls back to the system setting.
    var theme = (saved === 'light' || saved === 'dark')
        ? saved
        : (window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');

    root.setAttribute('data-bs-theme', theme);
    root.classList.add('js');
})();
