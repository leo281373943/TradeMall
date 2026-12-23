/* TradeMall 后台图片上传组件（无第三方依赖，兼容 IE10+ 与现代浏览器）
 * 依赖：页面中存在 @Html.AntiForgeryToken() 输出的 __RequestVerificationToken
 * 用法：
 *   TradeMall.AdminUpload.bindSingle({ inputId: 'MainImage', category: 'products', previewId: 'mainPreview' });
 *   TradeMall.AdminUpload.bindGallery({ textareaId: 'imageUrls', category: 'products', previewId: 'galleryPreview' });
 *   TradeMall.AdminUpload.pickImage('editor', function (url) { ... });
 */
(function (global) {
    var NS = global.TradeMall || (global.TradeMall = {});
    var UP = NS.AdminUpload = {};
    var pickCallback = null;

    function el(tag, cls, text) {
        var n = document.createElement(tag);
        if (cls) n.className = cls;
        if (text !== undefined && text !== null) n.textContent = text;
        return n;
    }

    function getToken() {
        var inputs = document.getElementsByTagName('input');
        for (var i = 0; i < inputs.length; i++) {
            if (inputs[i].name === '__RequestVerificationToken') return inputs[i].value;
        }
        return '';
    }

    function formatSize(bytes) {
        if (!bytes) return '';
        if (bytes < 1024) return bytes + ' B';
        if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB';
        return (bytes / (1024 * 1024)).toFixed(2) + ' MB';
    }

    function status(msg, isError) {
        var box = document.getElementById('auStatus');
        if (!box) {
            box = el('div', 'au-status');
            box.id = 'auStatus';
            var anchor = document.querySelector('.admin-content h1') || document.body;
            if (anchor.parentNode) anchor.parentNode.insertBefore(box, anchor.nextSibling);
            else document.body.appendChild(box);
        }
        box.className = isError ? 'au-status error' : 'au-status';
        box.textContent = msg || '';
        box.style.display = msg ? 'block' : 'none';
    }

    function makeFileInput(multiple, onChange) {
        var input = el('input');
        input.type = 'file';
        input.accept = '.jpg,.jpeg,.png,.gif,image/jpeg,image/png,image/gif';
        input.multiple = !!multiple;
        input.style.display = 'none';
        input.setAttribute('data-au-file', '1');
        input.onchange = function () {
            if (input.files && input.files.length > 0) onChange(input.files);
            input.value = '';
        };
        document.body.appendChild(input);
        return input;
    }

    /* 核心上传：返回 JSON { ok, files:[{url,thumbUrl,...}], message } */
    function upload(files, category, onDone, onError) {
        if (!files || !files.length) return;
        var fd = new FormData();
        fd.append('__RequestVerificationToken', getToken());
        fd.append('category', category || 'general');
        for (var i = 0; i < files.length; i++) fd.append('files', files[i]);

        status('正在上传 ' + files.length + ' 张图片…', false);
        var xhr = new XMLHttpRequest();
        xhr.open('POST', '/Admin/UploadMulti', true);
        xhr.onreadystatechange = function () {
            if (xhr.readyState !== 4) return;
            var data = null;
            try { data = JSON.parse(xhr.responseText); } catch (e) {}
            var ct = (xhr.getResponseHeader('Content-Type') || '').toLowerCase();
            if (xhr.status === 200 && ct.indexOf('json') >= 0 && data && data.ok && data.files && data.files.length) {
                status(data.message ? ('已上传 ' + data.files.length + ' 张；' + data.message) : ('已上传 ' + data.files.length + ' 张图片'), !!data.message);
                if (onDone) onDone(data.files, data.message);
            } else {
                var msg = (data && data.message) ? data.message : '上传失败，请确认已登录且图片格式/大小符合要求';
                if (xhr.status === 302 || xhr.status === 0 || ct.indexOf('text/html') >= 0) msg = '登录状态已失效，请重新登录后台';
                status(msg, true);
                if (onError) onError(msg);
            }
        };
        xhr.send(fd);
    }
    UP.upload = upload;

    function addClass(n, cls) {
        if (n.className.indexOf(cls) < 0) n.className = (n.className ? n.className + ' ' : '') + cls;
    }
    function removeClass(n, cls) {
        n.className = n.className.replace(new RegExp('(^|\\s)' + cls + '(\\s|$)', 'g'), ' ')
            .replace(/\s+/g, ' ').replace(/^\s+|\s+$/g, '');
    }

    function isFileDrag(e) {
        var dt = e.dataTransfer;
        if (!dt || !dt.types) return false;
        for (var i = 0; i < dt.types.length; i++) {
            if (dt.types[i] === 'Files' || dt.types[i] === 'application/x-moz-file') return true;
        }
        return false;
    }

    function droppedImages(e) {
        var dt = e.dataTransfer;
        var out = [];
        if (!dt || !dt.files) return out;
        for (var i = 0; i < dt.files.length; i++) {
            var f = dt.files[i];
            if (!f.type || /^image\//i.test(f.type) || /\.(jpe?g|png|gif)$/i.test(f.name || '')) out.push(f);
        }
        return out;
    }

    /* 拖拽直传：拖入图片即调用 upload，无需先点选择文件 */
    function attachDropZone(target, category, onFiles) {
        if (!target || !target.addEventListener) return;
        addClass(target, 'au-dropzone');
        var depth = 0;
        target.addEventListener('dragenter', function (e) {
            if (!isFileDrag(e)) return;
            e.preventDefault();
            depth++;
            addClass(target, 'au-drop-active');
        });
        target.addEventListener('dragover', function (e) {
            if (!isFileDrag(e)) return;
            e.preventDefault();
            try { e.dataTransfer.dropEffect = 'copy'; } catch (err) {}
        });
        target.addEventListener('dragleave', function (e) {
            if (!isFileDrag(e)) return;
            depth--;
            if (depth <= 0) { depth = 0; removeClass(target, 'au-drop-active'); }
        });
        target.addEventListener('drop', function (e) {
            e.preventDefault();
            e.stopPropagation();
            depth = 0;
            removeClass(target, 'au-drop-active');
            var files = droppedImages(e);
            if (!files.length) {
                status('请拖入 JPG、PNG 或 GIF 图片文件', true);
                return;
            }
            upload(files, category, function (list, message) { if (onFiles) onFiles(list, message); });
        });
    }

    /* 单图上传（主图、轮播图等） */
    UP.bindSingle = function (opts) {
        var input = document.getElementById(opts.inputId);
        if (!input) return;
        var preview = opts.previewId ? document.getElementById(opts.previewId) : null;
        var category = opts.category || 'products';

        function renderPreview(url) {
            if (!preview) return;
            preview.innerHTML = '';
            if (url) {
                var img = el('img');
                img.src = url;
                img.alt = '预览';
                img.className = 'au-preview-img';
                preview.appendChild(img);
                var del = el('button', 'au-mini-btn', '移除');
                del.type = 'button';
                del.onclick = function () { input.value = ''; renderPreview(''); };
                preview.appendChild(del);
            } else {
                preview.appendChild(el('span', 'au-empty', '暂无图片，可点击上传或将图片拖到此处'));
            }
        }

        var bar = el('div', 'au-bar');
        var btnUpload = el('button', 'btn btn-sm', '上传图片');
        btnUpload.type = 'button';
        var btnPick = el('button', 'btn btn-sm', '从素材库选择');
        btnPick.type = 'button';
        var fileInput = makeFileInput(false, function (files) {
            upload(files, category, function (list) {
                input.value = list[0].url;
                renderPreview(list[0].url);
            });
        });
        btnUpload.onclick = function () { fileInput.click(); };
        btnPick.onclick = function () {
            UP.pickImage(category, function (url) { input.value = url; renderPreview(url); });
        };
        bar.appendChild(btnUpload);
        bar.appendChild(btnPick);
        bar.appendChild(el('span', 'au-drop-hint', '也可将图片直接拖入下方区域'));
        input.parentNode.insertBefore(bar, input.nextSibling);

        if (!preview) {
            preview = el('div', 'au-preview');
            preview.id = 'auPreview_' + opts.inputId;
        }
        input.parentNode.insertBefore(preview, bar.nextSibling);
        renderPreview(input.value);
        attachDropZone(preview, category, function (list) {
            input.value = list[0].url;
            renderPreview(list[0].url);
        });
        input.oninput = function () { renderPreview(input.value); };
    };

    /* 多图上传（产品展示图） */
    UP.bindGallery = function (opts) {
        var ta = document.getElementById(opts.textareaId);
        if (!ta) return;
        var preview = opts.previewId ? document.getElementById(opts.previewId) : null;
        var category = opts.category || 'products';

        function readUrls() {
            var raw = (ta.value || '').split(/[\r\n]+/);
            var out = [];
            for (var i = 0; i < raw.length; i++) {
                var u = raw[i].replace(/^\s+|\s+$/g, '');
                if (u) out.push(u);
            }
            return out;
        }
        function writeUrls(urls) { ta.value = urls.join('\n'); render(); }
        function render() {
            if (!preview) return;
            preview.innerHTML = '';
            var urls = readUrls();
            if (!urls.length) {
                preview.appendChild(el('span', 'au-empty', '暂无展示图片，可点击上传或将多张图片拖到此处'));
                return;
            }
            for (var i = 0; i < urls.length; i++) {
                (function (idx, url) {
                    var card = el('div', 'au-card');
                    var img = el('img');
                    img.src = url;
                    img.alt = '展示图 ' + (idx + 1);
                    img.className = 'au-card-img';
                    card.appendChild(img);
                    var ops = el('div', 'au-card-ops');
                    var left = el('button', 'au-mini-btn', '←');
                    left.type = 'button';
                    left.title = '前移';
                    left.onclick = function () {
                        var list = readUrls();
                        if (idx > 0) { var t = list[idx - 1]; list[idx - 1] = list[idx]; list[idx] = t; writeUrls(list); }
                    };
                    var right = el('button', 'au-mini-btn', '→');
                    right.type = 'button';
                    right.title = '后移';
                    right.onclick = function () {
                        var list = readUrls();
                        if (idx < list.length - 1) { var t = list[idx + 1]; list[idx + 1] = list[idx]; list[idx] = t; writeUrls(list); }
                    };
                    var del = el('button', 'au-mini-btn au-del', '移除');
                    del.type = 'button';
                    del.onclick = function () {
                        var list = readUrls();
                        list.splice(idx, 1);
                        writeUrls(list);
                    };
                    ops.appendChild(left);
                    ops.appendChild(right);
                    ops.appendChild(del);
                    card.appendChild(ops);
                    preview.appendChild(card);
                })(i, urls[i]);
            }
        }

        var bar = el('div', 'au-bar');
        var btnUpload = el('button', 'btn btn-sm', '上传多张图片');
        btnUpload.type = 'button';
        var btnPick = el('button', 'btn btn-sm', '从素材库选择');
        btnPick.type = 'button';
        var fileInput = makeFileInput(true, function (files) {
            upload(files, category, function (list) {
                var urls = readUrls();
                for (var k = 0; k < list.length; k++) urls.push(list[k].url);
                writeUrls(urls);
            });
        });
        btnUpload.onclick = function () { fileInput.click(); };
        btnPick.onclick = function () {
            UP.pickImage(category, function (url) {
                var urls = readUrls();
                if (urls.indexOf(url) < 0) urls.push(url);
                writeUrls(urls);
            });
        };
        bar.appendChild(btnUpload);
        bar.appendChild(btnPick);
        bar.appendChild(el('span', 'au-drop-hint', '也可将多张图片直接拖入下方区域'));
        ta.parentNode.insertBefore(bar, ta.nextSibling);
        if (!preview) {
            preview = el('div', 'au-gallery');
            preview.id = 'auGallery_' + opts.textareaId;
        }
        ta.parentNode.insertBefore(preview, bar.nextSibling);
        render();
        attachDropZone(preview, category, function (list) {
            var urls = readUrls();
            for (var k = 0; k < list.length; k++) {
                if (urls.indexOf(list[k].url) < 0) urls.push(list[k].url);
            }
            writeUrls(urls);
        });
        ta.oninput = render;
    };

    /* 打开素材库弹窗，选中图片后回调 */
    UP.pickImage = function (category, callback) {
        pickCallback = callback;
        var mask = document.getElementById('auPickerMask');
        if (!mask) {
            mask = el('div', 'au-picker-mask');
            mask.id = 'auPickerMask';
            var box = el('div', 'au-picker-box');
            var head = el('div', 'au-picker-head');
            head.appendChild(el('span', '', '选择图片素材'));
            var close = el('button', 'au-mini-btn', '关闭');
            close.type = 'button';
            close.onclick = UP.closePicker;
            head.appendChild(close);
            var frame = el('iframe');
            frame.id = 'auPickerFrame';
            frame.className = 'au-picker-frame';
            frame.setAttribute('frameborder', '0');
            box.appendChild(head);
            box.appendChild(frame);
            mask.appendChild(box);
            document.body.appendChild(mask);
        }
        var iframe = document.getElementById('auPickerFrame');
        iframe.src = '/Admin/MediaPicker?category=' + encodeURIComponent(category || 'all');
        mask.style.display = 'block';
    };

    UP.closePicker = function () {
        var mask = document.getElementById('auPickerMask');
        if (mask) mask.style.display = 'none';
        var iframe = document.getElementById('auPickerFrame');
        if (iframe) iframe.src = 'about:blank';
        pickCallback = null;
    };

    /* 供素材库弹窗页调用 */
    UP.select = function (url) {
        if (pickCallback) pickCallback(url);
        UP.closePicker();
    };

    UP.formatSize = formatSize;
})(window);
