// Subtle 3D tilt on product cards (pointer devices only, respects reduced motion).
(function () {
    if (matchMedia('(prefers-reduced-motion: reduce)').matches || matchMedia('(hover: none)').matches) return;

    document.addEventListener('pointermove', function (e) {
        var card = e.target.closest && e.target.closest('.pf-card');
        if (!card) return;
        var r = card.getBoundingClientRect();
        var x = (e.clientX - r.left) / r.width;
        var y = (e.clientY - r.top) / r.height;
        card.style.setProperty('--ry', ((x - 0.5) * 10).toFixed(2) + 'deg');
        card.style.setProperty('--rx', ((0.5 - y) * 8).toFixed(2) + 'deg');
    });

    document.addEventListener('pointerleave', function (e) {
        if (e.target.classList && e.target.classList.contains('pf-card')) {
            e.target.style.setProperty('--rx', '0deg');
            e.target.style.setProperty('--ry', '0deg');
        }
    }, true);
})();
