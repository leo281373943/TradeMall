/* 国家/地区下拉与 Other 手工输入联动（兼容 .NET 3.5 / Razor 1.0，无第三方依赖） */
(function () {
    var OTHER = '__other__';

    function getEls() {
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
    window.countrySelectChange = function () {
        var e = getEls();
        if (!e) return;
        if (e.sel.value === OTHER) {
            e.other.style.display = 'inline-block';
            e.other.focus();
        } else {
            e.other.style.display = 'none';
            e.other.value = '';
        }
    };

    /* 供收货地址回填等脚本调用：设置国家值，不存在时动态追加选项 */
    window.setCountryValue = function (value) {
        var e = getEls();
        if (!e) return;
        var val = value || '';
        if (!val) {
            e.sel.selectedIndex = 0;
            e.other.style.display = 'none';
            e.other.value = '';
            return;
        }
        var opt = findOption(e.sel, val);
        if (!opt) opt = addOption(e.sel, val);
        e.sel.value = opt.value;
        countrySelectChange();
        if (e.sel.value !== OTHER) e.other.value = '';
    };

    /* 表单提交前：把 Other 手工输入同步为最终提交的 Country 值 */
    function syncBeforeSubmit(form) {
        var e = getEls();
        if (!e || e.sel.form !== form) return;
        if (e.sel.value !== OTHER) return;
        var typed = (e.other.value || '').replace(/^\s+|\s+$/g, '');
        if (!typed) {
            e.sel.selectedIndex = 0; // 留空，交由服务端 Required 校验拦截
            return;
        }
        var opt = findOption(e.sel, typed);
        if (!opt || opt.value === OTHER) opt = addOption(e.sel, typed);
        e.sel.value = opt.value;
        e.other.style.display = 'none';
    }

    function init() {
        var e = getEls();
        if (!e) return;
        countrySelectChange();
        var form = e.sel.form;
        if (form) {
            if (form.addEventListener) form.addEventListener('submit', function () { syncBeforeSubmit(form); }, false);
            else if (form.attachEvent) form.attachEvent('onsubmit', function () { syncBeforeSubmit(form); });
        }
    }

    if (document.addEventListener) document.addEventListener('DOMContentLoaded', init);
    else window.onload = init;
})();
