using System;

namespace TradeMall.Model
{
    /// <summary>
    /// 西联汇款记录实体
    /// </summary>
    public class PaymentRecord
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public string Mtcn { get; set; }
        public string SenderName { get; set; }
        public decimal? Amount { get; set; }
        public DateTime? SentDate { get; set; }
        public bool IsVerified { get; set; }
        public DateTime? VerifiedOn { get; set; }
        public string VerifiedBy { get; set; }
        public string Notes { get; set; }
        public DateTime CreatedOn { get; set; }
    }
}
