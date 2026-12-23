using System;

namespace TradeMall.Model
{
    public enum QuestionStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2
    }

    /// <summary>产品问答：买家下单前咨询重量、尺寸、发货周期等，含商家回答</summary>
    [Serializable]
    public class ProductQuestion
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int? CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }
        public string Country { get; set; }
        public string Question { get; set; }
        public string Answer { get; set; }
        public int Status { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime? AnsweredOn { get; set; }
        public string ProductName { get; set; }
        public string ProductSlug { get; set; }
        public bool IsVirtual { get; set; }
    }
}
