using System;
using System.Collections.Generic;

namespace TradeMall.Model
{
    /// <summary>
    /// 订单状态
    /// </summary>
    public enum OrderStatus
    {
        PendingPayment = 0,
        MtcnSubmitted = 1,
        PaymentVerified = 2,
        Shipped = 3,
        Completed = 4,
        Cancelled = 5
    }

    /// <summary>
    /// 订单主表实体
    /// </summary>
    [Serializable]
    public class Order
    {
        public int Id { get; set; }
        public string OrderNo { get; set; }
        public string CustomerName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Country { get; set; }
        public string Address { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal SubtotalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal ShippingFee { get; set; }
        public string ShippingMethod { get; set; }
        public string CouponCode { get; set; }

        /// <summary>注册客户Id（游客下单为 null）</summary>
        public int? CustomerId { get; set; }

        /// <summary>推荐该客户的分销商Id</summary>
        public int? ReferrerDistributorId { get; set; }

        /// <summary>下单时锁定的佣金比例</summary>
        public decimal? CommissionRate { get; set; }

        /// <summary>是否已为此订单生成佣金</summary>
        public bool CommissionGenerated { get; set; }

        public int Status { get; set; }
        public string PaymentMethod { get; set; }
        public bool IsPayPal
        {
            get { return string.Equals(PaymentMethod, "PayPal", StringComparison.OrdinalIgnoreCase); }
        }
        public string PaymentMethodLabel
        {
            get { return IsPayPal ? "PayPal" : "Western Union"; }
        }
        public string Mtcn { get; set; }
        public string SenderName { get; set; }
        public string Notes { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime? UpdatedOn { get; set; }
        /// <summary>订单进入"已完成"状态的时间，用于计算佣金到账等待期</summary>
        public DateTime? CompletedOn { get; set; }

        public List<OrderItem> Items { get; set; }

        public Order()
        {
            Items = new List<OrderItem>();
            PaymentMethod = "WesternUnion";
        }

        /// <summary>
        /// 获取订单状态的中文描述
        /// </summary>
        public string StatusText
        {
            get
            {
                switch (Status)
                {
                    case (int)OrderStatus.PendingPayment: return "待付款";
                    case (int)OrderStatus.MtcnSubmitted: return "已提交汇款信息，待核验";
                    case (int)OrderStatus.PaymentVerified: return "已确认收款";
                    case (int)OrderStatus.Shipped: return "已发货";
                    case (int)OrderStatus.Completed: return "已完成";
                    case (int)OrderStatus.Cancelled: return "已取消";
                    default: return "未知状态";
                }
            }
        }
    }
}
