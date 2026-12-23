/* TradeMall 后台轻量富文本编辑器
 * 无第三方依赖，基于 contentEditable + document.execCommand，兼容 IE9+ 与现代浏览器。
 * 用法：TradeMall.RichText.init('Description', { height: 320 });
 * 原 textarea 保留 name/id 用于表单提交，提交前自动把编辑区 HTML 同步回 textarea。
 */
(function (global) {
    var NS = global.TradeMall || (global.TradeMall = {});
    var RT = NS.RichText = {};

    function el(tag, cls, html) {
        var n = document.createElement(tag);
        if (cls) n.className = cls;
        if (html !== undefined && html !== null) n.innerHTML = html;
        return n;
    }

    function bind(node, evt, fn) {
        if (!node) return;
        if (node.addEventListener) node.addEventListener(evt, fn, false);
        else if (node.attachEvent) node.attachEvent('on' + evt, fn);
    }

    var BTN = [
        { cmd: 'undo', label: '↶', title: '撤销' },
        { cmd: 'redo', label: '↷', title: '重做' },
        { sep: true },
        { cmd: 'bold', label: 'B', title: '加粗', cls: 'rt-bold' },
        { cmd: 'italic', label: 'I', title: '斜体', cls: 'rt-italic' },
        { cmd: 'underline', label: 'U', title: '下划线', cls: 'rt-underline' },
        { cmd: 'strikeThrough', label: 'S', title: '删除线', cls: 'rt-strike' },
        { sep: true },
        { cmd: 'formatBlock', value: '<h2>', label: '标题', title: '二级标题' },
        { cmd: 'formatBlock', value: '<h3>', label: '小标题', title: '三级标题' },
        { cmd: 'formatBlock', value: '<p>', label: '正文', title: '正文段落' },
        { sep: true },
        { cmd: 'insertUnorderedList', label: '• 列表', title: '无序列表' },
        { cmd: 'insertOrderedList', label: '1. 列表', title: '有序列表' },
        { cmd: 'formatBlock', value: '<blockquote>', label: '引用', title: '引用' },
        { sep: true },
        { cmd: 'justifyLeft', label: '左', title: '左对齐' },
        { cmd: 'justifyCenter', label: '中', title: '居中' },
        { cmd: 'justifyRight', label: '右', title: '右对齐' },
        { sep: true },
        { action: 'link', label: '链接', title: '插入链接' },
        { action: 'image', label: '上传图片', title: '上传并插入图片' },
        { action: 'media', label: '素材库', title: '从图片素材库选择插入' },
        { action: 'color', label: '颜色', title: '文字颜色' },
        { action: 'source', label: '源码', title: '切换源码模式' },
        { action: 'clean', label: '清除格式', title: '清除格式' }
    ];

    var COLORS = ['#1b2735', '#1a5fb4', '#c62828', '#2e7d32', '#e67e22', '#6a1b9a', '#00838f', '#ffffff'];

    RT.init = function (textareaId, options) {
        var ta = document.getElementById(textareaId);
        if (!ta) return;
        options = options || {};
        if (ta.getAttribute('data-rt-init') === '1') return;
        ta.setAttribute('data-rt-init', '1');

        var form = ta.form;
        var wrap = el('div', 'rt-wrap');
        var bar = el('div', 'rt-toolbar');
        var edit = el('div', 'rt-editor');
        edit.setAttribute('contenteditable', 'true');
        edit.setAttribute('spellcheck', 'false');
        edit.innerHTML = ta.value || '';
        edit.style.minHeight = (options.height || 300) + 'px';

        ta.parentNode.insertBefore(wrap, ta);
        wrap.appendChild(bar);
        wrap.appendChild(edit);
        ta.style.display = 'none';
        ta.className = (ta.className ? ta.className + ' ' : '') + 'rt-textarea';

        var savedRange = null;
        var sourceMode = false;

        function saveSel() {
            if (window.getSelection) {
                var sel = window.getSelection();
                if (sel && sel.rangeCount > 0) {
                    var r = sel.getRangeAt(0);
                    if (edit.contains(r.commonAncestorContainer)) savedRange = r.cloneRange();
                }
            } else if (document.selection) {
                try { savedRange = document.selection.createRange(); } catch (e) {}
            }
        }
        function restoreSel() {
            if (!savedRange) return;
            try {
                if (window.getSelection) {
                    var sel = window.getSelection();
                    sel.removeAllRanges();
                    sel.addRange(savedRange);
                } else if (savedRange.select) {
                    savedRange.select();
                }
            } catch (e) {}
        }
        function sync() {
            ta.value = sourceMode ? ta.value : edit.innerHTML;
        }
        function exec(cmd, value) {
            edit.focus();
            restoreSel();
            try { document.execCommand(cmd, false, value === undefined ? null : value); } catch (e) {}
            saveSel();
            sync();
        }

        bind(edit, 'keyup', saveSel);
        bind(edit, 'mouseup', saveSel);
        bind(edit, 'focus', saveSel);
        bind(edit, 'input', sync);
        if (form) bind(form, 'submit', sync);

        function makeButton(item) {
            if (item.sep) return el('span', 'rt-sep');
            var b = el('button', 'rt-btn' + (item.cls ? ' ' + item.cls : ''), item.label);
            b.type = 'button';
            b.title = item.title || '';
            bind(b, 'mousedown', function (e) { if (e && e.preventDefault) e.preventDefault(); return false; });
            bind(b, 'click', function () {
                if (item.action === 'link') {
                    var url = prompt('请输入链接地址（如 https://example.com）', 'http://');
                    if (url) exec('createLink', url);
                } else if (item.action === 'image') {
                    if (NS.AdminUpload && NS.AdminUpload.upload) {
                        var fi = document.createElement('input');
                        fi.type = 'file';
                        fi.accept = '.jpg,.jpeg,.png,.gif,image/jpeg,image/png,image/gif';
                        fi.style.display = 'none';
                        document.body.appendChild(fi);
                        fi.onchange = function () {
                            if (fi.files && fi.files.length) {
                                NS.AdminUpload.upload(fi.files, 'editor', function (list) {
                                    if (list && list.length) exec('insertImage', list[0].url);
                                });
                            }
                            if (fi.parentNode) fi.parentNode.removeChild(fi);
                        };
                        fi.click();
                    } else {
                        var src = prompt('请输入图片地址（如 /Content/images/products/xxx.jpg）', '/Content/images/');
                        if (src) exec('insertImage', src);
                    }
                } else if (item.action === 'media') {
                    if (NS.AdminUpload && NS.AdminUpload.pickImage) {
                        NS.AdminUpload.pickImage('editor', function (url) { exec('insertImage', url); });
                    } else {
                        var src2 = prompt('请输入图片地址', '/Content/images/');
                        if (src2) exec('insertImage', src2);
                    }
                } else if (item.action === 'color') {
                    return;
                } else if (item.action === 'source') {
                    toggleSource();
                } else if (item.action === 'clean') {
                    exec('removeFormat');
                } else {
                    exec(item.cmd, item.value);
                }
            });
            return b;
        }

        for (var i = 0; i < BTN.length; i++) bar.appendChild(makeButton(BTN[i]));

        var colorSel = el('select', 'rt-color');
        colorSel.title = '文字颜色';
        var empty = el('option', '', '颜色');
        empty.value = '';
        colorSel.appendChild(empty);
        for (var c = 0; c < COLORS.length; c++) {
            var op = el('option', '', COLORS[c]);
            op.value = COLORS[c];
            colorSel.appendChild(op);
        }
        bind(colorSel, 'change', function () {
            if (colorSel.value) exec('foreColor', colorSel.value);
        });
        bar.appendChild(colorSel);

        function toggleSource() {
            sourceMode = !sourceMode;
            if (sourceMode) {
                ta.value = edit.innerHTML;
                ta.style.display = 'block';
                edit.style.display = 'none';
            } else {
                edit.innerHTML = ta.value;
                edit.style.display = 'block';
                ta.style.display = 'none';
            }
        }

        RT._instances = RT._instances || [];
        RT._instances.push({ textarea: ta, editor: edit, sync: sync });
    };
})(window);
