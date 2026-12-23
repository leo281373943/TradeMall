using System;

namespace TradeMall.Model
{
    /// <summary>提现申请状态</summary>
    public enum WithdrawalStatus
    {
        Pending = 0,
        Paid = 1,
        Rejected = 2
    }

    /// <summary>
    /// 分销商佣金提现申请
    /// </summary>
    [Serializable]
    public class WithdrawalRequest
    {
        public int Id { get; set; }
        public int DistributorId { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; }
        public string PaymentAccount { get; set; }
        public string Remark { get; set; }
        public int Status { get; set; }
        public string ReviewedBy { get; set; }
        public DateTime? ReviewedOn { get; set; }
        public string ReviewRemark { get; set; }
        public DateTime CreatedOn { get; set; }

        public string DistributorCode { get; set; }
        public string CustomerName { get; set; }

        public string StatusText
        {
            get
            {
                switch (Status)
                {
                    case (int)WithdrawalStatus.Pending: return "待审核";
                    case (int)WithdrawalStatus.Paid: return "已打款";
                    case (int)WithdrawalStatus.Rejected: return "已拒绝";
                    default: return "未知";
                }
            }
        }
    }
}
