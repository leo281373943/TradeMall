using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.Web.Controllers
{
    /// <summary>商品评价提交</summary>
    public class ReviewController : BaseController
    {
        private readonly ProductReviewBLL _bll = new ProductReviewBLL();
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
                Customer customer = CurrentCustomer;
                string submitName = string.IsNullOrEmpty(name) && customer != null ? customer.Name : name;
                string submitEmail = string.IsNullOrEmpty(email) && customer != null ? customer.Email : email;
                // 仅真实购买过该商品且订单已达确认收款的客户才标记 Verified Purchase
                bool verified = customer != null &&
                    _orderBll.HasPurchasedProduct(customer.Id, customer.Email, productId);
                _bll.Submit(productId, submitName, submitEmail, rating, title, content, verified);
                TempData["Message"] = "Thank you! Your review has been submitted for moderation.";
            }
            catch (System.Exception)
            {
                TempData["Error"] = "We could not submit your review. Please check your input and try again.";
            }
            Product product = _productBll.GetById(productId);
            if (product == null) return RedirectToAction("List", "Product");
            return RedirectToRoute("ProductDetail", new { slug = product.Slug });
        }
    }
}
