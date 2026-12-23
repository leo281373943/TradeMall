using System.Text;
using System.Web;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.Web.Controllers
{
    public class ProductController : BaseController
    {
        private readonly ProductBLL _productBll = new ProductBLL();
        private readonly ProductReviewBLL _reviewBll = new ProductReviewBLL();
        private readonly ProductQuestionBLL _questionBll = new ProductQuestionBLL();

        /// <summary>产品列表页：支持分类、排序、仅看促销、价格区间与 MOQ 筛选</summary>
        public ActionResult List(string slug, int page = 1, string sort = "", bool deals = false,
            decimal? minPrice = null, decimal? maxPrice = null, int? maxMoq = null)
        {
            return BuildList(slug, page, sort, deals, "List", minPrice, maxPrice, maxMoq);
        }

        /// <summary>促销专区</summary>
        public ActionResult Deals(int page = 1)
        {
            return BuildList(null, page, "", true, "List");
        }

        private ActionResult BuildList(string slug, int page, string sort, bool deals, string viewName,
            decimal? minPrice = null, decimal? maxPrice = null, int? maxMoq = null)
        {
            Category category = string.IsNullOrEmpty(slug) ? null : CategoryBll.GetBySlug(slug);
            int categoryId = category == null ? 0 : category.Id;

            int totalCount;
            const int pageSize = 12;
            ViewData["Products"] = _productBll.GetFiltered(categoryId, sort, deals, page, pageSize,
                out totalCount, minPrice, maxPrice, maxMoq);
            ViewData["TotalCount"] = totalCount;
            ViewData["PageIndex"] = page;
            ViewData["PageSize"] = pageSize;
            ViewData["Category"] = category;
            ViewData["Sort"] = sort;
            ViewData["DealsOnly"] = deals;
            ViewData["MinPrice"] = minPrice;
            ViewData["MaxPrice"] = maxPrice;
            ViewData["MaxMoq"] = maxMoq;

            SetSeo(
                deals ? "Special Deals" : (category == null ? "All Products" : category.Name),
                category == null ? "Browse all wholesale products." : (category.MetaDescription ?? category.Description),
                category == null ? "products,wholesale" : category.MetaKeywords,
                deals ? "/Product/Deals" : (string.IsNullOrEmpty(slug) ? "/product/list" : "category/" + slug + ".html"));

            SetBreadcrumb("Home", deals ? "Special Deals" : (category == null ? "All Products" : category.Name));
            return View(viewName);
        }

        /// <summary>产品详情页：加载多图相册、视频、规格参数、评价、相关推荐</summary>
        public ActionResult Details(string slug)
        {
            if (string.IsNullOrEmpty(slug)) return HttpNotFound();

            Product product = _productBll.GetBySlug(slug);
            if (product == null) return HttpNotFound();

            _productBll.IncrementView(product.Id);
            ViewData["Product"] = product;
            ViewData["Images"] = product.Images;
            ViewData["Specs"] = product.Specs;
            ViewData["Reviews"] = _reviewBll.GetByProduct(product.Id);
            ViewData["ReviewSummary"] = _reviewBll.GetSummary(product.Id);
            ViewData["Questions"] = _questionBll.GetByProduct(product.Id);
            ViewData["Related"] = _productBll.GetRelated(product.Id, product.CategoryId, 4);
            ViewData["Wishlisted"] = _wishlistBll.IsInWishlist(WishlistCustomerId, WishlistSessionId, product.Id);

            SetSeo(
                string.IsNullOrEmpty(product.MetaTitle) ? product.Name : product.MetaTitle,
                string.IsNullOrEmpty(product.MetaDescription)
                    ? StringHelper.Truncate(StringHelper.StripHtml(product.Description), 160)
                    : product.MetaDescription,
                string.IsNullOrEmpty(product.MetaKeywords) ? product.Name : product.MetaKeywords,
                "product/" + product.Slug + ".html");

            Category category = product.CategoryId > 0 ? CategoryBll.GetById(product.CategoryId) : null;
            SetBreadcrumb("Home", category == null ? "Products" : category.Name, product.Name);
            ViewData["StructuredData"] = BuildProductJsonLd(product);
            return View();
        }

        /// <summary>搜索结果页</summary>
        public ActionResult Search(string keyword, int page = 1)
        {
            int totalCount;
            const int pageSize = 12;
            ViewData["Products"] = _productBll.Search(keyword, page, pageSize, out totalCount);
            ViewData["TotalCount"] = totalCount;
            ViewData["PageIndex"] = page;
            ViewData["PageSize"] = pageSize;
            ViewData["Keyword"] = keyword;

            SetSeo("Search: " + keyword, "Search results for " + keyword, keyword,
                "search.html?keyword=" + Server.UrlEncode(keyword ?? string.Empty));
            SetBreadcrumb("Home", "Search");
            return View();
        }

        /// <summary>生成 Product / Offer 结构化数据（含 AggregateRating，SEO 富摘要）</summary>
        private string BuildProductJsonLd(Product product)
        {
            string url = SeoHelper.AbsoluteUrl(AppConfig.SiteUrl, "product/" + product.Slug + ".html");
            string image = string.IsNullOrEmpty(product.MainImage)
                ? string.Empty
                : SeoHelper.AbsoluteUrl(AppConfig.SiteUrl, product.MainImage);
            string description = StringHelper.Truncate(StringHelper.StripHtml(product.Description), 200);
            ReviewSummary summary = _reviewBll.GetSummary(product.Id);

            StringBuilder sb = new StringBuilder();
            sb.Append("<script type=\"application/ld+json\">");
            sb.Append("{\"@context\":\"http://schema.org\",\"@type\":\"Product\",\"name\":\"");
            sb.Append(HttpUtility.JavaScriptStringEncode(product.Name));
            sb.Append("\",\"image\":\"").Append(HttpUtility.JavaScriptStringEncode(image)).Append("\"");
            sb.Append(",\"description\":\"").Append(HttpUtility.JavaScriptStringEncode(description)).Append("\"");
            sb.Append(",\"sku\":\"").Append(HttpUtility.JavaScriptStringEncode(
                string.IsNullOrEmpty(product.ModelNumber) ? product.Id.ToString() : product.ModelNumber)).Append("\"");
            if (summary.Count > 0)
            {
                sb.Append(",\"aggregateRating\":{\"@type\":\"AggregateRating\",\"ratingValue\":");
                sb.Append(summary.AverageRating.ToString(System.Globalization.CultureInfo.InvariantCulture));
                sb.Append(",\"reviewCount\":").Append(summary.Count).Append("}");
            }
            sb.Append(",\"offers\":{\"@type\":\"Offer\",\"priceCurrency\":\"USD\",\"price\":");
            sb.Append(product.EffectivePrice.ToString(System.Globalization.CultureInfo.InvariantCulture));
            sb.Append(",\"availability\":\"").Append(product.Stock > 0 ? "http://schema.org/InStock" : "http://schema.org/OutOfStock");
            sb.Append("\",\"url\":\"").Append(HttpUtility.JavaScriptStringEncode(url)).Append("\"}}");
            sb.Append("</script>");
            return sb.ToString();
        }
    }
}
