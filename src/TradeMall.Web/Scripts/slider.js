// 首页轮播 Banner（无外部依赖）
(function () {
    function init() {
        var slider = document.getElementById('heroSlider');
        if (!slider) return;
        var slides = slider.getElementsByClassName('slide');
        var dots = slider.getElementsByClassName('slider-dots')[0];
        if (slides.length === 0) return;
        var current = 0;
        var timer = null;

        function show(index) {
            current = (index + slides.length) % slides.length;
            for (var i = 0; i < slides.length; i++) {
                slides[i].className = i === current ? 'slide active' : 'slide';
            }
            if (dots) {
                var d = dots.getElementsByClassName('dot');
                for (var j = 0; j < d.length; j++) {
                    d[j].className = j === current ? 'dot active' : 'dot';
                }
            }
        }

        function start() {
            stop();
            timer = setInterval(function () { show(current + 1); }, 5500);
        }
        function stop() {
            if (timer) clearInterval(timer);
        }

        if (dots) {
            var ds = dots.getElementsByClassName('dot');
            for (var k = 0; k < ds.length; k++) {
                (function (idx) {
                    ds[idx].onclick = function () { show(idx); start(); };
                })(k);
            }
        }
        var prev = slider.getElementsByClassName('slider-prev')[0];
        var next = slider.getElementsByClassName('slider-next')[0];
        if (prev) prev.onclick = function () { show(current - 1); start(); };
        if (next) next.onclick = function () { show(current + 1); start(); };
        slider.onmouseover = stop;
        slider.onmouseout = start;
        show(0);
        setTimeout(function () {
            if (slider.className.indexOf('ready') < 0) slider.className += ' ready';
        }, 60);
        start();
    }

    if (document.addEventListener) document.addEventListener('DOMContentLoaded', init);
    else window.onload = init;
})();
