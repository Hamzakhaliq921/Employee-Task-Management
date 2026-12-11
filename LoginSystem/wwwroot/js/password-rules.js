document.addEventListener('DOMContentLoaded', function () {
    var input = document.getElementById('Password');
    var box = document.getElementById('pwRules');
    if (!input || !box) return;

    // Change numbers here to change the rules (keep them in sync with PasswordPolicy.cs)
    var rules = {
        length: function (p) { return p.length >= 8; },
        letters: function (p) { return (p.match(/[A-Za-z]/g) || []).length >= 4; },
        upper: function (p) { return /[A-Z]/.test(p); },
        lower: function (p) { return /[a-z]/.test(p); },
        digit: function (p) { return /[0-9]/.test(p); },
        special: function (p) { return /[^A-Za-z0-9\s]/.test(p); }
    };

    function update() {
        var value = input.value;
        var allOk = true;

        box.querySelectorAll('li[data-rule]').forEach(function (li) {
            var ok = rules[li.dataset.rule](value);
            li.classList.toggle('ok', ok);
            li.querySelector('.pw-icon').textContent = ok ? '✔️' : '❌';
            if (!ok) allOk = false;
        });

        return allOk;
    }

    input.addEventListener('focus', function () { box.classList.add('show'); });
    input.addEventListener('blur', function () { box.classList.remove('show'); });
    input.addEventListener('input', update);
    update();
   
    // Optional: stop the form from submitting until all rules are met
    if (input.hasAttribute('data-pw-enforce') && input.form) {
        input.form.addEventListener('submit', function (e) {
            if (!update()) {
                e.preventDefault();
                box.classList.add('show');
                input.focus();
            }
        });
    }
});