using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TradeMall.DAL;
using TradeMall.Model;

namespace TradeMall.BLL
{
    /// <summary>
    /// 提现业务逻辑层
    /// 规则：可提现金额满 100 美元（固定金额）、每月一次、须先设置收款 PayPal 账号；
    ///       管理员审核通过后线下 PayPal 打款，打款后管理员操作「已打款」系统自动转为「已完成」。
    /// </summary>
    public class WithdrawalBLL
    {
        private static readonly Regex PayPalEmailRegex = new Regex(
            @"^[\w\-\.]+@([\w-]+\.)+[a-zA-Z]{2,}$", RegexOptions.Compiled);

        private readonly WithdrawalDAL _dal = new WithdrawalDAL();
        private readonly DistributorDAL _distributorDal = new DistributorDAL();
        private readonly SettingDAL _settings = new SettingDAL();

        /// <summary>每次提现固定金额（美元）</summary>
        public decimal FixedAmount
        {
            get { return _settings.GetDecimal("WithdrawAmountPerRequest", _settings.GetDecimal("MinWithdrawAmount", 100m)); }
        }

        /// <summary>每个自然月最多提现次数</summary>
        public int MonthlyLimit
        {
            get
            {
                int limit = _settings.GetInt("WithdrawMonthlyLimit", 1);
                return limit < 1 ? 1 : limit;
            }
        }

        public int CountInCurrentMonth(int distributorId)
        {
            return _dal.CountInCurrentMonth(distributorId);
        }

        public List<WithdrawalRequest> GetByDistributor(int distributorId)
        {
            return _dal.GetByDistributor(distributorId);
        }

        public List<WithdrawalRequest> GetPaged(int pageIndex, int pageSize, out int totalCount, int statusFilter)
        {
            return _dal.GetPaged(pageIndex, pageSize, out totalCount, statusFilter);
        }

        /// <summary>校验并设置分销商收款 PayPal 账号</summary>
        public void SetPayPalAccount(int distributorId, string account)
        {
            Distributor distributor = _distributorDal.GetById(distributorId);
            if (distributor == null) throw new ArgumentException("分销商不存在");
            if (distributor.Status != (int)DistributorStatus.Approved) throw new InvalidOperationException("分销商账号未生效");
            string email = (account ?? string.Empty).Trim();
            if (!PayPalEmailRegex.IsMatch(email)) throw new ArgumentException("请输入有效的 PayPal 收款邮箱地址");
            _distributorDal.SetPayPalAccount(distributorId, email);
        }

        /// <summary>
        /// 提交提现申请：固定金额、每月一次、可提现金额足够、已设置 PayPal 账号
        /// </summary>
        public void Submit(int distributorId, string remark)
        {
            Distributor distributor = _distributorDal.GetById(distributorId);
            if (distributor == null) throw new ArgumentException("分销商不存在");
            if (distributor.Status != (int)DistributorStatus.Approved) throw new InvalidOperationException("分销商账号未生效");

            string paypal = (distributor.PayPalAccount ?? string.Empty).Trim();
            if (!PayPalEmailRegex.IsMatch(paypal))
                throw new InvalidOperationException("请先在分销中心设置收款 PayPal 账号后再申请提现");

            decimal fixedAmount = FixedAmount;
            if (fixedAmount <= 0) throw new InvalidOperationException("提现金额参数配置异常");

            // 每月一次（已拒绝的不占用次数）
            if (_dal.CountInCurrentMonth(distributorId) >= MonthlyLimit)
                throw new InvalidOperationException("每个自然月仅可申请一次提现，本月已提交过申请");

            // 可提现金额 = 已到账佣金 - 已打款 - 在途占用
            if (distributor.WithdrawableCommission < fixedAmount)
                throw new InvalidOperationException(
                    "可提现金额不足 " + fixedAmount.ToString("0.00") + " 美元，当前可提现 " +
                    distributor.WithdrawableCommission.ToString("0.00") + " 美元");

            _dal.Insert(distributorId, fixedAmount, "PayPal", paypal, remark ?? string.Empty);
        }

        /// <summary>管理员审核通过：0 待审核 -> 3 审核通过·待打款</summary>
        public bool Approve(int withdrawalId, string admin, string remark)
        {
            return _dal.Approve(withdrawalId, admin, remark ?? string.Empty);
        }

        /// <summary>管理员拒绝：0 / 3 -> 2 已拒绝</summary>
        public bool Reject(int withdrawalId, string admin, string remark)
        {
            return _dal.Reject(withdrawalId, admin, remark ?? string.Empty);
        }

        /// <summary>管理员线下 PayPal 打款后操作「已打款」：3 -> 1 已完成并扣账结算</summary>
        public bool MarkPaid(int withdrawalId, string admin, string remark)
        {
            return _dal.MarkPaid(withdrawalId, admin, remark ?? string.Empty);
        }
    }
}
