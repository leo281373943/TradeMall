using System;
using System.Collections.Generic;

namespace TradeMall.Model
{
    /// <summary>会员等级</summary>
    public class MemberLevel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal MinSpent { get; set; }
        public decimal DiscountRate { get; set; }
        public decimal PointsRate { get; set; }
        public int SortOrder { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedOn { get; set; }
    }

    /// <summary>会员收货地址</summary>
    public class CustomerAddress
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public string ReceiverName { get; set; }
        public string Phone { get; set; }
        public string Country { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string ZipCode { get; set; }
        public bool IsDefault { get; set; }
        public DateTime CreatedOn { get; set; }
    }

    /// <summary>积分流水类型</summary>
    public enum MemberPointType
    {
        OrderEarn = 1,
        Redeem = 2,
        AdminAdjust = 3,
        OrderCancel = 4
    }

    /// <summary>会员积分流水</summary>
    public class MemberPoint
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public int ChangeAmount { get; set; }
        public int BalanceAfter { get; set; }
        public int Type { get; set; }
        public string RelatedOrderNo { get; set; }
        public string Remark { get; set; }
        public DateTime CreatedOn { get; set; }

        public string TypeText
        {
            get
            {
                switch (Type)
                {
                    case (int)MemberPointType.OrderEarn: return "购物获得";
                    case (int)MemberPointType.Redeem: return "兑换优惠券";
                    case (int)MemberPointType.AdminAdjust: return "后台调整";
                    case (int)MemberPointType.OrderCancel: return "订单取消扣回";
                    default: return "其他";
                }
            }
        }
    }

    /// <summary>后台会员列表行（含等级名称与订单数）</summary>
    public class MemberListItem
    {
        public int Id { get; set; }
        public string Email { get; set; }
        public string Name { get; set; }
        public string Country { get; set; }
        public int LevelId { get; set; }
        public string LevelName { get; set; }
        public int PointsBalance { get; set; }
        public decimal TotalSpent { get; set; }
        public int OrderCount { get; set; }
        public bool IsActive { get; set; }
        public bool IsVirtual { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime? LastOrderOn { get; set; }
    }
}
