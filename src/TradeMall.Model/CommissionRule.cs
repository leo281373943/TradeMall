using System;

namespace TradeMall.Model
{
    /// <summary>佣金规则作用域</summary>
    public enum CommissionScope
    {
        Global = 1,
        Category = 2,
        Product = 3,
        Distributor = 4
    }

    /// <summary>佣金计算方式</summary>
    public enum CommissionType
    {
        Percentage = 0,
        FixedAmount = 1
    }

    /// <summary>
    /// 佣金规则：支持全局/分类/产品/分销商专属，按 Priority 决定优先级
    /// </summary>
    [Serializable]
    public class CommissionRule
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int Scope { get; set; }
        public int TargetId { get; set; }
        public int? DistributorId { get; set; }
        public int CommissionType { get; set; }
        public decimal CommissionValue { get; set; }
        public decimal? MaxCommission { get; set; }
        public int Priority { get; set; }
        public bool IsActive { get; set; }
        public DateTime? EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public DateTime CreatedOn { get; set; }

        public string ScopeText
        {
            get
            {
                switch (Scope)
                {
                    case (int)CommissionScope.Global: return "全局";
                    case (int)CommissionScope.Category: return "分类";
                    case (int)CommissionScope.Product: return "产品";
                    case (int)CommissionScope.Distributor: return "分销商专属";
                    default: return "未知";
                }
            }
        }
    }
}
