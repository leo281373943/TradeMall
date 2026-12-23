using System;
using System.Configuration;

namespace TradeMall.Common
{
    /// <summary>
    /// 网站配置读取器：连接字符串、站点信息、西联汇款收款信息
    /// 均从 Web.config 的 appSettings / connectionStrings 读取
    /// </summary>
    public static class AppConfig
    {
        private static string Setting(string key, string defaultValue)
        {
            string value = ConfigurationManager.AppSettings[key];
            return string.IsNullOrEmpty(value) ? defaultValue : value;
        }

        public static string ConnectionString
        {
            get
            {
                ConnectionStringSettings settings = ConfigurationManager.ConnectionStrings["TradeMallDB"];
                if (settings == null)
                {
                    throw new ConfigurationErrorsException("缺少连接字符串配置：TradeMallDB");
                }
                return settings.ConnectionString;
            }
        }

        public static string SiteName { get { return Setting("SiteName", "TradeMall 外贸商城"); } }
        public static string SiteUrl { get { return Setting("SiteUrl", "http://localhost"); } }

        /// <summary>西联汇款收款人名字</summary>
        public static string WuReceiverFirstName { get { return Setting("WU_ReceiverFirstName", "Receiver"); } }
        public static string WuReceiverLastName { get { return Setting("WU_ReceiverLastName", "Name"); } }
        public static string WuCountry { get { return Setting("WU_Country", "China"); } }
        public static string WuCity { get { return Setting("WU_City", "Shenzhen"); } }
        public static string WuQuestion { get { return Setting("WU_Question", "Your order number?"); } }
        public static string WuAnswer { get { return Setting("WU_Answer", "See order email"); } }
        public static string WuEmail { get { return Setting("WU_Email", "sales@example.com"); } }
        public static string OrderTokenSecret { get { return Setting("OrderTokenSecret", "TradeMall-OrderAccess-2026-ReplaceOnDeploy"); } }

        /// <summary>
        /// 读取后台可配置项（dbo.Settings）；数据库尚未升级或读取失败时回退到 Web.config
        /// 直接查库不缓存，确保后台“支付设置”保存后立即对结算页与 IPN 验签生效
        /// </summary>
        private static string DbSetting(string key, string fallback)
        {
            try
            {
                object value = SqlHelper.ExecuteScalar(
                    "SELECT SettingValue FROM dbo.Settings WHERE SettingKey = @Key",
                    SqlHelper.Param("@Key", key));
                string text = value == null || value == DBNull.Value ? string.Empty : value.ToString().Trim();
                return string.IsNullOrEmpty(text) ? fallback : text;
            }
            catch
            {
                return fallback;
            }
        }

        /// <summary>PayPal 商户收款邮箱（Business 账户，后台“支付设置”可修改）</summary>
        public static string PayPalBusiness
        {
            get { return DbSetting("PayPalBusiness", Setting("PayPal_Business", "business@example.com")); }
        }
        /// <summary>PayPal 模式：sandbox（沙箱）或 live（生产），后台“支付设置”可修改</summary>
        public static string PayPalMode
        {
            get { return DbSetting("PayPalMode", Setting("PayPal_Mode", "sandbox")).ToLowerInvariant(); }
        }
        public static bool PayPalIsSandbox { get { return PayPalMode != "live"; } }
        /// <summary>发起支付的 PayPal 端点</summary>
        public static string PayPalCheckoutUrl
        {
            get { return PayPalIsSandbox ? "https://www.sandbox.paypal.com/cgi-bin/webscr" : "https://www.paypal.com/cgi-bin/webscr"; }
        }
        /// <summary>IPN 异步通知验签端点（可用 PayPal_IpnVerifyUrl 覆盖，便于本地测试）</summary>
        public static string PayPalIpnVerifyUrl
        {
            get
            {
                string overrideUrl = Setting("PayPal_IpnVerifyUrl", "");
                if (!string.IsNullOrEmpty(overrideUrl)) return overrideUrl;
                return PayPalIsSandbox
                    ? "https://ipnpb.sandbox.paypal.com/cgi-bin/webscr"
                    : "https://ipnpb.paypal.com/cgi-bin/webscr";
            }
        }
        /// <summary>支付统一以美元结算</summary>
        public const string SettlementCurrency = "USD";
    }
}
