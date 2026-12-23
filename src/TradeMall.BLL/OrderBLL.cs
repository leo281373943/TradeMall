using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TradeMall.Common;
using TradeMall.DAL;
using TradeMall.Model;

namespace TradeMall.BLL
{
    /// <summary>
    /// 订单业务逻辑层
    /// </summary>
    public class OrderBLL
    {
        private readonly OrderDAL _dal = new OrderDAL();
        private readonly ProductDAL _productDal = new ProductDAL();
        private readonly CustomerBLL _customerBll = new CustomerBLL();
        private readonly ReferralDAL _referralDal = new ReferralDAL();
        private readonly DistributorDAL _distributorDal = new DistributorDAL();
        private readonly CommissionBLL _commissionBll = new CommissionBLL();
        private readonly MemberBLL _memberBll = new MemberBLL();

        /// <summary>
        /// 创建订单：把购物车条目转成订单明细，状态为“待付款”，支付方式为 PayPal 或西联汇款
        /// </summary>
        public int PlaceOrder(Order order)
        {
            if (order == null) throw new ArgumentNullException("order");
            if (string.IsNullOrEmpty(order.CustomerName)) throw new ArgumentException("请填写客户姓名");
            if (!StringHelper.IsValidEmail(order.Email)) throw new ArgumentException("请填写有效的邮箱地址");
            if (string.IsNullOrEmpty(order.Country)) throw new ArgumentException("请填写国家");
            if (string.IsNullOrEmpty(order.Address)) throw new ArgumentException("请填写收货地址");
            if (order.Items == null || order.Items.Count == 0) throw new ArgumentException("购物车为空，无法下单");

            // 服务端复核：以数据库当前商品为准校验上下架、起订量、库存，并按数量重算阶梯价，防止超卖与错价成交
            decimal total = 0;
            foreach (OrderItem item in order.Items)
            {
                if (item.Quantity <= 0) throw new ArgumentException("产品数量必须大于 0");
                Product product = _productDal.GetById(item.ProductId);
                if (product == null || !product.IsActive)
                    throw new InvalidOperationException("商品已下架，请返回购物车调整后再下单");
                int moq = product.Moq > 0 ? product.Moq : 1;
                if (item.Quantity < moq)
                    throw new InvalidOperationException(product.Name + " 起订量为 " + moq + " 件");
                if (item.Quantity > product.Stock)
                    throw new InvalidOperationException(product.Name + " 库存不足，当前仅剩 " + product.Stock + " 件");
                item.ProductName = product.Name;
                item.UnitPrice = product.GetTierPrice(item.Quantity);
                item.Subtotal = decimal.Round(item.UnitPrice * item.Quantity, 2);
                total += item.Subtotal;
            }

            order.SubtotalAmount = decimal.Round(total, 2);
            if (order.DiscountAmount < 0) order.DiscountAmount = 0;
            if (order.DiscountAmount > order.SubtotalAmount) order.DiscountAmount = order.SubtotalAmount;
            if (order.ShippingFee < 0) order.ShippingFee = 0;
            order.TotalAmount = decimal.Round(order.SubtotalAmount - order.DiscountAmount + order.ShippingFee, 2);
            order.OrderNo = StringHelper.GenerateOrderNo();
            order.Status = (int)OrderStatus.PendingPayment;
            order.PaymentMethod = PayPalHelper.IsValidMethod(order.PaymentMethod)
                ? PayPalHelper.NormalizeMethod(order.PaymentMethod)
                : PayPalHelper.MethodWesternUnion;

            // 识别客户：注册客户直接复用，游客订单按邮箱自动建档，保证推荐关系与佣金可归属
            Customer customer = _customerBll.EnsureForOrder(order.Email, order.CustomerName, order.Phone, order.Country);
            if (customer != null) order.CustomerId = customer.Id;

            // 推荐人校验：只有审核通过的分销商才计入佣金
            if (order.ReferrerDistributorId.HasValue)
            {
                Distributor distributor = _distributorDal.GetById(order.ReferrerDistributorId.Value);
                if (distributor == null || distributor.Status != (int)DistributorStatus.Approved)
                    order.ReferrerDistributorId = null;
            }

            int orderId = _dal.Insert(order);

            if (order.CustomerId.HasValue && order.ReferrerDistributorId.HasValue)
            {
                _referralDal.Bind(order.ReferrerDistributorId.Value, order.CustomerId.Value, orderId);
            }
            if (order.CustomerId.HasValue) _customerBll.UpdateLastOrder(order.CustomerId.Value);
            return orderId;
        }

        public Order GetById(int id)
        {
            return id > 0 ? _dal.GetById(id) : null;
        }

        public Order GetByOrderNo(string orderNo)
        {
            return string.IsNullOrEmpty(orderNo) ? null : _dal.GetByOrderNo(orderNo);
        }

        public List<Order> GetPaged(int pageIndex, int pageSize, out int totalCount)
        {
            return GetPaged(pageIndex, pageSize, out totalCount, -1, "");
        }

