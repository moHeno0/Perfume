// Heart buttons update instantly with fetch(); without JS they fall back to a normal form post.
(function () {
    document.addEventListener('submit', function (event) {
        var form = event.target;
        if (!form || !form.classList || !form.classList.contains('pf-heart-form')) return;

        event.preventDefault();
        var button = form.querySelector('button');
        if (button) button.disabled = true;

        fetch(form.action, {
            method: 'POST',
            body: new FormData(form),
            headers: { 'Accept': 'application/json', 'X-Requested-With': 'fetch' },
            credentials: 'same-origin'
        })
            .then(function (res) {
                if (!res.ok) throw new Error('request failed');
                return res.json();
            })
            .then(function (data) {
                if (button) {
                    button.classList.toggle('is-active', data.favorite);
                    button.setAttribute('aria-pressed', data.favorite ? 'true' : 'false');
                }

                document.querySelectorAll('[data-wishlist-count]').forEach(function (el) {
                    el.textContent = data.count;
                    el.hidden = data.count === 0;
                });

                // On the wishlist page, un-hearting removes the card.
                var holder = form.closest('[data-remove-on-unfavorite]');
                if (!data.favorite && holder) holder.remove();
            })
            .catch(function () {
                form.submit();   // graceful fallback
            })
            .then(function () {
                if (button) button.disabled = false;
            });
    });
})();
