using System;

namespace TradeMall.Model
{
    /// <summary>
    /// 支付方式：WesternUnion / PayPal
    /// </summary>
    public enum PaymentMethodType
    {
        WesternUnion = 0,
        PayPal = 1
    }

    /// <summary>
    /// 支付记录实体（兼容西联汇款与 PayPal 标准支付）
    /// </summary>
    public class PaymentRecord
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public string PaymentMethod { get; set; }
        public string Mtcn { get; set; }
        public string SenderName { get; set; }
        public decimal? Amount { get; set; }
        public DateTime? SentDate { get; set; }
        public string TransactionId { get; set; }
        public string PayerEmail { get; set; }
        public string PaymentStatus { get; set; }
        public string CurrencyCode { get; set; }
        public bool IsVerified { get; set; }
        public DateTime? VerifiedOn { get; set; }
        public string VerifiedBy { get; set; }
        public string Notes { get; set; }
        public DateTime CreatedOn { get; set; }

        public bool IsPayPal
        {
            get { return string.Equals(PaymentMethod, "PayPal", StringComparison.OrdinalIgnoreCase); }
        }

        public string MethodLabel
        {
            get { return IsPayPal ? "PayPal" : "Western Union"; }
        }
    }
}
