using System.Collections.Generic;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Model;

namespace TradeMall.Web.Controllers
{
    /// <summary>
    /// 购物车控制器（基于 Session，无需登录即可使用）
    /// </summary>
    public class CartController : BaseController
    {
        private const string CartSessionKey = "TradeMall_Cart";
        private const string CouponSessionKey = "TradeMall_Coupon";
        private readonly ProductBLL _productBll = new ProductBLL();

        private List<CartItem> Cart
        {
            get
            {
                List<CartItem> cart = Session[CartSessionKey] as List<CartItem>;
                if (cart == null)
                {
                    cart = new List<CartItem>();
                    Session[CartSessionKey] = cart;
                }
                return cart;
            }
            set { Session[CartSessionKey] = value; }
        }

        private decimal CartTotal
        {
            get
            {
                decimal total = 0;
                foreach (CartItem item in Cart) total += item.Subtotal;
                return total;
            }
        }

        public ActionResult Index()
        {
            ViewData["CartItems"] = Cart;
            ViewData["TotalAmount"] = CartTotal;
            SetSeo("Shopping Cart", "Your shopping cart", "cart,shopping", "/Cart");
            SetBreadcrumb("Home", "Shopping Cart");
            return View();
        }

        [HttpPost]
        public ActionResult Add(int productId, int quantity)
        {
            Product product = _productBll.GetById(productId);
            if (product != null && product.IsActive)
            {
                int moq = product.Moq > 0 ? product.Moq : 1;
                if (quantity < moq) quantity = moq;
                if (quantity > product.Stock) quantity = product.Stock;
                if (quantity > 0)
                {
                    List<CartItem> cart = Cart;
                    CartItem existing = null;
                    foreach (CartItem item in cart)
                    {
                        if (item.ProductId == productId) { existing = item; break; }
                    }

                    if (existing != null)
                    {
                        existing.Quantity += quantity;
                        if (existing.Quantity > product.Stock) existing.Quantity = product.Stock;
                        existing.UnitPrice = product.GetTierPrice(existing.Quantity);
                    }
                    else
                    {
                        cart.Add(new CartItem
                        {
                            ProductId = product.Id,
                            ProductName = product.Name,
                            Slug = product.Slug,
                            MainImage = product.MainImage,
                            UnitPrice = product.GetTierPrice(quantity),
                            Quantity = quantity
                        });
                    }
                    Cart = cart;
                    TempData["Message"] = "Added to cart (MOQ " + moq + ")";
                }
                else
                {
                    TempData["Error"] = "This product is out of stock";
                }
            }
            else
            {
                TempData["Error"] = "This product is unavailable";
            }
            return RedirectBackSafe();
        }

        [HttpPost]
        public ActionResult Update(int productId, int quantity)
        {
            List<CartItem> cart = Cart;
            CartItem target = null;
            foreach (CartItem item in cart)
            {
                if (item.ProductId == productId) { target = item; break; }
            }
            if (target != null)
            {
                if (quantity <= 0) cart.Remove(target);
                else
                {
                    Product product = _productBll.GetById(productId);
                    if (product == null || !product.IsActive || product.Stock <= 0)
                    {
                        cart.Remove(target); // 商品已下架/无库存
                    }
                    else
                    {
                        int moq = product.Moq > 0 ? product.Moq : 1;
                        if (quantity < moq) quantity = moq;                       // 不低于起订量
                        if (quantity > product.Stock) quantity = product.Stock;   // 不超过库存
                        target.Quantity = quantity;
                        target.UnitPrice = product.GetTierPrice(quantity);        // 按数量同步阶梯价
                    }
                }
            }
            Cart = cart;
            return RedirectToAction("Index");
        }

        [HttpPost]
        public ActionResult Remove(int productId)
        {
            List<CartItem> cart = Cart;
            CartItem target = null;
            foreach (CartItem item in cart)
            {
                if (item.ProductId == productId) { target = item; break; }
            }
            if (target != null) cart.Remove(target);
            Cart = cart;
            return RedirectToAction("Index");
        }

        [HttpPost]
        public ActionResult Clear()
        {
            Cart = new List<CartItem>();
            Session[CouponSessionKey] = null;
            return RedirectToAction("Index");
        }

        /// <summary>应用优惠码</summary>
        [HttpPost]
        public ActionResult ApplyCoupon(string code)
        {
            try
            {
                Coupon coupon = new CouponBLL().Validate(code, CartTotal);
                Session[CouponSessionKey] = coupon.Code;
                TempData["Message"] = "Coupon applied: " + coupon.Code + " (" + coupon.DisplayValue + ")";
            }
            catch (System.Exception ex)
            {
                Session[CouponSessionKey] = null;
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        public ActionResult RemoveCoupon()
        {
            Session[CouponSessionKey] = null;
            return RedirectToAction("Index");
        }
    }
}
