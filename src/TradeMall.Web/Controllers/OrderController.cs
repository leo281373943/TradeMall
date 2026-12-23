using System;
using System.Collections.Generic;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Common;
using TradeMall.Model;
using TradeMall.Web.Models;

namespace TradeMall.Web.Controllers
{
    /// <summary>
    /// 下单与支付流程控制器
    /// 支持 PayPal 标准支付（IPN 异步验签自动确认）与西联汇款（提交 MTCN 后台核验）
    /// 流程：填写收货信息并选择支付方式 -> 生成订单 -> 跳转 PayPal 或查看汇款指引 -> 确认收款 -> 发货
    /// </summary>
    public class OrderController : BaseController
    {
        private const string CartSessionKey = "TradeMall_Cart";
        private const string CouponSessionKey = "TradeMall_Coupon";
        private readonly OrderBLL _orderBll = new OrderBLL();
        private readonly PaymentBLL _paymentBll = new PaymentBLL();
        private readonly SiteContentBLL _contentBll = new SiteContentBLL();
        private readonly CouponBLL _couponBll = new CouponBLL();
        private readonly ProductBLL _productBll = new ProductBLL();
        private readonly MemberBLL _memberBll = new MemberBLL();

        private decimal GetMemberDiscount(decimal subtotal, out MemberLevel level)
        {
            level = _memberBll.GetCurrentLevel(CurrentCustomer);
            return level == null ? 0 : decimal.Round(subtotal * level.DiscountRate, 2);
        }

        private List<CartItem> CurrentCart
        {
            get { return Session[CartSessionKey] as List<CartItem> ?? new List<CartItem>(); }
        }

        private static decimal TotalOf(List<CartItem> cart)
        {
            decimal total = 0;
            foreach (CartItem item in cart) total += item.Subtotal;
            return total;
        }

        private decimal CartWeight(List<CartItem> cart)
        {
            decimal weight = 0;
            foreach (CartItem item in cart)
            {
                Product p = _productBll.GetById(item.ProductId);
                weight += (p == null ? 0.5m : p.Weight) * item.Quantity;
            }
            return weight;
        }

        /// <summary>按数据库当前商品与数量重算购物车单价（阶梯价）与小计，并剔除已下架/无库存商品</summary>
        private List<CartItem> RefreshCartPricing(List<CartItem> cart)
        {
            List<CartItem> valid = new List<CartItem>();
            foreach (CartItem item in cart)
            {
                Product product = _productBll.GetById(item.ProductId);
                if (product == null || !product.IsActive || product.Stock <= 0) continue;
                int qty = item.Quantity;
                int moq = product.Moq > 0 ? product.Moq : 1;
                if (qty < moq) qty = moq;
                if (qty > product.Stock) qty = product.Stock;
                item.ProductName = product.Name;
                item.Quantity = qty;
                item.UnitPrice = product.GetTierPrice(qty);
                valid.Add(item);
            }
            return valid;
        }

        private void PopulateCheckoutExtras(List<CartItem> cart, string shippingCode)
        {
            decimal subtotal = TotalOf(cart);
            ViewData["ShippingMethods"] = _contentBll.GetShippingMethods();
            ShippingMethod selected = _contentBll.GetShippingMethod(shippingCode);
            if (selected == null)
            {
                foreach (ShippingMethod m in _contentBll.GetShippingMethods())
                {
                    selected = m;
                    break;
                }
            }
            ViewData["SelectedShipping"] = selected;
            ViewData["ShippingFee"] = selected == null ? 0 : selected.CalculateFee(subtotal, CartWeight(cart));

            string couponCode = Session[CouponSessionKey] as string;
            Coupon coupon = null;
            if (!string.IsNullOrEmpty(couponCode))
            {
                try
                {
                    coupon = _couponBll.Validate(couponCode, subtotal);
                }
                catch
                {
                    Session[CouponSessionKey] = null;
                }
            }
            ViewData["Coupon"] = coupon;
            decimal couponDiscount = coupon == null ? 0 : coupon.CalculateDiscount(subtotal);
            MemberLevel level;
            decimal memberDiscount = GetMemberDiscount(subtotal, out level);
            ViewData["MemberLevel"] = level;
            ViewData["MemberDiscount"] = memberDiscount;
            ViewData["DiscountAmount"] = couponDiscount;
            ViewData["SubtotalAmount"] = subtotal;
            decimal totalDiscount = couponDiscount + memberDiscount;
            if (totalDiscount > subtotal) totalDiscount = subtotal;
            ViewData["GrandTotal"] = decimal.Round(subtotal - totalDiscount
                + (selected == null ? 0 : selected.CalculateFee(subtotal, CartWeight(cart))), 2);
        }

