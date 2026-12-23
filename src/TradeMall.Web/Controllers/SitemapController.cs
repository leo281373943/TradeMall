using System.Collections.Generic;
using System.Text;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.Web.Controllers
{
    /// <summary>
    /// 动态生成 sitemap.xml，供搜索引擎收录
    /// </summary>
    public class SitemapController : Controller
    {
        private readonly ProductBLL _productBll = new ProductBLL();
        private readonly CategoryBLL _categoryBll = new CategoryBLL();

        public ActionResult Index()
        {
            List<SeoHelper.SitemapUrl> urls = new List<SeoHelper.SitemapUrl>();
            string site = AppConfig.SiteUrl;

            urls.Add(new SeoHelper.SitemapUrl
            {
                Location = SeoHelper.AbsoluteUrl(site, "/"),
                ChangeFreq = "daily",
                Priority = "1.0"
            });
            urls.Add(new SeoHelper.SitemapUrl
            {
                Location = SeoHelper.AbsoluteUrl(site, "/product/list"),
                ChangeFreq = "daily",
                Priority = "0.8"
            });
            string[] infoPages = new string[]
            {
                "/Product/Deals", "/Home/About", "/Home/Contact", "/Home/Faq",
                "/Home/Shipping", "/Home/Returns", "/Distributor/Program", "/Distributor/Apply"
            };
            foreach (string page in infoPages)
            {
                urls.Add(new SeoHelper.SitemapUrl
                {
                    Location = SeoHelper.AbsoluteUrl(site, page),
                    ChangeFreq = "monthly",
                    Priority = "0.5"
                });
            }

            List<Category> categories = _categoryBll.GetAll(true);
            foreach (Category category in categories)
            {
                urls.Add(new SeoHelper.SitemapUrl
                {
                    Location = SeoHelper.AbsoluteUrl(site, "category/" + category.Slug + ".html"),
                    LastModified = category.CreatedOn,
                    ChangeFreq = "weekly",
                    Priority = "0.7"
                });
            }

            int total;
            _productBll.GetByCategory(0, 1, 1, out total);
            if (total > 0)
            {
                List<Product> products = _productBll.GetByCategory(0, 1, total, out total);
                foreach (Product product in products)
                {
                    urls.Add(new SeoHelper.SitemapUrl
                    {
                        Location = SeoHelper.AbsoluteUrl(site, "product/" + product.Slug + ".html"),
                        LastModified = product.CreatedOn,
                        ChangeFreq = "weekly",
                        Priority = "0.9"
                    });
                }
            }

            string xml = SeoHelper.BuildSitemapXml(urls);
            return Content(xml, "text/xml", Encoding.UTF8);
        }
    }
}
