using System;
using System.Collections.Generic;
using System.Web.Mvc;

namespace TradeMall.Web.Helpers
{
    /// <summary>
    /// 前台国家/地区下拉选项：面向海外买家，统一英文名称，与数据库既有英文国家值保持一致。
    /// 兼容历史自由文本（不在标准列表中的值会动态追加，避免回显/提交丢失），并提供 Other 手工输入。
    /// </summary>
    public static class CountryHelper
    {
        /// <summary>占位空选项文案</summary>
        public const string Placeholder = "— Select a country / region —";

        /// <summary>自定义国家选项值（选中后显示手工输入框）</summary>
        public const string OtherValue = "__other__";

        /// <summary>
        /// 常用外贸国家/地区（英文，按字母序）。
        /// 中国香港/中国澳门/中国台湾按地区列示并标注所属国家，不作为独立国家。
        /// </summary>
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

        /// <summary>
        /// 构造下拉选项：占位空项 + 标准国家/地区 + Other + 历史兼容项。
        /// </summary>
        public static List<SelectListItem> SelectItems(string selected)
        {
            string value = selected == null ? "" : selected.Trim();
            List<SelectListItem> list = new List<SelectListItem>();
            list.Add(new SelectListItem { Value = "", Text = Placeholder });
            for (int i = 0; i < Countries.Length; i++)
            {
                list.Add(new SelectListItem
                {
                    Value = Countries[i],
                    Text = Countries[i],
                    Selected = string.Equals(Countries[i], value, StringComparison.OrdinalIgnoreCase)
                });
            }
            list.Add(new SelectListItem { Value = OtherValue, Text = "Other (enter manually)" });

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