        public ActionResult Checkout()
        {
            List<CartItem> cart = CurrentCart;
            if (cart.Count == 0) return RedirectToAction("Index", "Cart");

            CheckoutViewModel model = new CheckoutViewModel();
            model.CartItems = cart;
            model.TotalAmount = TotalOf(cart);
            Customer customer = CurrentCustomer;
            if (customer != null)
            {
                model.CustomerName = customer.Name;
                model.Email = customer.Email;
                model.Phone = customer.Phone;
                model.Country = customer.Country;
                List<CustomerAddress> savedAddresses = _memberBll.GetAddresses(customer.Id);
                ViewData["Addresses"] = savedAddresses;
                foreach (CustomerAddress a in savedAddresses)
                {
                    if (a.IsDefault)
                    {
                        model.CustomerName = a.ReceiverName;
                        model.Phone = a.Phone;
                        model.Country = a.Country;
                        model.Address = a.Address;
                        break;
                    }
                }
            }
            ViewData["Referrer"] = CurrentReferrer;
            PopulateCheckoutExtras(cart, Request["shippingMethod"]);
            SetSeo("Checkout", "Secure checkout with PayPal or Western Union payment.", "checkout,paypal,western union", "/Order/Checkout");
            SetBreadcrumb("Home", "Cart", "Checkout");
            return View(model);
        }

        [HttpPost]
        public ActionResult Checkout(CheckoutViewModel model)
        {
            List<CartItem> cart = RefreshCartPricing(CurrentCart);
            Session[CartSessionKey] = cart;
            if (cart.Count == 0) return RedirectToAction("Index", "Cart");

            if (!ModelState.IsValid)
            {
                model.CartItems = cart;
                model.TotalAmount = TotalOf(cart);
                ViewData["Referrer"] = CurrentReferrer;
                PopulateCheckoutExtras(cart, Request["shippingMethod"]);
                return View(model);
            }

            try
            {
                decimal subtotal = TotalOf(cart);
                ShippingMethod shipping = _contentBll.GetShippingMethod(Request["shippingMethod"]);
                if (shipping == null)
                {
                    foreach (ShippingMethod m in _contentBll.GetShippingMethods()) { shipping = m; break; }
                }
                decimal shippingFee = shipping == null ? 0 : shipping.CalculateFee(subtotal, CartWeight(cart));
                Coupon coupon = null;
                string couponCode = Session[CouponSessionKey] as string;
                if (!string.IsNullOrEmpty(couponCode))
                {
                    try { coupon = _couponBll.Validate(couponCode, subtotal); }
                    catch { coupon = null; }
                }
                decimal discount = coupon == null ? 0 : coupon.CalculateDiscount(subtotal);
                MemberLevel memberLevel;
                discount += GetMemberDiscount(subtotal, out memberLevel);
                if (discount > subtotal) discount = subtotal;

                Order order = new Order();
                order.CustomerName = model.CustomerName;
                order.Email = model.Email;
                order.Phone = model.Phone;
                order.Country = model.Country;
                order.Address = model.Address;
                order.Notes = model.Notes;
                order.PaymentMethod = PayPalHelper.NormalizeMethod(Request["paymentMethod"]);
                order.SubtotalAmount = subtotal;
                order.DiscountAmount = discount;
                order.ShippingFee = shippingFee;
                order.ShippingMethod = shipping == null ? null : shipping.Name;
                order.CouponCode = coupon == null ? null : coupon.Code;
                if (CurrentCustomer != null) order.CustomerId = CurrentCustomer.Id;
                if (CurrentReferrer != null) order.ReferrerDistributorId = CurrentReferrer.Id;

                foreach (CartItem item in cart)
                {
                    order.Items.Add(new OrderItem
                    {
                        ProductId = item.ProductId,
                        ProductName = item.ProductName,
                        UnitPrice = item.UnitPrice,
                        Quantity = item.Quantity
                    });
                }

                int orderId = _orderBll.PlaceOrder(order);
                Order created = _orderBll.GetById(orderId);
                if (coupon != null) _couponBll.Use(coupon.Id);

                Session[CartSessionKey] = new List<CartItem>();
                Session[CouponSessionKey] = null;
                ClearReferral();
                return RedirectToAction("Payment", new
                {
                    orderNo = created.OrderNo,
                    token = OrderAccessHelper.CreateToken(created.OrderNo, created.Email)
                });
            }
            catch (Exception ex)
            {
                // 业务校验异常（库存/上下架/起订量）可提示用户，其余隐藏内部细节
                string friendly = ex is InvalidOperationException || ex is ArgumentException
                    ? ex.Message
                    : "We could not place your order. Please review your cart and try again.";
                ModelState.AddModelError("", friendly);
                model.CartItems = cart;
                model.TotalAmount = TotalOf(cart);
                ViewData["Referrer"] = CurrentReferrer;
                PopulateCheckoutExtras(cart, Request["shippingMethod"]);
                return View(model);
            }
        }

