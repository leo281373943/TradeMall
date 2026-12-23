using System;
using System.Collections.Generic;
using TradeMall.DAL;
using TradeMall.Model;

namespace TradeMall.BLL
{
    /// <summary>
    /// 提现业务逻辑层
    /// </summary>
    public class WithdrawalBLL
    {
        private readonly WithdrawalDAL _dal = new WithdrawalDAL();
        private readonly DistributorDAL _distributorDal = new DistributorDAL();
        private readonly SettingDAL _settings = new SettingDAL();

        public List<WithdrawalRequest> GetByDistributor(int distributorId)
        {
            return _dal.GetByDistributor(distributorId);
        }

        public List<WithdrawalRequest> GetPaged(int pageIndex, int pageSize, out int totalCount, int statusFilter)
        {
            return _dal.GetPaged(pageIndex, pageSize, out totalCount, statusFilter);
        }

        public void Submit(int distributorId, decimal amount, string method, string account, string remark)
        {
            Distributor distributor = _distributorDal.GetById(distributorId);
            if (distributor == null) throw new ArgumentException("分销商不存在");
            if (distributor.Status != (int)DistributorStatus.Approved) throw new InvalidOperationException("分销商账号未生效");
            if (amount <= 0) throw new ArgumentException("提现金额必须大于 0");

            decimal min = _settings.GetDecimal("MinWithdrawAmount", 50m);
            if (amount < min) throw new ArgumentException("最低提现金额为 " + min.ToString("0.00"));

            // 可用佣金需扣除尚未审核的提现申请，避免重复提交导致超额提现
            decimal pending = 0;
            List<WithdrawalRequest> requests = _dal.GetByDistributor(distributorId);
            if (requests != null)
            {
                foreach (WithdrawalRequest request in requests)
                {
                    if (request.Status == (int)WithdrawalStatus.Pending) pending += request.Amount;
                }
            }
            decimal available = distributor.TotalCommission - distributor.WithdrawnCommission - pending;
            if (available < 0) available = 0;
            if (amount > available) throw new ArgumentException("提现金额超过可用佣金 " + available.ToString("0.00"));

            _dal.Insert(distributorId, amount,
                string.IsNullOrEmpty(method) ? "WesternUnion" : method,
                account, remark);
        }

        public void Review(int withdrawalId, bool approve, string admin, string remark)
        {
            _dal.Review(withdrawalId, approve, admin, remark);
        }
    }
}
