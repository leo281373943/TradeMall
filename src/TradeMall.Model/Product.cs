using System;
using System.Collections.Generic;

namespace TradeMall.Model
{
    /// <summary>
    /// 产品实体
    /// </summary>
    [Serializable]
    public class Product
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public string Name { get; set; }
        public string Slug { get; set; }
        public string ModelNumber { get; set; }
        public string ShortDescription { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public decimal? SalePrice { get; set; }
        public int Stock { get; set; }
        public int Moq { get; set; }
        public int SoldCount { get; set; }
        public int ViewCount { get; set; }
        public string Tags { get; set; }
        public decimal Weight { get; set; }
        public string MainImage { get; set; }

        /// <summary>展示视频地址（YouTube embed / Vimeo / 直链）</summary>
        public string VideoUrl { get; set; }

        /// <summary>视频来源：youtube / vimeo / html5</summary>
        public string VideoProvider { get; set; }

        public bool IsFeatured { get; set; }
        public bool IsActive { get; set; }
        public string MetaTitle { get; set; }
        public string MetaDescription { get; set; }
        public string MetaKeywords { get; set; }
        public DateTime CreatedOn { get; set; }

        /// <summary>产品相册（多图）</summary>
        public List<ProductImage> Images { get; set; }

        /// <summary>规格参数表</summary>
        public List<ProductSpec> Specs { get; set; }

        /// <summary>当前有效售价（促销价优先）</summary>
        public decimal EffectivePrice
        {
            get { return SalePrice.HasValue && SalePrice.Value > 0 ? SalePrice.Value : Price; }
        }

        /// <summary>
        /// 按订购数量计算阶梯单价（与详情页/购物车/下单结算共用同一规则）：
        /// MOQ×5 ~ MOQ×19 享 95 折，MOQ×20 及以上享 9 折，其余按有效售价。
        /// </summary>
        public decimal GetTierPrice(int quantity)
        {
            int moq = Moq > 0 ? Moq : 1;
            decimal basePrice = EffectivePrice;
            if (quantity >= moq * 20) return decimal.Round(basePrice * 0.90m, 2);
            if (quantity >= moq * 5) return decimal.Round(basePrice * 0.95m, 2);
            return basePrice;
        }

        /// <summary>折扣百分比（如 17 表示 17% OFF）</summary>
        public int DiscountPercent
        {
            get
            {
                if (!SalePrice.HasValue || SalePrice.Value <= 0 || Price <= 0) return 0;
                return (int)decimal.Round((1 - SalePrice.Value / Price) * 100, 0);
            }
        }

        public Product()
        {
            Images = new List<ProductImage>();
            Specs = new List<ProductSpec>();
            Moq = 1;
            Weight = 0.5m;
        }
    }
}
