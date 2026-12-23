// 产品相册：点击缩略图切换主图、键盘左右切换、淡入过渡
// 尊重后台设置的主图：不在初始化时强制切换到第一张缩略图
(function () {
    function thumbs() {
        var list = document.getElementsByClassName('thumb');
        var out = [];
        for (var i = 0; i < list.length; i++) out.push(list[i]);
        return out;
    }

    function setActive(index) {
        var list = thumbs();
        if (!list[index]) return;
        for (var i = 0; i < list.length; i++) {
            list[i].className = i === index ? 'thumb active' : 'thumb';
        }
        var main = document.getElementById('mainImage');
        if (main) {
            var url = list[index].getAttribute('data-full') || list[index].getAttribute('src');
            if (main.getAttribute('src') === url) return;
            main.style.opacity = '0.35';
            main.onload = function () { main.style.opacity = '1'; };
            main.onerror = function () { main.style.opacity = '1'; };
            main.src = url;
        }
    }

    window.switchImage = function (url, thumbElement) {
        var main = document.getElementById('mainImage');
        var list = thumbs();
        if (main && main.getAttribute('src') !== url) {
            main.style.opacity = '0.35';
            main.onload = function () { main.style.opacity = '1'; };
            main.onerror = function () { main.style.opacity = '1'; };
            main.src = url;
        }
        for (var j = 0; j < list.length; j++) {
            list[j].className = list[j] === thumbElement ? 'thumb active' : 'thumb';
        }
    };

    function currentIndex() {
        var list = thumbs();
        for (var i = 0; i < list.length; i++) {
            if (list[i].className.indexOf('active') >= 0) return i;
        }
        return 0;
    }

    function init() {
        var list = thumbs();
        if (list.length === 0) return;
        for (var i = 0; i < list.length; i++) {
            (function (idx) {
                list[idx].onclick = function () { setActive(idx); };
            })(i);
        }
        document.onkeydown = function (e) {
            var tag = (e.target && e.target.tagName) ? e.target.tagName.toLowerCase() : '';
            if (tag === 'input' || tag === 'textarea' || tag === 'select') return;
            if (e.keyCode === 37) {
                var prev = currentIndex() - 1;
                if (prev < 0) prev = list.length - 1;
                setActive(prev);
            } else if (e.keyCode === 39) {
                var next = currentIndex() + 1;
                if (next >= list.length) next = 0;
                setActive(next);
            }
        };
    }

    if (document.addEventListener) {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        window.onload = init;
    }
})();
