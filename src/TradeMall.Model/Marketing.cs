using System;

namespace TradeMall.Model
{
    public enum CouponDiscountType
    {
        Percentage = 0,
        FixedAmount = 1
    }

    /// <summary>优惠券</summary>
    [Serializable]
    public class Coupon
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }
        public int DiscountType { get; set; }
        public decimal Value { get; set; }
        public decimal MinOrderAmount { get; set; }
        public int MaxUses { get; set; }
        public int UsedCount { get; set; }
        public DateTime? ValidFrom { get; set; }
        public DateTime? ValidTo { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedOn { get; set; }

        public string DisplayValue
        {
            get
            {
                return DiscountType == (int)CouponDiscountType.Percentage
                    ? (Value * 100).ToString("0.#") + "% OFF"
                    : "$" + Value.ToString("0.00") + " OFF";
            }
        }

        public decimal CalculateDiscount(decimal amount)
        {
            if (amount < MinOrderAmount) return 0;
            decimal d = DiscountType == (int)CouponDiscountType.Percentage
                ? decimal.Round(amount * Value, 2)
                : Value;
            return d > amount ? amount : d;
        }
    }

    /// <summary>首页轮播 Banner</summary>
    [Serializable]
    public class Banner
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string ButtonText { get; set; }
        public string ButtonUrl { get; set; }
        public string ImageUrl { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>配送方式</summary>
    [Serializable]
    public class ShippingMethod
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public decimal BaseFee { get; set; }
        public decimal PerKgFee { get; set; }
        public decimal? FreeThreshold { get; set; }
        public string EstimatedDays { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }

        public decimal CalculateFee(decimal orderAmount, decimal totalWeight)
        {
            if (FreeThreshold.HasValue && orderAmount >= FreeThreshold.Value) return 0;
            return decimal.Round(BaseFee + PerKgFee * totalWeight, 2);
        }
    }

    /// <summary>询价 / 联系留言</summary>
    [Serializable]
    public class Inquiry
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string Country { get; set; }
        public string Subject { get; set; }
        public string Message { get; set; }
        public int Status { get; set; }
        public DateTime CreatedOn { get; set; }
    }

    /// <summary>邮件订阅</summary>
    [Serializable]
    public class NewsletterSubscriber
    {
        public int Id { get; set; }
        public string Email { get; set; }
        public DateTime CreatedOn { get; set; }
    }
}
