// Confirmation dialogs for destructive actions.
// Replaces inline onclick/onsubmit="return confirm(...)", which our Content-Security-Policy blocks.
// Usage: add data-confirm="Are you sure?" to a <form> or to a submit <button>.
(function () {
    'use strict';

    document.addEventListener('click', function (event) {
        var el = event.target.closest && event.target.closest('[data-confirm]');
        if (!el || el.tagName === 'FORM') return;   // forms are handled on submit

        if (!window.confirm(el.getAttribute('data-confirm'))) {
            event.preventDefault();
            event.stopImmediatePropagation();
        }
    }, true);

    document.addEventListener('submit', function (event) {
        var form = event.target;
        if (form && form.hasAttribute && form.hasAttribute('data-confirm')) {
            if (!window.confirm(form.getAttribute('data-confirm'))) {
                event.preventDefault();
                event.stopImmediatePropagation();
            }
        }
    }, true);
})();
