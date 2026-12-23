using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;

namespace TradeMall.Common
{
    /// <summary>
    /// HTML 白名单清洗：用于后台富文本内容，移除脚本/事件属性/危险协议，仅保留安全的排版标签与属性。
    /// 纯正则实现，无第三方依赖，兼容 .NET 3.5。
    /// </summary>
    public static class HtmlSanitizer
    {
        /// <summary>
        /// 纯文本字段规范化：将误存的 HTML 实体（如 &amp;quot;）解码回原始字符，
        /// 再由 Razor 统一编码输出，避免实体字面量在页面上直接显示。
        /// 仅用于纯文本字段（名称/简短描述/SEO 等），不可用于富文本 HTML。
        /// </summary>
        public static string PlainText(string value)
        {
            return string.IsNullOrEmpty(value) ? value : HttpUtility.HtmlDecode(value);
        }

        private static readonly Regex CommentRegex = new Regex(@"<!--[\s\S]*?-->", RegexOptions.Compiled);
        private static readonly Regex PairedBlockRegex = new Regex(
            @"<(script|style|iframe|object|embed|form|meta|link|base|input|button|textarea|select|svg|math)\b[^>]*>[\s\S]*?</\1\s*>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex LoneBlockRegex = new Regex(
            @"<(script|style|iframe|object|embed|form|meta|link|base|input|button|textarea|select|svg|math)\b[^>]*/?>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex TagRegex = new Regex(
            @"<(/?)([a-zA-Z][a-zA-Z0-9]*)\b([^>]*)>",
            RegexOptions.Compiled);
        private static readonly Regex AttrRegex = new Regex(
            @"([a-zA-Z][a-zA-Z0-9_\-]*)\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s>]+))",
            RegexOptions.Compiled);

        private static readonly HashSet<string> AllowedTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "a", "b", "strong", "i", "em", "u", "s", "strike", "p", "br", "div", "span",
            "h1", "h2", "h3", "h4", "h5", "h6", "ul", "ol", "li", "blockquote", "img",
            "hr", "pre", "code", "table", "thead", "tbody", "tfoot", "tr", "th", "td",
            "sub", "sup", "font"
        };
        private static readonly HashSet<string> VoidTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "br", "hr", "img"
        };
        private static readonly HashSet<string> GlobalAttrs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "class", "style"
        };

        /// <summary>清洗富文本 HTML，返回安全的 HTML 片段</summary>
        public static string Clean(string html)
        {
            if (string.IsNullOrEmpty(html)) return string.Empty;
            string s = CommentRegex.Replace(html, "");
            s = PairedBlockRegex.Replace(s, "");
            s = LoneBlockRegex.Replace(s, "");
            s = TagRegex.Replace(s, EvalTag);
            return s;
        }

        private static string EvalTag(Match m)
        {
            string tag = m.Groups[2].Value;
            if (!AllowedTags.Contains(tag)) return string.Empty;

            bool closing = m.Groups[1].Value == "/";
            if (closing) return "</" + tag.ToLowerInvariant() + ">";

            string attrs = BuildAttrs(tag, m.Groups[3].Value);
            if (VoidTags.Contains(tag)) return "<" + tag.ToLowerInvariant() + attrs + " />";
            return "<" + tag.ToLowerInvariant() + attrs + ">";
        }

        private static string BuildAttrs(string tag, string raw)
        {
            StringBuilder sb = new StringBuilder();
            foreach (Match am in AttrRegex.Matches(raw))
            {
                string name = am.Groups[1].Value.ToLowerInvariant();
                string val = am.Groups[2].Success ? am.Groups[2].Value
                           : (am.Groups[3].Success ? am.Groups[3].Value
                           : (am.Groups[4].Success ? am.Groups[4].Value : ""));
                if (!IsAttrAllowed(tag, name)) continue;
                val = SanitizeValue(name, HttpUtility.HtmlDecode(val));
                if (val == null) continue;
                sb.Append(" ").Append(name).Append("=\"").Append(HttpUtility.HtmlEncode(val)).Append("\"");
            }
            return sb.ToString();
        }

        private static bool IsAttrAllowed(string tag, string name)
        {
            if (GlobalAttrs.Contains(name)) return true;
            if (string.Equals(tag, "a", StringComparison.OrdinalIgnoreCase))
                return name == "href" || name == "title" || name == "target";
            if (string.Equals(tag, "img", StringComparison.OrdinalIgnoreCase))
                return name == "src" || name == "alt" || name == "title" || name == "width" || name == "height";
            return false;
        }

        private static string SanitizeValue(string name, string val)
        {
            if (val == null) return null;
            string v = val.Trim();
            if (name == "href")
            {
                if (v.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                    || v.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                    || v.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)
                    || v.StartsWith("/", StringComparison.Ordinal)
                    || v.StartsWith("#", StringComparison.Ordinal)) return v;
                return null;
            }
            if (name == "src")
            {
                if (v.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                    || v.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                    || v.StartsWith("/", StringComparison.Ordinal)) return v;
                return null;
            }
            if (name == "target")
            {
                return (v == "_blank" || v == "_self" || v == "_parent" || v == "_top") ? v : null;
            }
            if (name == "style")
            {
                if (Regex.IsMatch(v, @"expression\s*\(|behavior\s*:|-moz-binding|@import|javascript\s*:", RegexOptions.IgnoreCase)) return null;
                return v;
            }
            if (name == "width" || name == "height")
            {
                return Regex.IsMatch(v, @"^[0-9]+%?$") ? v : null;
            }
            return v;
        }
    }
}
