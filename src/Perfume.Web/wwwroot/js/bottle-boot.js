// Loads the 3D bottle only on pages that contain a <canvas data-bottle>.
// If WebGL or the library is unavailable, the SVG fallback stays visible.
(function () {
    var canvases = document.querySelectorAll('canvas[data-bottle]');
    if (!canvases.length) return;

    function fail(canvas) {
        var stage = canvas.closest('.pf-stage');
        if (stage) stage.classList.add('no-webgl');
    }

    import('/js/bottle3d.js')
        .then(function (m) {
            canvases.forEach(function (canvas) {
                try { m.mountBottle(canvas); } catch (err) { console.warn('3D bottle disabled:', err); fail(canvas); }
            });
        })
        .catch(function (err) {
            console.warn('3D bottle disabled:', err);
            canvases.forEach(fail);
        });
})();
