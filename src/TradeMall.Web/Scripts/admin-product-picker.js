/* 后台发布评价/问答的商品选择器：先选分类再选分类下商品，或输入关键词搜索商品
 * 纯原生 JS，兼容 .NET 3.5 / Razor 1.0，无第三方依赖 */
(function () {
    function trim(s) { return (s || '').replace(/^\s+|\s+$/g, ''); }

    function initPicker(root) {
        var cat = root.querySelector('[data-role="category"]');
        var kw = root.querySelector('[data-role="keyword"]');
        var prod = root.querySelector('[data-role="product"]');
        var hint = root.querySelector('[data-role="hint"]');
        var clear = root.querySelector('[data-role="clear"]');
        if (!prod) return;

        // 记录子分类 -> 父分类，选择父分类时自动包含其所有子分类下的商品
        var parentMap = {};
        if (cat) {
            for (var c = 0; c < cat.options.length; c++) {
                parentMap[cat.options[c].value] = cat.options[c].getAttribute('data-parent') || '0';
            }
        }

        var options = [];
        var opts = prod.options;
        for (var i = 0; i < opts.length; i++) {
            if (opts[i].value && opts[i].value !== '0') {
                options.push({
                    el: opts[i],
                    category: opts[i].getAttribute('data-category') || '',
                    search: (opts[i].getAttribute('data-search') || opts[i].text || '').toLowerCase()
                });
            }
        }

        function apply() {
            var catVal = cat ? trim(cat.value) : '';
            var terms = trim(kw ? kw.value : '').toLowerCase().split(/\s+/);
            var visible = 0;
            var current = prod.value;
            var currentVisible = false;
            for (var j = 0; j < options.length; j++) {
                var o = options[j];
                var ok = (!catVal || o.category === catVal || parentMap[o.category] === catVal);
                if (ok) {
                    for (var k = 0; k < terms.length; k++) {
                        if (terms[k] && o.search.indexOf(terms[k]) < 0) { ok = false; break; }
                    }
                }
                o.el.style.display = ok ? '' : 'none';
                o.el.disabled = !ok;
                if (ok) {
                    visible++;
                    if (o.el.value === current) currentVisible = true;
                }
            }
            if (current && !currentVisible) prod.selectedIndex = 0;
            if (hint) {
                hint.innerHTML = visible === 0
                    ? '没有匹配的商品，请更换分类或关键词'
                    : '当前可选 ' + visible + ' 件商品';
                hint.className = 'picker-hint' + (visible === 0 ? ' no-match' : '');
            }
        }

        if (cat) cat.onchange = apply;
        if (kw) {
            if (kw.addEventListener) kw.addEventListener('input', apply, false);
            kw.onkeyup = apply;
            kw.onchange = apply;
        }
        if (clear) {
            clear.onclick = function () {
                if (cat) cat.value = '';
                if (kw) kw.value = '';
                apply();
                if (kw) kw.focus();
            };
        }
        apply();
    }

    function init() {
        var roots = document.querySelectorAll ? document.querySelectorAll('.admin-product-picker') : [];
        for (var i = 0; i < roots.length; i++) initPicker(roots[i]);
    }

    if (document.addEventListener) document.addEventListener('DOMContentLoaded', init);
    else window.onload = init;
})();
