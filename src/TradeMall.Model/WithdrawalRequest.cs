using System;

namespace TradeMall.Model
{
    /// <summary>提现申请状态</summary>
    public enum WithdrawalStatus
    {
        Pending = 0,   // 待审核
        Paid = 1,      // 已完成（管理员线下 PayPal 打款后系统自动转为已完成）
        Rejected = 2,  // 已拒绝
        Approved = 3   // 审核通过·待打款（管理员审核通过，等待线下 PayPal 打款）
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
        public DateTime? PaidOn { get; set; }
        public string PaidBy { get; set; }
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
                    case (int)WithdrawalStatus.Approved: return "审核通过·待打款";
                    case (int)WithdrawalStatus.Paid: return "已完成";
                    case (int)WithdrawalStatus.Rejected: return "已拒绝";
                    default: return "未知";
                }
            }
        }
    }
}
