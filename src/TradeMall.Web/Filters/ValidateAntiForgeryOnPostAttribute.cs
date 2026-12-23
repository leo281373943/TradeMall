using System;
using System.Web.Helpers;
using System.Web.Mvc;

namespace TradeMall.Web.Filters
{
    /// <summary>
    /// 全局 CSRF 防护：对所有 POST 请求校验 __RequestVerificationToken 表单令牌与Cookie是否匹配。
    /// 所有 POST 表单必须输出 @Html.AntiForgeryToken()。
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true, AllowMultiple = false)]
    public sealed class ValidateAntiForgeryOnPostAttribute : FilterAttribute, IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationContext filterContext)
        {
            if (filterContext == null) throw new ArgumentNullException("filterContext");
            if (string.Equals(filterContext.HttpContext.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
            {
                // PayPal IPN 由 PayPal 服务器发起，无法携带本站 CSRF 令牌；
                // 该端点改用回传 PayPal 验签 + 商户/金额/币种/交易号校验防护
                string controller = filterContext.RouteData.Values["controller"] as string;
                string action = filterContext.RouteData.Values["action"] as string;
                if (string.Equals(controller, "Order", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(action, "PayPalIpn", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
                AntiForgery.Validate();
            }
        }
    }
}
