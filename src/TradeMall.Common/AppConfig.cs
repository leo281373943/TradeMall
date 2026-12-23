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
    }
}