        /// <summary>
        /// 商品详情页「立即购买」：以所选商品与数量重置购物车（同步阶梯价、校验 MOQ 与库存），
        /// 直接进入结算页填写收货信息并完成 PayPal / 西联下单，无需先加购。
        /// </summary>
        [HttpPost]
        public ActionResult BuyNow(int productId, int quantity)
        {
            Product product = _productBll.GetById(productId);
            if (product == null) return HttpNotFound();

            ActionResult backToDetail = RedirectToAction("Details", "Product", new { slug = product.Slug });
            if (!product.IsActive || product.Stock <= 0)
            {
                TempData["Error"] = "This product is currently unavailable or out of stock.";
                return backToDetail;
            }

            int moq = product.Moq > 0 ? product.Moq : 1;
            if (quantity < moq) quantity = moq;
            if (quantity > product.Stock) quantity = product.Stock;

            List<CartItem> single = new List<CartItem>();
            single.Add(new CartItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Slug = product.Slug,
                MainImage = product.MainImage,
                UnitPrice = product.GetTierPrice(quantity),
                Quantity = quantity
            });
            Session[CartSessionKey] = single;
            Session[CouponSessionKey] = null; // 立即购买为独立单，不沿用原购物车优惠码
            return RedirectToAction("Checkout");
        }

        /// <summary>订单归属校验：登录客户邮箱匹配，或持有服务端签发的订单访问令牌</summary>
        private bool CanAccessOrder(Order order, string token)
        {
            if (order == null) return false;
            Customer current = CurrentCustomer;
            if (current != null && string.Equals(current.Email, order.Email, StringComparison.OrdinalIgnoreCase))
                return true;
            return OrderAccessHelper.Validate(order.OrderNo, order.Email, token);
        }

        /// <summary>
        /// 订单不存在或访问凭据无效时的友好提示（保持 404 状态码，不暴露服务器路径）
        /// </summary>
        private ActionResult OrderNotFound()
        {
            Response.StatusCode = 404;
            Response.TrySkipIisCustomErrors = true;
            SetSeo("Order Not Found", "We could not find this order.", "order not found", "/Order/Track");
            SetBreadcrumb("Home", "Order Not Found");
            return View("OrderNotFound");
        }

        private void PopulatePaymentView(Order order, string token)
        {
            ViewData["Order"] = order;
            ViewData["Payments"] = _paymentBll.GetByOrderId(order.Id);
            ViewData["OrderToken"] = token;
            ViewData["PayPalFields"] = order.IsPayPal
                ? PayPalHelper.BuildCheckoutFields(order.OrderNo, order.TotalAmount, token, AppConfig.SiteUrl)
                : null;
            ViewData["PayPalUrl"] = AppConfig.PayPalCheckoutUrl;
            SetSeo("Payment - Order " + order.OrderNo, "Pay securely by PayPal or Western Union.",
                "paypal,western union,payment,MTCN", "/Order/Track");
            SetBreadcrumb("Home", "Checkout", "Payment");
        }

        /// <summary>
        /// 付款页：按订单支付方式分流至 PayPal 或西联汇款指引（需订单归属令牌或登录归属）
        /// </summary>
        public ActionResult Payment(string orderNo, string token)
        {
            Order order = _orderBll.GetByOrderNo(orderNo);
            if (!CanAccessOrder(order, token)) return OrderNotFound();

            PopulatePaymentView(order, token);
            if (order.IsPayPal)
            {
                return View("PayPal", new PayPalViewModel
                {
                    OrderNo = order.OrderNo,
                    Token = token,
                    Amount = order.TotalAmount
                });
            }
            MtcnViewModel model = new MtcnViewModel();
            model.OrderNo = order.OrderNo;
            model.Token = token;
            model.Amount = order.TotalAmount;
            return View(model);
        }

        /// <summary>
        /// PayPal IPN 异步通知：回传 PayPal 验签后入账并触发佣金/积分。
        /// 始终返回 200 空响应（PayPal 协议要求），避免重复重发；CSRF 过滤器已对该 Action 豁免。
        /// </summary>
        [HttpPost]
        public ActionResult PayPalIpn()
        {
            string rawBody;
            using (System.IO.StreamReader reader = new System.IO.StreamReader(Request.InputStream, System.Text.Encoding.UTF8))
            {
                rawBody = reader.ReadToEnd();
            }
            string message;
            bool accepted = _paymentBll.ProcessPayPalIpn(rawBody, out message);
            System.Diagnostics.Trace.TraceInformation("PayPal IPN [{0}]: {1}", accepted ? "OK" : "REJECT", message);
            return Content(string.Empty);
        }

