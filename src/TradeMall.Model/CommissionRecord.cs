using System;

namespace TradeMall.Model
{
    /// <summary>佣金记录状态</summary>
    public enum CommissionStatus
    {
        Inactive = 0,
        Available = 1,
        Void = 2,
        Settled = 3
    }

    /// <summary>
    /// 佣金记录：每个订单最多一条，靠 OrderId 唯一约束保证幂等
    /// </summary>
    [Serializable]
    public class CommissionRecord
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int DistributorId { get; set; }
        public int? CustomerId { get; set; }
        public decimal OrderAmount { get; set; }
        public int? RuleId { get; set; }
        public int CommissionType { get; set; }
        public decimal? CommissionRate { get; set; }
        public decimal CommissionAmount { get; set; }
        public int Status { get; set; }
        public string Remark { get; set; }
        public DateTime GeneratedOn { get; set; }
        public DateTime? ConfirmedOn { get; set; }
        public DateTime? SettledOn { get; set; }
        /// <summary>预计到账时间 = 订单完成时间 + 佣金到账等待天数；满期且订单仍为已完成时激活为可提现</summary>
        public DateTime? AvailableOn { get; set; }

        public string OrderNo { get; set; }
        public string DistributorCode { get; set; }
        public string CustomerName { get; set; }

        public string StatusText
        {
            get
            {
                switch (Status)
                {
                    case (int)CommissionStatus.Inactive: return "未生效";
                    case (int)CommissionStatus.Available: return "待提现";
                    case (int)CommissionStatus.Void: return "已作废";
                    case (int)CommissionStatus.Settled: return "已结算";
                    default: return "未知";
                }
            }
        }
    }
}
