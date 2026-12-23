/* TradeMall 前台图片增强（无第三方依赖）
 * 1) 图片加载失败时显示统一占位，避免出现破图
 * 2) 首页 Banner 按图片真实比例自适应容器高度（支持后台上传任意比例轮播图）
 * 3) 商品详情主图点击放大（lightbox），支持左右切换与 ESC 关闭
 * 4) 图片懒加载（loading=lazy 兼容旧浏览器）
 */
(function (global) {
    var NS = global.TradeMall || (global.TradeMall = {});
    var IMG = NS.ImageEnhance = {};

    var PLACEHOLDER = 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(
        '<svg xmlns="http://www.w3.org/2000/svg" width="600" height="450" viewBox="0 0 600 450">' +
        '<rect width="600" height="450" fill="#f2f5f9"/>' +
        '<g fill="#c3cede"><circle cx="300" cy="195" r="46"/>' +
        '<path d="M232 300l68-70 46 46 40-38 62 62z"/></g>' +
        '<text x="300" y="385" text-anchor="middle" fill="#9aa8ba" font-family="Arial" font-size="18">Image not available</text>' +
        '</svg>');

    function on(el, evt, fn) {
        if (!el) return;
        if (el.addEventListener) el.addEventListener(evt, fn, false);
        else if (el.attachEvent) el.attachEvent('on' + evt, fn);
    }

    /* 1) 图片失败占位：用事件委托，覆盖动态加载的图片 */
    function initFallback() {
        var handler = function (e) {
            var t = e.target || e.srcElement;
            if (t && t.tagName && t.tagName.toLowerCase() === 'img' && t.getAttribute('data-fallback') !== '1') {
                t.setAttribute('data-fallback', '1');
                t.src = PLACEHOLDER;
            }
        };
        document.addEventListener ? document.addEventListener('error', handler, true) :
            (document.attachEvent && document.attachEvent('onerror', handler));
    }

    /* 2) Banner 按真实比例自适应高度 */
    function fitSlider() {
        var slider = document.getElementById('heroSlider');
        if (!slider) return;
        var slides = slider.getElementsByClassName('slide');
        var active = null;
        for (var i = 0; i < slides.length; i++) {
            if (slides[i].className.indexOf('active') >= 0) { active = slides[i]; break; }
        }
        if (!active) active = slides[0];
        if (!active) return;
        var img = active.getElementsByTagName('img')[0];
        if (!img) return;
        function apply(w, h) {
            if (!w || !h) return;
            var minRatio = 0.22, maxRatio = 0.62; // 限制在合理区间，极端长图也不至于过高或过扁
            var ratio = h / w;
            if (ratio < minRatio) ratio = minRatio;
            if (ratio > maxRatio) ratio = maxRatio;
            // 窄屏下按横图比例会把 Banner 压得过扁，导致主标题/文案被裁切；
            // 此时按 caption 文案实际高度兜底，保证标题、副标题与按钮完整可见
            if (window.innerWidth <= 768) {
                var caption = active.getElementsByClassName('slide-caption')[0];
                if (caption) {
                    var need = 0;
                    for (var i = 0; i < caption.children.length; i++) {
                        var child = caption.children[i];
                        need += child.offsetHeight;
                        if (window.getComputedStyle) {
                            var cs = window.getComputedStyle(child);
                            need += (parseFloat(cs.marginTop) || 0) + (parseFloat(cs.marginBottom) || 0);
                        }
                    }
                    var base = slider.clientWidth || (window.innerWidth - 28);
                    var contentRatio = (need + 38 + 28) / base; // 下内边距 + 顶部留白
                    if (contentRatio > ratio) ratio = Math.min(contentRatio, 1.3);
                }
            }
            slider.style.paddingTop = (ratio * 100).toFixed(3) + '%';
        }
        if (img.complete && img.naturalWidth) apply(img.naturalWidth, img.naturalHeight);
        else on(img, 'load', function () { apply(img.naturalWidth, img.naturalHeight); });
    }

    /* 3) 商品图放大查看 */
    function initLightbox() {
        var main = document.getElementById('mainImage');
        if (!main || !main.getAttribute('data-zoom')) return;
        var thumbs = document.getElementsByClassName('thumb');
        var urls = [];
        for (var i = 0; i < thumbs.length; i++) {
            var u = thumbs[i].getAttribute('data-full') || thumbs[i].getAttribute('src');
            if (urls.indexOf(u) < 0) urls.push(u);
        }
        if (main.getAttribute('src') && urls.indexOf(main.getAttribute('src')) < 0) urls.unshift(main.getAttribute('src'));
        var current = 0;

        var box = document.createElement('div');
        box.className = 'img-lightbox';
        box.style.display = 'none';
        box.innerHTML = '<button type="button" class="lb-close" aria-label="Close">&times;</button>' +
            '<button type="button" class="lb-prev" aria-label="Previous">&#8249;</button>' +
            '<img class="lb-image" alt="" />' +
            '<button type="button" class="lb-next" aria-label="Next">&#8250;</button>' +
            '<div class="lb-counter"></div>';
        document.body.appendChild(box);
        var lbImg = box.getElementsByClassName('lb-image')[0];
        var counter = box.getElementsByClassName('lb-counter')[0];

        function show(idx) {
            if (!urls.length) return;
            current = (idx + urls.length) % urls.length;
            lbImg.src = urls[current];
            counter.textContent = (current + 1) + ' / ' + urls.length;
        }
        function open(idx) {
            show(idx);
            box.style.display = 'block';
            document.body.style.overflow = 'hidden';
        }
        function close() {
            box.style.display = 'none';
            document.body.style.overflow = '';
        }

        on(main, 'click', function () { open(urls.indexOf(main.getAttribute('src')) >= 0 ? urls.indexOf(main.getAttribute('src')) : 0); });
        on(box.getElementsByClassName('lb-close')[0], 'click', close);
        on(box.getElementsByClassName('lb-prev')[0], 'click', function (e) { e.stopPropagation(); show(current - 1); });
        on(box.getElementsByClassName('lb-next')[0], 'click', function (e) { e.stopPropagation(); show(current + 1); });
        on(box, 'click', function (e) { if (e.target === box || e.target === lbImg) close(); });
        on(document, 'keydown', function (e) {
            if (box.style.display === 'none') return;
            if (e.keyCode === 27) close();
            else if (e.keyCode === 37) show(current - 1);
            else if (e.keyCode === 39) show(current + 1);
        });
        IMG.openLightbox = open;
    }

    /* 4) 懒加载（现代浏览器原生 lazy，旧浏览器退回立即加载） */
    function initLazy() {
        var imgs = document.getElementsByTagName('img');
        for (var i = 0; i < imgs.length; i++) {
            if (imgs[i].getAttribute('data-lazy') === '1') {
                imgs[i].loading = 'lazy';
            }
        }
    }

    function init() {
        initFallback();
        initLazy();
        fitSlider();
        initLightbox();
        // 轮播切换后重新匹配高度
        var dots = document.getElementsByClassName('dot');
        for (var i = 0; i < dots.length; i++) on(dots[i], 'click', function () { setTimeout(fitSlider, 50); });
        var prev = document.getElementsByClassName('slider-prev')[0];
        var next = document.getElementsByClassName('slider-next')[0];
        on(prev, 'click', function () { setTimeout(fitSlider, 50); });
        on(next, 'click', function () { setTimeout(fitSlider, 50); });
        on(window, 'resize', fitSlider);
    }

    IMG.fitSlider = fitSlider;
    if (document.addEventListener) document.addEventListener('DOMContentLoaded', init);
    else if (window.attachEvent) window.attachEvent('onload', init);
    else window.onload = init;
})(window);
