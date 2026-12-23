using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Web;

namespace TradeMall.Common
{
    /// <summary>
    /// PayPal 标准支付（PayPal Standard Checkout + IPN）辅助类，兼容 .NET Framework 3.5
    /// 所有订单统一以 USD 结算；IPN 必须回传 PayPal 验签并校验商户/金额/币种后才入账
    /// </summary>
    public static class PayPalHelper
    {
        public const string MethodWesternUnion = "WesternUnion";
        public const string MethodPayPal = "PayPal";

        public static bool IsValidMethod(string method)
        {
            return string.Equals(method, MethodWesternUnion, StringComparison.OrdinalIgnoreCase)
                || string.Equals(method, MethodPayPal, StringComparison.OrdinalIgnoreCase);
        }

        public static string NormalizeMethod(string method)
        {
            if (string.Equals(method, MethodPayPal, StringComparison.OrdinalIgnoreCase)) return MethodPayPal;
            return MethodWesternUnion;
        }

        public static string MethodLabel(string method)
        {
            return string.Equals(method, MethodPayPal, StringComparison.OrdinalIgnoreCase)
                ? "PayPal" : "Western Union";
        }

        private static string BaseUrl(string siteUrl)
        {
            string url = string.IsNullOrEmpty(siteUrl) ? AppConfig.SiteUrl : siteUrl;
            return url.TrimEnd('/') + "/";
        }

        /// <summary>生成跳转到 PayPal 的隐藏表单字段（cmd=_xclick）</summary>
        public static Dictionary<string, string> BuildCheckoutFields(string orderNo, decimal amount, string token, string siteUrl)
        {
            string baseUrl = BaseUrl(siteUrl);
            string access = HttpUtility.UrlEncode(token ?? string.Empty);
            string encodedOrderNo = HttpUtility.UrlEncode(orderNo);
            Dictionary<string, string> fields = new Dictionary<string, string>();
            fields["cmd"] = "_xclick";
            fields["business"] = AppConfig.PayPalBusiness;
            fields["lc"] = "US";
            fields["item_name"] = "Order " + orderNo + " - " + AppConfig.SiteName;
            fields["item_number"] = orderNo;
            fields["amount"] = amount.ToString("0.00", CultureInfo.InvariantCulture);
            fields["currency_code"] = AppConfig.SettlementCurrency;
            fields["no_shipping"] = "1"; // 收货地址已在商城结算页收集
            fields["no_note"] = "1";
            fields["invoice"] = orderNo; // 唯一发票号，用于幂等与订单关联
            fields["custom"] = orderNo;
            fields["return"] = baseUrl + "Order/PayPalReturn?orderNo=" + encodedOrderNo + "&ot=" + access;
            fields["cancel_return"] = baseUrl + "Order/PayPalCancel?orderNo=" + encodedOrderNo + "&ot=" + access;
            fields["notify_url"] = baseUrl + "Order/PayPalIpn";
            fields["bn"] = "TradeMall_SP";
            return fields;
        }

        /// <summary>解析 PayPal IPN 原始表单报文（UTF-8）</summary>
        public static Dictionary<string, string> ParseIpn(string rawBody)
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(rawBody)) return result;
            NameValueCollection query = HttpUtility.ParseQueryString(rawBody);
            foreach (string key in query.AllKeys)
            {
                if (string.IsNullOrEmpty(key)) continue;
                result[key.Trim()] = query[key] ?? string.Empty;
            }
            return result;
        }

        /// <summary>
        /// 将原始 IPN 报文连同 cmd=_notify-validate 回传 PayPal 验签。
        /// 返回 VERIFIED / INVALID / ERROR（网络或协议异常）
        /// </summary>
        public static string VerifyIpn(string rawBody, string verifyUrl)
        {
            if (string.IsNullOrEmpty(rawBody)) return "ERROR";
            string url = string.IsNullOrEmpty(verifyUrl) ? AppConfig.PayPalIpnVerifyUrl : verifyUrl;
            string payload = "cmd=_notify-validate&" + rawBody;
            byte[] bytes = Encoding.UTF8.GetBytes(payload);

            try
            {
                // PayPal 要求 TLS 1.2；.NET 4.0 目标框架通过 3072 强制启用（兼容 3.5 编译）
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = "POST";
                request.ContentType = "application/x-www-form-urlencoded";
                request.ContentLength = bytes.Length;
                request.Timeout = 15000;
                request.UserAgent = "TradeMall-IPN-Verifier";
                using (Stream stream = request.GetRequestStream())
                {
                    stream.Write(bytes, 0, bytes.Length);
                }
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                    {
                        return (reader.ReadToEnd() ?? string.Empty).Trim();
                    }
                }
            }
            catch
            {
                return "ERROR";
            }
        }

        /// <summary>
        /// 校验 IPN 关键字段：收款商户、订单号、币种、状态、金额与交易号。
        /// 金额允许 0.01 的汇率/舍入容差，但不得低于订单金额。
        /// </summary>
        public static bool ValidateIpnFields(Dictionary<string, string> ipn, string orderNo, decimal orderAmount, out string error)
        {
            error = string.Empty;
            if (ipn == null || string.IsNullOrEmpty(orderNo))
            {
                error = "缺少 IPN 或订单信息";
                return false;
            }

            string txnId = Get(ipn, "txn_id");
            string invoice = Get(ipn, "invoice");
            string receiver = Get(ipn, "receiver_email");
            string currency = Get(ipn, "mc_currency");
            string status = Get(ipn, "payment_status");
            string gross = Get(ipn, "mc_gross");

            if (string.IsNullOrEmpty(txnId) || txnId.Length > 100)
            {
                error = "缺少有效的 PayPal 交易号";
                return false;
            }
            if (!string.Equals(invoice, orderNo, StringComparison.OrdinalIgnoreCase))
            {
                error = "IPN 发票号与订单号不匹配";
                return false;
            }
            if (!string.Equals(receiver, AppConfig.PayPalBusiness, StringComparison.OrdinalIgnoreCase))
            {
                error = "IPN 收款商户与配置不符";
                return false;
            }
            if (!string.Equals(currency, AppConfig.SettlementCurrency, StringComparison.OrdinalIgnoreCase))
            {
                error = "IPN 币种非美元，拒绝入账";
                return false;
            }
            if (!string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase))
            {
                error = "IPN 支付状态非 Completed";
                return false;
            }
            decimal paid;
            if (!decimal.TryParse(gross, NumberStyles.Number, CultureInfo.InvariantCulture, out paid))
            {
                error = "IPN 金额格式无效";
                return false;
            }
            if (paid < orderAmount - 0.01m)
            {
                error = "IPN 实付金额低于订单应付金额";
                return false;
            }
            return true;
        }

        public static string Get(Dictionary<string, string> ipn, string key)
        {
            string value;
            return ipn != null && ipn.TryGetValue(key, out value) ? (value ?? string.Empty).Trim() : string.Empty;
        }
    }
}
