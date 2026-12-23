using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.Web.Controllers
{
    public class HomeController : BaseController
    {
        private readonly ProductBLL _productBll = new ProductBLL();
        private readonly SiteContentBLL _contentBll = new SiteContentBLL();

        public ActionResult Index()
        {
            ViewData["Banners"] = _contentBll.GetBanners(true);
            ViewData["Featured"] = _productBll.GetFeatured(8);
            ViewData["Latest"] = _productBll.GetLatest(8);
            ViewData["Deals"] = _productBll.GetDeals(8);
            ViewData["BestSellers"] = _productBll.GetBestSellers(8);
            DistributorBLL distBll = new DistributorBLL();
            decimal maxRate = distBll.GetDefaultCommissionRate();
            foreach (DistributorLevel lv in distBll.GetLevels())
            {
                if (lv.CommissionRate > maxRate) maxRate = lv.CommissionRate;
            }
            ViewData["AffiliateMaxRate"] = maxRate;
            ViewData["AffiliateMinWithdraw"] = distBll.GetMinWithdrawAmount();
            SetSeo("Home", "Wholesale products from China. Factory price, worldwide shipping, PayPal & Western Union payment, affiliate commission program.",
                "wholesale,foreign trade,china supplier,affiliate commission", "/");
            SetBreadcrumb("Home");
            return View();
        }

        /// <summary>自定义错误页（隐藏内部异常细节）</summary>
        public ActionResult Error()
        {
            SetSeo("Error", "An error occurred while processing your request.", "error", "/Home/Error");
            return View("~/Views/Shared/Error.cshtml");
        }

        public ActionResult About()
        {
            SetSeo("About Us", "Learn about TradeMall, your reliable sourcing partner in China.", "about us,sourcing agent", "/Home/About");
            SetBreadcrumb("Home", "About Us");
            return View();
        }

        public ActionResult Contact()
        {
            SetSeo("Contact Us", "Contact TradeMall for wholesale inquiry and product sourcing.", "contact,wholesale inquiry", "/Home/Contact");
            SetBreadcrumb("Home", "Contact Us");
            return View();
        }

        [HttpPost]
        public ActionResult Contact(string name, string email, string country, string subject, string message)
        {
            if (!FormGuard.Allow("contact", Request.UserHostAddress))
                TempData["Error"] = "Too many inquiries submitted recently. Please try again later.";
            else
            {
                try
                {
                    _contentBll.SubmitInquiry(name, email, country, subject, message);
                    TempData["Message"] = "Thank you! Your inquiry has been received. Our sales team will reply within 24 hours.";
                }
                catch (System.Exception)
                {
                    TempData["Error"] = "We could not submit your inquiry. Please check your input and try again.";
                }
            }
            SetBreadcrumb("Home", "Contact Us");
            return View();
        }

        public ActionResult Faq()
        {
            SetSeo("FAQ", "Frequently asked questions about wholesale ordering, payment and shipping.",
                "faq,wholesale,shipping,western union", "/Home/Faq");
            SetBreadcrumb("Home", "FAQ");
            return View();
        }

        public ActionResult Shipping()
        {
            ViewData["ShippingMethods"] = _contentBll.GetShippingMethods();
            SetSeo("Shipping & Delivery", "Shipping options, delivery times and freight rates.",
                "shipping,delivery,freight", "/Home/Shipping");
            SetBreadcrumb("Home", "Shipping & Delivery");
            return View();
        }

        public ActionResult Returns()
        {
            SetSeo("Returns & Refunds", "Return policy and quality guarantee.",
                "returns,refund,guarantee", "/Home/Returns");
            SetBreadcrumb("Home", "Returns & Refunds");
            return View();
        }

        public ActionResult Privacy()
        {
            SetSeo("Privacy Policy", "How we collect, use and protect your data.",
                "privacy policy,gdpr,data protection", "/Home/Privacy");
            SetBreadcrumb("Home", "Privacy Policy");
            return View();
        }

        public ActionResult Terms()
        {
            SetSeo("Terms of Service", "Terms and conditions for wholesale orders.",
                "terms of service,wholesale terms", "/Home/Terms");
            SetBreadcrumb("Home", "Terms of Service");
            return View();
        }

        [HttpPost]
        public ActionResult Subscribe(string email)
        {
            if (!FormGuard.Allow("subscribe", Request.UserHostAddress))
                TempData["Error"] = "Too many subscription attempts. Please try again later.";
            else
            {
                try
                {
                    bool added = _contentBll.Subscribe(email);
                    TempData["Message"] = added
                        ? "Subscribed! You will receive our latest deals and new arrivals."
                        : "This email is already subscribed.";
                }
                catch (System.Exception)
                {
                    TempData["Error"] = "We could not process your subscription. Please check your email and try again.";
                }
            }
            return RedirectBackSafe();
        }
    }
}
