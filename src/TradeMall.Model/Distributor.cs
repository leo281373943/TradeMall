using System;

namespace TradeMall.Model
{
    /// <summary>
    /// 分销商状态
    /// </summary>
    public enum DistributorStatus
    {
        Applied = 0,
        Approved = 1,
        Frozen = 2,
        Rejected = 3
    }

    /// <summary>
    /// 分销商实体
    /// </summary>
    [Serializable]
    public class Distributor
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public string Code { get; set; }
        public int LevelId { get; set; }
        public int Status { get; set; }
        public decimal TotalSales { get; set; }
        public int TotalOrders { get; set; }
        public decimal TotalCommission { get; set; }
        public decimal WithdrawnCommission { get; set; }
        /// <summary>分销商设置的收款 PayPal 账号</summary>
        public string PayPalAccount { get; set; }
        public DateTime AppliedOn { get; set; }
        public DateTime? ApprovedOn { get; set; }
        public string ApprovedBy { get; set; }
        public string Note { get; set; }

        /// <summary>关联的客户信息</summary>
        public Customer Customer { get; set; }

        /// <summary>关联等级名称</summary>
        public string LevelName { get; set; }

        /// <summary>在途提现占用（待审核 + 审核通过待打款）</summary>
        public decimal LockedWithdrawal { get; set; }

        /// <summary>未可用佣金 = 未生效佣金合计（订单完成未满等待期 / 付款确认后未完成）</summary>
        public decimal UnavailableCommission { get; set; }

        /// <summary>可提现佣金 = 已到账佣金 - 已打款 - 在途占用（不小于 0）</summary>
        public decimal WithdrawableCommission
        {
            get
            {
                decimal value = TotalCommission - WithdrawnCommission - LockedWithdrawal;
                return value > 0 ? value : 0;
            }
        }

        /// <summary>可用佣金 = 累计佣金 - 已提现（兼容旧视图）</summary>
        public decimal AvailableCommission
        {
            get { return TotalCommission - WithdrawnCommission; }
        }

        public string StatusText
        {
            get
            {
                switch (Status)
                {
                    case (int)DistributorStatus.Applied: return "申请中";
                    case (int)DistributorStatus.Approved: return "正常";
                    case (int)DistributorStatus.Frozen: return "已冻结";
                    case (int)DistributorStatus.Rejected: return "已拒绝";
                    default: return "未知";
                }
            }
        }
    }
}