        public List<Order> GetPaged(int pageIndex, int pageSize, out int totalCount, int status, string keyword)
        {
            if (pageIndex < 1) pageIndex = 1;
            if (pageSize < 1) pageSize = 20;
            if (status < -1 || status > 5) status = -1;
            return _dal.GetPaged(pageIndex, pageSize, out totalCount, status, keyword);
        }

        public List<Order> GetForExport(int status, string keyword)
        {
            if (status < -1 || status > 5) status = -1;
            return _dal.GetForExport(status, keyword);
        }

        /// <summary>客户中心：按客户 Id 与邮箱合并查询订单（兼容游客订单）</summary>
        public List<Order> GetByCustomer(int customerId, string email)
        {
            List<Order> result = new List<Order>();
            if (customerId > 0) result.AddRange(_dal.GetByCustomer(customerId));
            if (!string.IsNullOrEmpty(email))
            {
                foreach (Order order in _dal.GetByEmail(email))
                {
                    bool exists = false;
                    foreach (Order existing in result)
                    {
                        if (existing.Id == order.Id) { exists = true; break; }
                    }
                    if (!exists) result.Add(order);
                }
            }
            result.Sort(delegate(Order a, Order b) { return b.CreatedOn.CompareTo(a.CreatedOn); });
            return result;
        }

        public void GetOrderStats(out int totalOrders, out decimal totalSales, out int pendingOrders)
        {
            _dal.GetOrderStats(out totalOrders, out totalSales, out pendingOrders);
        }

        /// <summary>客户是否真实购买过指定商品（用于评价“已验证购买”标识）</summary>
        public bool HasPurchasedProduct(int customerId, string email, int productId)
        {
            return productId > 0 && _dal.HasPurchasedProduct(customerId, email ?? string.Empty, productId);
        }

        /// <summary>
        /// 订单状态流转（带状态机校验）：
        /// 待付款/已提交MTCN → 已确认收款（仅汇款核验）；已确认收款 → 已发货 → 已完成；未发货订单可取消。
        /// 条件更新保证不会越级、跳过支付核验计佣或重复触发副作用。
        /// </summary>
        public void UpdateStatus(int orderId, int status)
        {
            Order order = _dal.GetById(orderId);
            if (order == null) throw new InvalidOperationException("订单不存在");
            int current = order.Status;
            bool valid = false;

            if (status == (int)OrderStatus.Shipped)
                valid = current == (int)OrderStatus.PaymentVerified;
            else if (status == (int)OrderStatus.Completed)
                valid = current == (int)OrderStatus.Shipped;
            else if (status == (int)OrderStatus.Cancelled)
                valid = current == (int)OrderStatus.PendingPayment ||
                        current == (int)OrderStatus.MtcnSubmitted ||
                        current == (int)OrderStatus.PaymentVerified;
            else
                valid = false;

            if (!valid)
                throw new InvalidOperationException("当前订单状态不允许执行该操作，请刷新后重试");

            if (!_dal.UpdateStatusIfCurrent(orderId, current, status))
                throw new InvalidOperationException("订单状态已变更，请刷新后重试");

            if (status == (int)OrderStatus.Cancelled)
            {
                // 订单最终未达已完成状态：作废佣金（已到账的扣回）、扣回积分
                _commissionBll.VoidForOrder(orderId, "订单未达完成状态，佣金作废");
                _memberBll.VoidPointsForOrder(orderId);
            }
            else
            {
                int onStatus = new SettingDAL().GetInt("CommissionOnStatus", (int)OrderStatus.PaymentVerified);
                if (status >= onStatus)
                {
                    // 付款确认后生成「未生效」佣金，计入分销业绩；订单完成后满等待期才到账
                    _commissionBll.GenerateForOrder(orderId);
                    _memberBll.EarnPointsForOrder(orderId);
                }
                if (status == (int)OrderStatus.Completed)
                {
                    // 记录完成时间并写入预计到账时间（完成 + CommissionHoldDays 天）
                    _commissionBll.MarkOrderCompleted(orderId);
                }
            }
        }

        /// <summary>
        /// 提交西联汇款信息：MTCN 为 10 位数字
        /// </summary>
        public void SubmitMtcn(int orderId, string mtcn, string senderName, decimal? amount, DateTime? sentDate)
        {
            if (orderId <= 0) throw new ArgumentException("订单无效");
            if (string.IsNullOrEmpty(mtcn) || !Regex.IsMatch(mtcn.Trim(), @"^\d{10}$"))
                throw new ArgumentException("MTCN 汇款监控号必须为 10 位数字");
            if (string.IsNullOrEmpty(senderName)) throw new ArgumentException("请填写汇款人姓名");

            Order order = _dal.GetById(orderId);
            if (order == null) throw new ArgumentException("订单不存在");
            if (order.Status != (int)OrderStatus.PendingPayment && order.Status != (int)OrderStatus.MtcnSubmitted)
                throw new InvalidOperationException("当前订单状态不允许提交汇款信息");

            _dal.SubmitMtcn(orderId, mtcn.Trim(), senderName.Trim(), amount, sentDate);
        }
    }
}
