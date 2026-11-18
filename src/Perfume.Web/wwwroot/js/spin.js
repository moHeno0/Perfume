// Product photo gallery (with 3D tilt) and the 360° turntable viewer.
(function () {
    'use strict';

    var reduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    document.querySelectorAll('[data-gallery]').forEach(initGallery);
    document.querySelectorAll('[data-spin]').forEach(initSpin);

    function initGallery(root) {
        var main = root.querySelector('[data-gallery-main]');
        var frame = root.querySelector('.pf-gallery-main');
        var thumbs = root.querySelectorAll('[data-gallery-thumb]');
        if (!main) return;

        thumbs.forEach(function (btn, index) {
            if (index === 0) btn.classList.add('is-active');
            btn.addEventListener('click', function () {
                main.src = btn.getAttribute('data-gallery-thumb');
                thumbs.forEach(function (b) { b.classList.remove('is-active'); });
                btn.classList.add('is-active');
            });
        });

        if (reduced || !frame) return;

        frame.addEventListener('pointermove', function (e) {
            var r = frame.getBoundingClientRect();
            main.style.setProperty('--ry', (((e.clientX - r.left) / r.width - 0.5) * 12).toFixed(2) + 'deg');
            main.style.setProperty('--rx', ((0.5 - (e.clientY - r.top) / r.height) * 9).toFixed(2) + 'deg');
        });
        frame.addEventListener('pointerleave', function () {
            main.style.setProperty('--rx', '0deg');
            main.style.setProperty('--ry', '0deg');
        });
    }

    function initSpin(root) {
        var urls = (root.getAttribute('data-frames') || '').split(',').filter(Boolean);
        var canvas = root.querySelector('canvas');
        if (!canvas || urls.length < 2) return;

        var ctx = canvas.getContext('2d');
        var n = urls.length;
        var SECONDS_PER_TURN = 9;

        var images = urls.map(function (u) {
            var im = new Image();
            im.decoding = 'async';
            im.src = u;
            return im;
        });

        var pos = 0, velocity = 0, dragging = false, lastX = 0;
        var idleUntil = 0, visible = true, raf = 0, last = 0;

        function ready(im) { return im.complete && im.naturalWidth > 0; }

        // Nearest already-loaded frame at or before index i (frames load progressively).
        function frameAt(i) {
            for (var k = 0; k < n; k++) {
                var im = images[(i - k + n * 2) % n];
                if (ready(im)) return im;
            }
            return null;
        }

        function drawImage(im, alpha) {
            var cw = canvas.width, ch = canvas.height;
            var s = Math.min(cw / im.naturalWidth, ch / im.naturalHeight) * 0.94;
            var w = im.naturalWidth * s, h = im.naturalHeight * s;
            ctx.globalAlpha = alpha;
            ctx.drawImage(im, (cw - w) / 2, (ch - h) / 2, w, h);
        }

        function draw() {
            ctx.clearRect(0, 0, canvas.width, canvas.height);

            var p = ((pos % n) + n) % n;
            var i0 = Math.floor(p);
            var frac = p - i0;
            var a = frameAt(i0);
            var b = frameAt((i0 + 1) % n);

            if (a) drawImage(a, 1);
            if (b && b !== a && frac > 0.001) drawImage(b, frac);   // cross-fade between frames
            ctx.globalAlpha = 1;
        }

        function resize() {
            var dpr = Math.min(window.devicePixelRatio || 1, 2);
            var w = Math.max(Math.round(canvas.clientWidth * dpr), 1);
            var h = Math.max(Math.round(canvas.clientHeight * dpr), 1);
            if (canvas.width !== w || canvas.height !== h) {
                canvas.width = w;
                canvas.height = h;
            }
            draw();
        }

        function tick(t) {
            raf = requestAnimationFrame(tick);
            var dt = Math.min((t - last) / 1000, 0.05);
            last = t;

            if (!dragging) {
                pos += velocity;
                velocity *= 0.92;
                if (!reduced && t > idleUntil) pos += dt * (n / SECONDS_PER_TURN);
            }
            draw();
        }

        function start() {
            if (!raf && visible) {
                last = performance.now();
                raf = requestAnimationFrame(tick);
            }
        }

        function stop() {
            if (raf) { cancelAnimationFrame(raf); raf = 0; }
        }

        function release() {
            dragging = false;
            idleUntil = performance.now() + 2500;   // resume auto-spin after a short pause
        }

        canvas.addEventListener('pointerdown', function (e) {
            dragging = true;
            lastX = e.clientX;
            velocity = 0;
            canvas.setPointerCapture(e.pointerId);
            root.classList.add('is-touched');
        });
        canvas.addEventListener('pointermove', function (e) {
            if (!dragging) return;
            var dx = e.clientX - lastX;
            lastX = e.clientX;
            var d = -dx / Math.max(canvas.clientWidth, 1) * n;
            pos += d;
            velocity = d;
        });
        canvas.addEventListener('pointerup', release);
        canvas.addEventListener('pointercancel', release);

        canvas.tabIndex = 0;
        canvas.addEventListener('keydown', function (e) {
            if (e.key === 'ArrowLeft') { pos -= 1; idleUntil = performance.now() + 2500; e.preventDefault(); }
            if (e.key === 'ArrowRight') { pos += 1; idleUntil = performance.now() + 2500; e.preventDefault(); }
            root.classList.add('is-touched');
        });

        images[0].addEventListener('load', draw);
        new ResizeObserver(resize).observe(canvas);
        resize();

        new IntersectionObserver(function (entries) {
            visible = entries[0].isIntersecting;
            if (visible) start(); else stop();
        }, { threshold: 0.05 }).observe(canvas);

        start();
    }
})();
