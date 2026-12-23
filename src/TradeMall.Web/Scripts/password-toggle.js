/* 密码框显示/隐藏切换 + 实时复杂性规则提示 */
(function () {
    var EYE_ON = '<svg class="eye-on" viewBox="0 0 24 24" aria-hidden="true"><path d="M1 12s4-7 11-7 11 7 11 7-4 7-11 7-11-7-11-7z"></path><circle cx="12" cy="12" r="3"></circle></svg>';
    var EYE_OFF = '<svg class="eye-off" viewBox="0 0 24 24" aria-hidden="true"><path d="M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 8 11 8a18.5 18.5 0 0 1-2.16 3.19m-6.72-1.07a3 3 0 1 1-4.24-4.24"></path><line x1="1" y1="1" x2="23" y2="23"></line></svg>';

    function zh() {
        var lang = document.documentElement.lang || '';
        return lang.toLowerCase().indexOf('zh') === 0;
    }

    function checkRule(rule, value, identifier) {
        if (!value) return false;
        switch (rule) {
            case 'len': return value.length >= 8 && value.length <= 32;
            case 'nospace': return value.indexOf(' ') < 0 && value.indexOf('\t') < 0 && !/\s/.test(value);
            case 'upper': return /[A-Z]/.test(value);
            case 'lower': return /[a-z]/.test(value);
            case 'digit': return /[0-9]/.test(value);
            case 'special': return /[^A-Za-z0-9\s]/.test(value);
            case 'norepeat': return !/(.)\1\1/.test(value);
            case 'identifier': return !identifier || value.toLowerCase() !== identifier.toLowerCase();
            default: return false;
        }
    }

    function bindRules(input) {
        var list = document.querySelector('[data-rules-for="' + input.id + '"]');
        if (!list) return;
        var items = list.querySelectorAll('li[data-rule]');
        var idInput = document.getElementById(input.getAttribute('data-identifier-for') || 'Email');
        function update() {
            var val = input.value || '';
            var id = idInput ? (idInput.value || idInput.textContent || '') : '';
            for (var i = 0; i < items.length; i++) {
                var ok = checkRule(items[i].getAttribute('data-rule'), val, id);
                if (ok) { items[i].className = 'met'; }
                else { items[i].className = ''; }
            }
        }
        input.oninput = update;
        input.onkeyup = update;
        input.onchange = update;
        if (idInput) {
            idInput.oninput = update;
            idInput.onkeyup = update;
        }
        update();
    }

    function enhance(input) {
        if (input.getAttribute('data-pwd-enhanced') === '1') return;
        input.setAttribute('data-pwd-enhanced', '1');
        var wrap = document.createElement('span');
        wrap.className = 'pwd-wrap';
        if (input.parentNode) input.parentNode.insertBefore(wrap, input);
        wrap.appendChild(input);

        var btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'pwd-eye';
        btn.innerHTML = EYE_ON + EYE_OFF;
        var showText = zh() ? '显示密码' : 'Show password';
        var hideText = zh() ? '隐藏密码' : 'Hide password';
        btn.setAttribute('aria-label', showText);
        btn.title = showText;
        btn.onclick = function () {
            var showing = input.type === 'text';
            input.type = showing ? 'password' : 'text';
            btn.className = showing ? 'pwd-eye' : 'pwd-eye showing';
            btn.setAttribute('aria-label', showing ? showText : hideText);
            btn.title = showing ? showText : hideText;
            input.focus();
        };
        wrap.appendChild(btn);

        if (input.getAttribute('data-pwd-rules') === 'true') bindRules(input);
    }

    function init() {
        var inputs = document.querySelectorAll('input[type="password"]');
        for (var i = 0; i < inputs.length; i++) enhance(inputs[i]);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
