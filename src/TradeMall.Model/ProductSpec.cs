using System;

namespace TradeMall.Model
{
    /// <summary>产品规格参数</summary>
    [Serializable]
    public class ProductSpec
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string SpecName { get; set; }
        public string SpecValue { get; set; }
        public int SortOrder { get; set; }
    }

    /// <summary>收藏夹条目</summary>
    [Serializable]
    public class WishlistItem
    {
        public int Id { get; set; }
        public int? CustomerId { get; set; }
        public string SessionId { get; set; }
        public int ProductId { get; set; }
        public DateTime CreatedOn { get; set; }
        public string ProductName { get; set; }
        public string Slug { get; set; }
        public string MainImage { get; set; }
        public decimal Price { get; set; }
        public decimal? SalePrice { get; set; }
        public int Stock { get; set; }
    }
}
