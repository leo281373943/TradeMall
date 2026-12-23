/* 国家/地区下拉与 Other 手工输入联动（兼容 .NET 3.5 / Razor 1.0，无第三方依赖）
 * 支持一页多个国家下拉：select.country-select 与同前缀 id 的 input.country-other 配对。
 * 保留 window.countrySelectChange / window.setCountryValue 供前台历史脚本调用。 */
(function () {
    var OTHER = '__other__';

    function getPairs() {
        var sels = document.querySelectorAll ? document.querySelectorAll('.country-select') : [];
        var pairs = [];
        for (var i = 0; i < sels.length; i++) {
            var sel = sels[i];
            var other = document.getElementById(sel.id + 'Other');
            if (other) pairs.push({ sel: sel, other: other });
        }
        return pairs;
    }

    function getDefaultPair() {
        var sel = document.getElementById('Country');
        var other = document.getElementById('CountryOther');
        return sel && other ? { sel: sel, other: other } : null;
    }

    function findOption(sel, value) {
        for (var i = 0; i < sel.options.length; i++) {
            if (sel.options[i].value.toLowerCase() === value.toLowerCase()) return sel.options[i];
        }
        return null;
    }

    function addOption(sel, value) {
        var opt = document.createElement('option');
        opt.value = value;
        opt.text = value;
        sel.appendChild(opt);
        return opt;
    }

    /* 下拉变化：选择 Other 时显示手工输入框 */
    function syncChange(pair) {
        if (!pair) return;
        if (pair.sel.value === OTHER) {
            pair.other.style.display = 'inline-block';
            pair.other.focus();
        } else {
            pair.other.style.display = 'none';
            pair.other.value = '';
        }
    }

    window.countrySelectChange = function () {
        syncChange(getDefaultPair());
    };

    /* 供收货地址回填等脚本调用：设置国家值，不存在时动态追加选项 */
    window.setCountryValue = function (value) {
        var pair = getDefaultPair();
        if (!pair) return;
        var val = value || '';
        if (!val) {
            pair.sel.selectedIndex = 0;
            pair.other.style.display = 'none';
            pair.other.value = '';
            return;
        }
        var opt = findOption(pair.sel, val);
        if (!opt) opt = addOption(pair.sel, val);
        pair.sel.value = opt.value;
        syncChange(pair);
        if (pair.sel.value !== OTHER) pair.other.value = '';
    };

    /* 表单提交前：把 Other 手工输入同步为最终提交的 Country 值 */
    function syncBeforeSubmit(pair) {
        if (pair.sel.value !== OTHER) return;
        var typed = (pair.other.value || '').replace(/^\s+|\s+$/g, '');
        if (!typed) {
            pair.sel.selectedIndex = 0; // 留空，交由服务端/浏览器校验
            return;
        }
        var opt = findOption(pair.sel, typed);
        if (!opt || opt.value === OTHER) opt = addOption(pair.sel, typed);
        pair.sel.value = opt.value;
        pair.other.style.display = 'none';
    }

    function init() {
        var pairs = getPairs();
        for (var i = 0; i < pairs.length; i++) {
            (function (pair) {
                syncChange(pair);
                pair.sel.onchange = function () { syncChange(pair); };
                var form = pair.sel.form;
                if (form) {
                    if (form.addEventListener) form.addEventListener('submit', function () { syncBeforeSubmit(pair); }, false);
                    else if (form.attachEvent) form.attachEvent('onsubmit', function () { syncBeforeSubmit(pair); });
                }
            })(pairs[i]);
        }
    }

    if (document.addEventListener) document.addEventListener('DOMContentLoaded', init);
    else window.onload = init;
})();
