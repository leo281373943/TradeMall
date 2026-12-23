using System;
using System.Text;
using System.Text.RegularExpressions;

namespace TradeMall.Common
{
    /// <summary>
    /// 字符串辅助工具
    /// </summary>
    public static class StringHelper
    {
        /// <summary>
        /// 生成 SEO 友好的 URL Slug：仅保留 [a-z0-9-]，与路由约束一致；
        /// 纯中文名称无法转写时返回 item- 前缀的唯一兜底值，避免出现 404 路由。
        /// </summary>
        public static string ToSlug(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            string s = input.Trim().ToLowerInvariant();
            s = Regex.Replace(s, @"[\s_]+", "-");
            s = Regex.Replace(s, @"[^a-z0-9\-]", "");
            s = Regex.Replace(s, @"-+", "-");
            s = s.Trim('-');
            if (s.Length == 0)
                s = "item-" + DateTime.UtcNow.Ticks.ToString().Substring(8);
            return s;
        }

        /// <summary>
        /// 去除 HTML 标签，用于生成 Meta Description
        /// </summary>
        public static string StripHtml(string html)
        {
            if (string.IsNullOrEmpty(html)) return string.Empty;
            return Regex.Replace(html, @"<[^>]+>", " ").Replace("&nbsp;", " ").Trim();
        }

        /// <summary>
        /// 截取指定长度，超出部分以省略号结尾
        /// </summary>
        public static string Truncate(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            if (text.Length <= maxLength) return text;
            return text.Substring(0, maxLength) + "...";
        }

        public static bool IsValidEmail(string email)
        {
            if (string.IsNullOrEmpty(email)) return false;
            return Regex.IsMatch(email, @"^[\w\-\.]+@([\w-]+\.)+[a-zA-Z]{2,}$");
        }

        /// <summary>
        /// 生成订单号：年月日时分秒 + 6 位随机数，降低高并发碰撞概率
        /// </summary>
        public static string GenerateOrderNo()
        {
            string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            string random = new Random(Guid.NewGuid().GetHashCode()).Next(100000, 999999).ToString();
            return timestamp + random;
        }
    }
}
