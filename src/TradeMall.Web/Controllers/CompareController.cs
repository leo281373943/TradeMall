using System;
using System.Collections.Generic;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Model;
using TradeMall.Web.Helpers;

namespace TradeMall.Web.Controllers
{
    /// <summary>产品对比：Session 存储最多 4 个产品，B2B 选型对照</summary>
    public class CompareController : BaseController
    {
        private const string SessionKey = "TradeMall_Compare";
        private const int MaxItems = 4;
        private readonly ProductBLL _productBll = new ProductBLL();
        private readonly ProductReviewBLL _reviewBll = new ProductReviewBLL();

        private List<int> Ids
        {
            get
            {
                List<int> ids = Session[SessionKey] as List<int>;
                if (ids == null)
                {
                    ids = new List<int>();
                    Session[SessionKey] = ids;
                }
                return ids;
            }
        }

        public ActionResult Index()
        {
            List<int> ids = Ids;
            List<Product> products = new List<Product>();
            foreach (int id in ids)
            {
                Product p = _productBll.GetById(id);
                if (p != null && p.IsActive) products.Add(p);
            }

            List<string> specLabels = new List<string>();
            foreach (Product p in products)
            {
                if (p.Specs == null) continue;
                foreach (ProductSpec spec in p.Specs)
                {
                    if (!string.IsNullOrEmpty(spec.SpecName) && !specLabels.Contains(spec.SpecName))
                        specLabels.Add(spec.SpecName);
                }
            }

            ViewData["Products"] = products;
            ViewData["SpecLabels"] = specLabels;
            ViewData["Reviews"] = GetReviews(products);
            SetSeo("Compare Products", "Compare wholesale specifications, pricing and MOQ", "compare,wholesale", "/Compare");
            SetBreadcrumb("Home", "Compare Products");
            return View();
        }

        [HttpPost]
        public ActionResult Add(int productId)
        {
            Product product = _productBll.GetById(productId);
            if (product != null && product.IsActive)
            {
                List<int> ids = Ids;
                if (!ids.Contains(productId))
                {
                    if (ids.Count >= MaxItems) ids.RemoveAt(0);
                    ids.Add(productId);
                }
                TempData["Message"] = "Added to comparison: " + product.Name;
            }
            return RedirectBack();
        }

        [HttpPost]
        public ActionResult Remove(int productId)
        {
            Ids.Remove(productId);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public ActionResult Clear()
        {
            Ids.Clear();
            return RedirectToAction("Index");
        }

        private Dictionary<int, ReviewSummary> GetReviews(List<Product> products)
        {
            Dictionary<int, ReviewSummary> map = new Dictionary<int, ReviewSummary>();
            foreach (Product p in products) map[p.Id] = _reviewBll.GetSummary(p.Id);
            return map;
        }

        private ActionResult RedirectBack()
        {
            if (Request.UrlReferrer != null
                && Request.UrlReferrer.Host.Equals(Request.Url.Host, StringComparison.OrdinalIgnoreCase))
                return Redirect(Request.UrlReferrer.ToString());
            return RedirectToAction("Index");
        }
    }
}
