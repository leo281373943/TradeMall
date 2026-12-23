using System.Collections.Generic;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Model;

namespace TradeMall.Web.Controllers
{
    /// <summary>收藏夹（游客基于会话，登录客户自动归集）</summary>
    public class WishlistController : BaseController
    {
        private readonly WishlistBLL _bll = new WishlistBLL();

        public ActionResult Index()
        {
            List<WishlistItem> items = _bll.GetForCustomer(WishlistCustomerId, WishlistSessionId);
            ViewData["Items"] = items;
            SetSeo("My Wishlist", "Your saved products", "wishlist,saved", "/Wishlist");
            SetBreadcrumb("Home", "My Wishlist");
            return View();
        }

        [HttpPost]
        public ActionResult Add(int productId)
        {
            _bll.Add(WishlistCustomerId, WishlistSessionId, productId);
            TempData["Message"] = "Added to your wishlist";
            return RedirectBack();
        }

        [HttpPost]
        public ActionResult Remove(int productId)
        {
            _bll.Remove(WishlistCustomerId, WishlistSessionId, productId);
            TempData["Message"] = "Removed from your wishlist";
            return RedirectBack();
        }

        private ActionResult RedirectBack()
        {
            return RedirectBackSafe("Index", "Wishlist");
        }
    }
}
