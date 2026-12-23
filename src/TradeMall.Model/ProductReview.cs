using System;
using System.Collections.Generic;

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
        /// <summary>评价图片 URL（逗号分隔，站内 /Content/uploads/reviews/ 相对路径）</summary>
        public string Images { get; set; }
        public bool IsVerifiedPurchase { get; set; }
        public int Status { get; set; }
        public DateTime CreatedOn { get; set; }
        public string ProductName { get; set; }

        /// <summary>评价图片 URL 列表（只返回站内上传目录内的安全路径，最多 5 张）</summary>
        public List<string> ImageUrls
        {
            get
            {
                List<string> urls = new List<string>();
                if (string.IsNullOrEmpty(Images)) return urls;
                string[] parts = Images.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < parts.Length && urls.Count < 5; i++)
                {
                    string url = parts[i].Trim();
                    if (url.StartsWith("/Content/uploads/reviews/", StringComparison.OrdinalIgnoreCase) &&
                        url.IndexOf("..", StringComparison.Ordinal) < 0 &&
                        url.IndexOf('\\') < 0 && url.IndexOf(':') < 0)
                    {
                        urls.Add(url);
                    }
                }
                return urls;
            }
        }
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
