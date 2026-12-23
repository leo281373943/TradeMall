namespace TradeMall.Model
{
    /// <summary>
    /// 分销商等级：等级比例作为未命中专属规则时的兜底比例
    /// </summary>
    public class DistributorLevel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal CommissionRate { get; set; }
        public int MinOrders { get; set; }
        public decimal MinSalesAmount { get; set; }
        public int SortOrder { get; set; }
        public string Description { get; set; }
    }
}
