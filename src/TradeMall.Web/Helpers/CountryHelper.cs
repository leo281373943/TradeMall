using System;
using System.Collections.Generic;
using System.Web.Mvc;

namespace TradeMall.Web.Helpers
{
    /// <summary>
    /// 国家/地区下拉选项：面向海外买家，统一英文名称，与数据库既有英文国家值保持一致。
    /// 兼容历史自由文本（不在标准列表中的值会动态追加，避免回显/提交丢失），并提供 Other 手工输入。
    /// 后台可选显示中英对照文案，数据库值仍为标准英文，保证前后台展示一致。
    /// </summary>
    public static class CountryHelper
    {
        /// <summary>占位空选项文案</summary>
        public const string Placeholder = "— Select a country / region —";

        /// <summary>自定义国家选项值（选中后显示手工输入框）</summary>
        public const string OtherValue = "__other__";

        /// <summary>常用外贸国家/地区（英文，按字母序）。
        /// 中国香港/中国澳门/中国台湾按地区列示并标注所属国家，不作为独立国家。</summary>
        public static readonly string[] Countries = new string[]
        {
            "Argentina", "Australia", "Austria", "Belgium", "Brazil", "Canada",
            "Chile", "China", "Colombia", "Czech Republic", "Denmark", "Egypt",
            "Finland", "France", "Germany", "Greece", "Hong Kong, China", "Hungary",
            "India", "Indonesia", "Ireland", "Israel", "Italy", "Japan",
            "Kenya", "Macao, China", "Malaysia", "Mexico", "Netherlands", "New Zealand",
            "Nigeria", "Norway", "Pakistan", "Philippines", "Poland", "Portugal",
            "Romania", "Russia", "Saudi Arabia", "Singapore", "South Africa", "South Korea",
            "Spain", "Sweden", "Switzerland", "Taiwan, China", "Thailand", "Turkey",
            "Ukraine", "United Arab Emirates", "United Kingdom", "United States", "Vietnam"
        };

        /// <summary>后台中英对照显示名（键为标准英文值，值保留英文便于核对数据库值）</summary>
        private static readonly Dictionary<string, string> ChineseNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Argentina", "阿根廷" }, { "Australia", "澳大利亚" }, { "Austria", "奥地利" },
            { "Belgium", "比利时" }, { "Brazil", "巴西" }, { "Canada", "加拿大" },
            { "Chile", "智利" }, { "China", "中国" }, { "Colombia", "哥伦比亚" },
            { "Czech Republic", "捷克" }, { "Denmark", "丹麦" }, { "Egypt", "埃及" },
            { "Finland", "芬兰" }, { "France", "法国" }, { "Germany", "德国" },
            { "Greece", "希腊" }, { "Hong Kong, China", "中国香港" }, { "Hungary", "匈牙利" },
            { "India", "印度" }, { "Indonesia", "印度尼西亚" }, { "Ireland", "爱尔兰" },
            { "Israel", "以色列" }, { "Italy", "意大利" }, { "Japan", "日本" },
            { "Kenya", "肯尼亚" }, { "Macao, China", "中国澳门" }, { "Malaysia", "马来西亚" },
            { "Mexico", "墨西哥" }, { "Netherlands", "荷兰" }, { "New Zealand", "新西兰" },
            { "Nigeria", "尼日利亚" }, { "Norway", "挪威" }, { "Pakistan", "巴基斯坦" },
            { "Philippines", "菲律宾" }, { "Poland", "波兰" }, { "Portugal", "葡萄牙" },
            { "Romania", "罗马尼亚" }, { "Russia", "俄罗斯" }, { "Saudi Arabia", "沙特阿拉伯" },
            { "Singapore", "新加坡" }, { "South Africa", "南非" }, { "South Korea", "韩国" },
            { "Spain", "西班牙" }, { "Sweden", "瑞典" }, { "Switzerland", "瑞士" },
            { "Taiwan, China", "中国台湾" }, { "Thailand", "泰国" }, { "Turkey", "土耳其" },
            { "Ukraine", "乌克兰" }, { "United Arab Emirates", "阿联酋" },
            { "United Kingdom", "英国" }, { "United States", "美国" }, { "Vietnam", "越南" }
        };

        /// <summary>判断是否为标准列表中的国家/地区（忽略大小写）</summary>
        public static bool Contains(string country)
        {
            if (string.IsNullOrEmpty(country)) return false;
            for (int i = 0; i < Countries.Length; i++)
            {
                if (string.Equals(Countries[i], country.Trim(), StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>后台显示文案：中文名（英文标准值），未知值原样返回</summary>
        public static string DisplayText(string country)
        {
            if (string.IsNullOrEmpty(country)) return string.Empty;
            string cn;
            if (ChineseNames.TryGetValue(country.Trim(), out cn))
                return cn + " (" + country.Trim() + ")";
            return country.Trim();
        }

        /// <summary>前台默认下拉选项：占位空项 + 标准国家/地区 + Other + 历史兼容项</summary>
        public static List<SelectListItem> SelectItems(string selected)
        {
            return SelectItems(selected, Placeholder, "Other (enter manually)", false);
        }

        /// <summary>
        /// 可定制文案与显示方式的下拉选项（后台中文界面或复用组件时调用）。
        /// value 始终是标准英文值，保证前后台数据库值一致。
        /// </summary>
        public static List<SelectListItem> SelectItems(string selected, string placeholder, string otherText, bool showChineseName)
        {
            string value = selected == null ? "" : selected.Trim();
            List<SelectListItem> list = new List<SelectListItem>();
            list.Add(new SelectListItem { Value = "", Text = string.IsNullOrEmpty(placeholder) ? Placeholder : placeholder });
            for (int i = 0; i < Countries.Length; i++)
            {
                list.Add(new SelectListItem
                {
                    Value = Countries[i],
                    Text = showChineseName ? DisplayText(Countries[i]) : Countries[i],
                    Selected = string.Equals(Countries[i], value, StringComparison.OrdinalIgnoreCase)
                });
            }
            list.Add(new SelectListItem { Value = OtherValue, Text = string.IsNullOrEmpty(otherText) ? "Other (enter manually)" : otherText });

            if (!string.IsNullOrEmpty(value) && !Contains(value) &&
                !string.Equals(value, OtherValue, StringComparison.OrdinalIgnoreCase))
            {
                // 历史自由文本或简写（如 USA/UK），动态追加保证回显与提交不丢失
                list.Add(new SelectListItem { Value = value, Text = value, Selected = true });
            }
            return list;
        }
    }
}
