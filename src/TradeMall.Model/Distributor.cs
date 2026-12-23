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
        public DateTime AppliedOn { get; set; }
        public DateTime? ApprovedOn { get; set; }
        public string ApprovedBy { get; set; }
        public string Note { get; set; }

        /// <summary>关联的客户信息</summary>
        public Customer Customer { get; set; }

        /// <summary>关联等级名称</summary>
        public string LevelName { get; set; }

        /// <summary>可用佣金 = 累计佣金 - 已提现</summary>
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
