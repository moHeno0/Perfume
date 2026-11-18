// Submits the surrounding form when a [data-autosubmit] control changes (e.g. cart quantity).
(function () {
    'use strict';

    document.addEventListener('change', function (event) {
        var el = event.target;
        if (!el || !el.matches || !el.matches('[data-autosubmit]')) return;

        var form = el.form;
        if (!form) return;

        if (form.requestSubmit) form.requestSubmit();
        else form.submit();
    });
})();
