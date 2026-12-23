using System;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace TradeMall.Web
{
    public class MvcApplication : HttpApplication
    {
        protected void Application_Start()
        {
            MvcHandler.DisableMvcResponseHeader = true;
            GlobalFilters.Filters.Add(new Filters.ValidateAntiForgeryOnPostAttribute());
            GlobalFilters.Filters.Add(new Filters.AdminAuditAttribute());
            GlobalFilters.Filters.Add(new Filters.AdminPermissionAttribute());
            RegisterRoutes(RouteTable.Routes);
        }

        /// <summary>
        /// SEO 友好路由：产品详情 /product/{slug}.html，分类页 /category/{slug}.html
        /// </summary>
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");

            // 显式全部产品列表路由：避免 Url.Action("List","Product") 在带 slug 的详情页/分类页复用 slug 生成 /category/{slug}.html
            routes.MapRoute(
                "ProductList",
                "Product/List",
                new { controller = "Product", action = "List" }
            );

            routes.MapRoute(
                "ProductDetail",
                "product/{slug}.html",
                new { controller = "Product", action = "Details", slug = "" },
                new { slug = "[a-z0-9\\-]+" }
            );

            routes.MapRoute(
                "CategoryList",
                "category/{slug}.html",
                new { controller = "Product", action = "List", slug = "" },
                new { slug = "[a-z0-9\\-]+" }
            );

            routes.MapRoute(
                "ProductSearch",
                "search.html",
                new { controller = "Product", action = "Search" }
            );

            routes.MapRoute(
                "OrderPayment",
                "order/pay/{orderNo}",
                new { controller = "Order", action = "Payment", orderNo = "" }
            );

            routes.MapRoute(
                "ReferralLink",
                "ref/{code}",
                new { controller = "Distributor", action = "Refer", code = "" }
            );

            routes.MapRoute(
                "Sitemap",
                "sitemap.xml",
                new { controller = "Sitemap", action = "Index" }
            );

            routes.MapRoute(
                "Default",
                "{controller}/{action}/{id}",
                new { controller = "Home", action = "Index", id = UrlParameter.Optional }
            );
        }
    }
}
