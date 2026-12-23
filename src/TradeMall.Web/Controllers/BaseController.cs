using System;
using System.Collections.Generic;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.Web.Controllers
{
    /// <summary>
    /// 所有前台控制器的基类：统一注入 SEO 信息与导航分类
    /// </summary>
    public class BaseController : Controller
    {
        protected const string RefCodeSessionKey = "TradeMall_RefCode";
        protected const string CustomerSessionKey = "TradeMall_CustomerId";
        protected const string WishlistSessionKey = "TradeMall_WishlistSid";
        protected readonly CategoryBLL CategoryBll = new CategoryBLL();
        private readonly DistributorBLL _distributorBll = new DistributorBLL();
        private readonly CustomerBLL _customerBll = new CustomerBLL();
        protected readonly WishlistBLL _wishlistBll = new WishlistBLL();

        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            base.OnActionExecuting(filterContext);
            if (ViewData["Categories"] == null)
            {
                ViewData["Categories"] = CategoryBll.GetRootCategories();
            }

            // 捕获推广码：?ref=CODE 或 /ref/CODE，写入 Session 直到下单完成
            string code = filterContext.HttpContext.Request.QueryString["ref"];
            if (string.IsNullOrEmpty(code))
            {
                string routeCode = filterContext.RouteData.Values["code"] as string;
                if (!string.IsNullOrEmpty(routeCode)) code = routeCode;
            }
            if (!string.IsNullOrEmpty(code))
            {
                Distributor distributor = _distributorBll.GetByCode(code.Trim());
                if (distributor != null)
                {
                    Session[RefCodeSessionKey] = distributor.Code;
                    ViewData["Referrer"] = distributor;
                }
            }

            if (ViewData["Referrer"] == null && Session[RefCodeSessionKey] != null)
            {
                ViewData["Referrer"] = _distributorBll.GetByCode(Session[RefCodeSessionKey].ToString());
            }

            ViewData["CurrentCustomer"] = CurrentCustomer;
            ViewData["WishlistCount"] = _wishlistBll.Count(
                CurrentCustomer != null ? (int?)CurrentCustomer.Id : null, WishlistSessionId);

            List<int> compareIds = Session["TradeMall_Compare"] as List<int>;
            ViewData["CompareCount"] = compareIds == null ? 0 : compareIds.Count;
        }

        /// <summary>游客收藏夹会话标识（登录后合并到客户）</summary>
        protected string WishlistSessionId
        {
            get
            {
                string sid = Session[WishlistSessionKey] as string;
                if (string.IsNullOrEmpty(sid))
                {
                    sid = Guid.NewGuid().ToString("N");
                    Session[WishlistSessionKey] = sid;
                }
                return sid;
            }
        }

        /// <summary>当前收藏夹的归属条件</summary>
        protected int? WishlistCustomerId
        {
            get { return CurrentCustomer != null ? (int?)CurrentCustomer.Id : null; }
        }

        /// <summary>当前登录的客户（未登录为 null）</summary>
        protected Customer CurrentCustomer
        {
            get
            {
                if (Session[CustomerSessionKey] == null) return null;
                int id;
                if (!int.TryParse(Session[CustomerSessionKey].ToString(), out id)) return null;
                return _customerBll.GetById(id);
            }
        }

        /// <summary>当前访客绑定的分销商（推广码有效时）</summary>
        protected Distributor CurrentReferrer
        {
            get { return ViewData["Referrer"] as Distributor; }
        }

        /// <summary>下单后清除推广码绑定</summary>
        protected void ClearReferral()
        {
            Session[RefCodeSessionKey] = null;
        }

        /// <summary>
        /// 安全返回上一页：仅允许同域 Referer 或站内相对路径，防止开放重定向
        /// </summary>
        protected ActionResult RedirectBackSafe(string fallbackAction = "Index", string fallbackController = "Home")
        {
            Uri referrer = Request.UrlReferrer;
            if (referrer != null && referrer.IsAbsoluteUri &&
                string.Equals(referrer.Host, Request.Url.Host, StringComparison.OrdinalIgnoreCase) &&
                referrer.Port == Request.Url.Port)
            {
                return Redirect(referrer.PathAndQuery);
            }
            return RedirectToAction(fallbackAction, fallbackController);
        }

        /// <summary>
        /// 登录成功后重建会话标识（防会话固定），同时保留购物车、收藏、对比与推广码等游客态
        /// </summary>
        protected void RenewSessionAfterLogin()
        {
            const string cartKey = "TradeMall_Cart";
            const string couponKey = "TradeMall_Coupon";
            const string compareKey = "TradeMall_Compare";
            object cart = Session[cartKey];
            object coupon = Session[couponKey];
            object compare = Session[compareKey];
            object refCode = Session[RefCodeSessionKey];
            object wishlistSid = Session[WishlistSessionKey];

            Session.Clear(); // 清除旧会话内一切预置数据，阻断会话固定延续
            Session[cartKey] = cart;
            Session[couponKey] = coupon;
            Session[compareKey] = compare;
            Session[RefCodeSessionKey] = refCode;
            Session[WishlistSessionKey] = wishlistSid;
        }

        /// <summary>
        /// 设置页面的 SEO 元素：Title / Description / Keywords / Canonical / 面包屑
        /// </summary>
        protected void SetSeo(string title, string description, string keywords, string canonicalPath)
        {
            ViewData["MetaTitle"] = SeoHelper.PageTitle(title, AppConfig.SiteName);
            ViewData["MetaDescription"] = description ?? AppConfig.SiteName;
            ViewData["MetaKeywords"] = keywords ?? string.Empty;
            ViewData["Canonical"] = SeoHelper.AbsoluteUrl(AppConfig.SiteUrl,
                canonicalPath ?? Request.Path);
        }

        protected void SetBreadcrumb(params string[] items)
        {
            ViewData["Breadcrumb"] = items;
        }
    }
}
