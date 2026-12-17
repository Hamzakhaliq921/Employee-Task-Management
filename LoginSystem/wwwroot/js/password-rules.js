(function () {
    var rules = [
        { t: 'At least 8 characters', ok: function (v) { return v.length >= 8; } },
        { t: 'At least 4 letters', ok: function (v) { return (v.match(/[A-Za-z]/g) || []).length >= 4; } },
        { t: 'At least one uppercase letter (A\u2013Z)', ok: function (v) { return /[A-Z]/.test(v); } },
        { t: 'At least one lowercase letter (a\u2013z)', ok: function (v) { return /[a-z]/.test(v); } },
        { t: 'At least one number (0\u20139)', ok: function (v) { return /[0-9]/.test(v); } },
        { t: 'At least one special character', ok: function (v) { return /[^A-Za-z0-9\s]/.test(v); } }
    ];
    var names = ['', 'Weak', 'Fair', 'Good', 'Strong'];
    var check = '<svg viewBox="0 0 12 12" fill="none" stroke="#fff" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M2.5 6.4l2.3 2.3 4.7-5"/></svg>';

    function init(f) {
        var input = f.querySelector('.pw-wrap input');
        var toggle = f.querySelector('.pw-toggle');
        var list = f.querySelector('.pw-list');
        var bars = f.querySelectorAll('.pw-bar');
        var label = f.querySelector('.pw-level');
        if (!input || !list) return;

        var items = rules.map(function (r) {
            var li = document.createElement('li');
            li.innerHTML = '<span class="ic" aria-hidden="true">' + check + '</span><span class="tx"></span><span class="sr"></span>';
            li.querySelector('.tx').textContent = r.t;
            list.appendChild(li);
            return li;
        });

        function update() {
            var v = input.value, count = 0;
            rules.forEach(function (r, i) {
                var ok = r.ok(v);
                if (ok) count++;
                items[i].classList.toggle('ok', ok);
                items[i].querySelector('.sr').textContent = ok ? ' (met)' : ' (not met yet)';
            });
            var level = !v ? 0 : count <= 2 ? 1 : count <= 4 ? 2 : count === 5 ? 3 : 4;
            f.setAttribute('data-level', level);
            bars.forEach(function (b, i) { b.classList.toggle('on', i < level); });
            label.textContent = level ? names[level] + ' \u00b7 ' + count + ' of 6 rules met' : 'Enter a password';
        }

        input.addEventListener('input', update);

        if (toggle) {
            toggle.addEventListener('click', function () {
                var show = input.type === 'password';
                input.type = show ? 'text' : 'password';
                toggle.classList.toggle('shown', show);
                toggle.setAttribute('aria-pressed', show);
                toggle.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
                input.focus();
            });
        }

        f.addEventListener('focusin', function () { f.classList.add('open'); });
        f.addEventListener('focusout', function (e) {
            if (!f.contains(e.relatedTarget)) f.classList.remove('open');
        });
        document.addEventListener('keydown', function (e) { if (e.key === 'Escape') f.classList.remove('open'); });
        document.addEventListener('pointerdown', function (e) { if (!f.contains(e.target)) f.classList.remove('open'); });

        update();
    }

    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('[data-pw]').forEach(init);
    });
})();