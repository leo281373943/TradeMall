using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web;
using TradeMall.DAL;

namespace TradeMall.Web.Helpers
{
    /// <summary>
    /// 多币种展示层：数据库/订单/佣金/西联金额一律以 USD 为基准，仅前台展示按汇率换算。
    /// 汇率可在后台 Settings 中配置（CurrencyRate_EUR 等），访客选择存 Cookie。
    /// </summary>
    public static class CurrencyHelper
    {
        public const string CookieName = "TradeMall_Currency";
        private const string ItemsKey = "TradeMall_CurrencyRates";

        private static readonly Dictionary<string, string> Symbols = new Dictionary<string, string>
        {
            { "USD", "$" }, { "EUR", "€" }, { "GBP", "£" }, { "CNY", "¥" }
        };

        private static readonly Dictionary<string, decimal> DefaultRates = new Dictionary<string, decimal>
        {
            { "USD", 1m }, { "EUR", 0.92m }, { "GBP", 0.79m }, { "CNY", 7.20m }
        };

        /// <summary>支持的币种代码（按展示顺序）</summary>
        public static string[] Codes
        {
            get { return new string[] { "USD", "EUR", "GBP", "CNY" }; }
        }

        public static bool IsSupported(string code)
        {
            return !string.IsNullOrEmpty(code) && Symbols.ContainsKey(code.ToUpperInvariant());
        }

        /// <summary>当前访客选择的币种（Cookie），默认 USD</summary>
        public static string CurrentCode
        {
            get
            {
                HttpContext ctx = HttpContext.Current;
                if (ctx != null && ctx.Request != null && ctx.Request.Cookies != null)
                {
                    HttpCookie cookie = ctx.Request.Cookies[CookieName];
                    if (cookie != null && IsSupported(cookie.Value))
                        return cookie.Value.ToUpperInvariant();
                }
                return "USD";
            }
        }

        public static string Symbol(string code)
        {
            string symbol;
            return Symbols.TryGetValue(code, out symbol) ? symbol : "$";
        }

        public static string CurrentSymbol
        {
            get { return Symbol(CurrentCode); }
        }

        /// <summary>当前请求的汇率表（从 Settings 读取，按请求缓存）</summary>
        public static Dictionary<string, decimal> GetRates()
        {
            HttpContext ctx = HttpContext.Current;
            if (ctx != null && ctx.Items != null)
            {
                object cached = ctx.Items[ItemsKey];
                if (cached is Dictionary<string, decimal>) return (Dictionary<string, decimal>)cached;
            }

            Dictionary<string, decimal> rates = new Dictionary<string, decimal>(DefaultRates);
            try
            {
                SettingDAL settings = new SettingDAL();
                foreach (string code in Codes)
                {
                    if (code == "USD") continue;
                    decimal rate = settings.GetDecimal("CurrencyRate_" + code, DefaultRates[code]);
                    if (rate > 0) rates[code] = rate;
                }
            }
            catch
            {
                // 设置表不可用时回退默认汇率，不影响页面展示
            }
            if (ctx != null && ctx.Items != null) ctx.Items[ItemsKey] = rates;
            return rates;
        }

        public static decimal Rate(string code)
        {
            Dictionary<string, decimal> rates = GetRates();
            decimal rate;
            return rates.TryGetValue(code, out rate) ? rate : 1m;
        }

        public static decimal CurrentRate
        {
            get { return Rate(CurrentCode); }
        }

        /// <summary>汇率说明，如 "1 USD = 0.92 EUR"</summary>
        public static string CurrencyNote
        {
            get
            {
                string code = CurrentCode;
                if (code == "USD") return string.Empty;
                return "1 USD = " + Rate(code).ToString("0.00", CultureInfo.InvariantCulture) + " " + code;
            }
        }

        /// <summary>把 USD 基准金额换算为当前币种数值</summary>
        public static decimal Convert(decimal usdAmount)
        {
            return usdAmount * CurrentRate;
        }

        /// <summary>把 USD 基准金额格式化为当前币种展示字符串</summary>
        public static string Format(decimal usdAmount)
        {
            return CurrentSymbol + Convert(usdAmount).ToString("0.00", CultureInfo.InvariantCulture);
        }
    }
}
