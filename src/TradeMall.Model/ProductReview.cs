using System;

namespace TradeMall.Model
{
    public enum ReviewStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2
    }

    /// <summary>商品评价</summary>
    [Serializable]
    public class ProductReview
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int? CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }
        public int Rating { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public bool IsVerifiedPurchase { get; set; }
        public int Status { get; set; }
        public DateTime CreatedOn { get; set; }
        public string ProductName { get; set; }
    }

    /// <summary>评价统计汇总</summary>
    [Serializable]
    public class ReviewSummary
    {
        public int Count { get; set; }
        public double AverageRating { get; set; }
        public int[] StarCounts { get; set; }

        public ReviewSummary()
        {
            StarCounts = new int[5];
        }
    }
}