        /// <summary>PayPal 支付成功返回页（最终到账以 IPN 为准）</summary>
        public ActionResult PayPalReturn(string orderNo, string ot)
        {
            Order order = _orderBll.GetByOrderNo(orderNo);
            if (!CanAccessOrder(order, ot)) return OrderNotFound();
            ViewData["Order"] = order;
            ViewData["Payments"] = _paymentBll.GetByOrderId(order.Id);
            ViewData["OrderToken"] = OrderAccessHelper.CreateToken(order.OrderNo, order.Email);
            SetSeo("Payment Confirmation - Order " + order.OrderNo, "PayPal payment confirmation", "paypal,order confirmation", "/Order/Track");
            SetBreadcrumb("Home", "Checkout", "Payment Confirmation");
            return View();
        }

        /// <summary>PayPal 支付取消页：允许返回付款页重新选择支付方式</summary>
        public ActionResult PayPalCancel(string orderNo, string ot)
        {
            Order order = _orderBll.GetByOrderNo(orderNo);
            if (!CanAccessOrder(order, ot)) return OrderNotFound();
            ViewData["Order"] = order;
            ViewData["OrderToken"] = OrderAccessHelper.CreateToken(order.OrderNo, order.Email);
            SetSeo("Payment Cancelled - Order " + order.OrderNo, "PayPal payment was cancelled", "paypal,cancelled", "/Order/Track");
            SetBreadcrumb("Home", "Checkout", "Payment Cancelled");
            return View();
        }

        [HttpPost]
        public ActionResult SubmitMtcn(MtcnViewModel model)
        {
            Order order = _orderBll.GetByOrderNo(model.OrderNo);
            if (!CanAccessOrder(order, model.Token)) return OrderNotFound();

            if (!ModelState.IsValid)
            {
                PopulatePaymentView(order, model.Token);
                return View("Payment", model);
            }

            try
            {
                DateTime? sentDate = null;
                if (!string.IsNullOrEmpty(model.SentDate))
                {
                    DateTime parsedDate;
                    if (DateTime.TryParse(model.SentDate, out parsedDate)) sentDate = parsedDate;
                }

                _orderBll.SubmitMtcn(order.Id, model.Mtcn, model.SenderName, model.Amount, sentDate);
                return RedirectToAction("Success", new
                {
                    orderNo = order.OrderNo,
                    token = OrderAccessHelper.CreateToken(order.OrderNo, order.Email)
                });
            }
            catch (Exception ex)
            {
                string friendly = ex is InvalidOperationException || ex is ArgumentException
                    ? ex.Message
                    : "We could not submit your transfer information. Please try again.";
                ModelState.AddModelError("", friendly);
                PopulatePaymentView(order, model.Token);
                return View("Payment", model);
            }
        }

        public ActionResult Success(string orderNo, string token)
        {
            Order order = _orderBll.GetByOrderNo(orderNo);
            if (!CanAccessOrder(order, token)) return OrderNotFound();

            ViewData["Order"] = order;
            ViewData["Payments"] = _paymentBll.GetByOrderId(order.Id);
            ViewData["OrderToken"] = OrderAccessHelper.CreateToken(order.OrderNo, order.Email);
            SetSeo("Order " + order.OrderNo, "Order confirmation", "order confirmation", "/Order/Track");
            SetBreadcrumb("Home", "Order Confirmation");
            return View();
        }

        /// <summary>
        /// 客户订单查询（订单号 + 邮箱）
        /// </summary>
        public ActionResult Track()
        {
            SetSeo("Track Order", "Track your order status", "track order", "/Order/Track");
            SetBreadcrumb("Home", "Track Order");
            return View();
        }

        [HttpPost]
        public ActionResult Track(string orderNo, string email)
        {
            Order order = _orderBll.GetByOrderNo(orderNo);
            if (order == null || !string.Equals(order.Email, email, StringComparison.OrdinalIgnoreCase))
            {
                ViewData["Error"] = "Order number and email do not match. Please check and try again.";
            }
            else
            {
                ViewData["Order"] = order;
                ViewData["Payments"] = _paymentBll.GetByOrderId(order.Id);
                ViewData["OrderToken"] = OrderAccessHelper.CreateToken(order.OrderNo, order.Email);
            }
            SetBreadcrumb("Home", "Track Order");
            return View();
        }
    }
}
