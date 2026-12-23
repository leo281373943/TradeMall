using System.Collections.Generic;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Common;
using TradeMall.Model;
using TradeMall.Web.Helpers;

namespace TradeMall.Web.Controllers
{
    /// <summary>商品评价提交</summary>
    public class ReviewController : BaseController
    {
        private readonly ProductReviewBLL _bll = new ProductReviewBLL();
        private readonly ProductQuestionBLL _questionBll = new ProductQuestionBLL();
        private readonly ProductBLL _productBll = new ProductBLL();
        private readonly OrderBLL _orderBll = new OrderBLL();

        [HttpPost]
        public ActionResult Submit(int productId, string name, string email, int rating, string title, string content)
        {
            if (!FormGuard.Allow("review", Request.UserHostAddress))
                TempData["Error"] = "Too many reviews submitted recently. Please try again later.";
            else
            try
            {
                string imageError;
                List<string> imageUrls = ImageUploadHelper.SaveReviewImages(Request.Files, "images", out imageError);
                if (imageError != null)
                {
                    TempData["Error"] = "Photo upload failed: " + imageError;
                }
                else
                {
                    Customer customer = CurrentCustomer;
                    string submitName = string.IsNullOrEmpty(name) && customer != null ? customer.Name : name;
                    string submitEmail = string.IsNullOrEmpty(email) && customer != null ? customer.Email : email;
                    // 仅真实购买过该商品且订单已达确认收款的客户才标记 Verified Purchase
                    bool verified = customer != null &&
                        _orderBll.HasPurchasedProduct(customer.Id, customer.Email, productId);
                    _bll.Submit(productId, submitName, submitEmail, rating, title, content, verified,
                        string.Join(",", imageUrls.ToArray()));
                    TempData["Message"] = "Thank you! Your review has been submitted for moderation.";
                }
            }
            catch (System.Exception)
            {
                TempData["Error"] = "We could not submit your review. Please check your input and try again.";
            }
            Product product = _productBll.GetById(productId);
            if (product == null) return RedirectToAction("List", "Product");
            return RedirectToRoute("ProductDetail", new { slug = product.Slug });
        }

        /// <summary>买家产品提问（进入待审核，商家回答并发布后前台显示）</summary>
        [HttpPost]
        public ActionResult AskQuestion(int productId, string name, string email, string country, string question)
        {
            if (!FormGuard.Allow("question", Request.UserHostAddress))
                TempData["Error"] = "Too many questions submitted recently. Please try again later.";
            else
            try
            {
                Customer customer = CurrentCustomer;
                string submitName = string.IsNullOrEmpty(name) && customer != null ? customer.Name : name;
                string submitEmail = string.IsNullOrEmpty(email) && customer != null ? customer.Email : email;
                string submitCountry = string.IsNullOrEmpty(country) && customer != null ? customer.Country : country;
                _questionBll.Submit(productId, submitName, submitEmail, submitCountry, question);
                TempData["Message"] = "Thank you! Your question has been submitted and will be answered by our team.";
            }
            catch (System.Exception)
            {
                TempData["Error"] = "We could not submit your question. Please check your input and try again.";
            }
            Product product = _productBll.GetById(productId);
            if (product == null) return RedirectToAction("List", "Product");
            return RedirectToRoute("ProductDetail", new { slug = product.Slug });
        }
    }
}
