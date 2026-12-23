using System;
using System.Web;
using System.Web.Mvc;
using TradeMall.Web.Helpers;

namespace TradeMall.Web.Controllers
{
    /// <summary>多币种切换：仅影响展示，写入 Cookie 后返回来源页</summary>
    public class CurrencyController : BaseController
    {
        public ActionResult Set(string code, string returnUrl)
        {
            if (!CurrencyHelper.IsSupported(code)) code = "USD";
            code = code.ToUpperInvariant();

            HttpCookie cookie = new HttpCookie(CurrencyHelper.CookieName, code);
            cookie.Expires = DateTime.Now.AddDays(30);
            cookie.Path = "/";
            Response.Cookies.Set(cookie);

            return RedirectToLocal(returnUrl);
        }

        private ActionResult RedirectToLocal(string returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl)
                && returnUrl.StartsWith("/")
                && !returnUrl.StartsWith("//")
                && !returnUrl.StartsWith("/\\"))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }
    }
}
