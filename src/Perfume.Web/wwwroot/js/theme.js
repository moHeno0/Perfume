(function () {
    var root = document.documentElement;
    var meta = document.querySelector('meta[name="theme-color"]');
    var colors = { light: '#f6f3ee', dark: '#0b0a09' };

    function apply(theme) {
        root.setAttribute('data-bs-theme', theme);
        if (meta) meta.setAttribute('content', colors[theme]);
    }

    apply(root.getAttribute('data-bs-theme') || 'light');

    document.querySelectorAll('[data-theme-toggle]').forEach(function (btn) {
        btn.addEventListener('click', function () {
            var next = root.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
            apply(next);
            try { localStorage.setItem('pf-theme', next); } catch (e) { /* ignore */ }
        });
    });
})();
