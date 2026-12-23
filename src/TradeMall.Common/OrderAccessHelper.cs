using System;
using System.Security.Cryptography;
using System.Text;

namespace TradeMall.Common
{
    /// <summary>
    /// 订单访问令牌：以订单号 + 客户邮箱生成 HMAC 签名，
    /// 使付款/汇款提交/成功页只能由订单归属人（下单成功、登录匹配或订单追踪校验通过）访问。
    /// </summary>
    public static class OrderAccessHelper
    {
        public static string CreateToken(string orderNo, string email)
        {
            if (string.IsNullOrEmpty(orderNo) || string.IsNullOrEmpty(email)) return string.Empty;
            string data = orderNo.Trim().ToLowerInvariant() + "|" + email.Trim().ToLowerInvariant();
            byte[] key = Encoding.UTF8.GetBytes(AppConfig.OrderTokenSecret);
            using (HMACSHA256 hmac = new HMACSHA256(key))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        public static bool Validate(string orderNo, string email, string token)
        {
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(orderNo) || string.IsNullOrEmpty(email))
                return false;
            string expected = CreateToken(orderNo, email);
            if (expected.Length == 0 || token.Length != expected.Length) return false;
            return string.Equals(expected, token.ToLowerInvariant(), StringComparison.Ordinal);
        }
    }
}
