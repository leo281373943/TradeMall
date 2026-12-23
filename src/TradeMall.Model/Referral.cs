using System;

namespace TradeMall.Model
{
    /// <summary>
    /// 推荐关系：一个客户只能归属一个分销商（首次成单时锁定）
    /// </summary>
    [Serializable]
    public class Referral
    {
        public int Id { get; set; }
        public int DistributorId { get; set; }
        public int CustomerId { get; set; }
        public int? FirstOrderId { get; set; }
        public int TotalOrders { get; set; }
        public decimal TotalSales { get; set; }
        public decimal TotalCommission { get; set; }
        public DateTime CreatedOn { get; set; }

        /// <summary>被推荐客户姓名（由查询 JOIN 填充）</summary>
        public string CustomerName { get; set; }

        public Customer Customer { get; set; }
    }
}
