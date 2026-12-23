using System;
using System.Collections.Generic;
using TradeMall.Common;
using TradeMall.DAL;
using TradeMall.Model;

namespace TradeMall.BLL
{
    /// <summary>
    /// 分销商业务逻辑层
    /// </summary>
    public class DistributorBLL
    {
        private readonly DistributorDAL _dal = new DistributorDAL();
        private readonly SettingDAL _settings = new SettingDAL();

        public Distributor GetById(int id) { return id > 0 ? _dal.GetById(id) : null; }
        public Distributor GetByCode(string code) { return string.IsNullOrEmpty(code) ? null : _dal.GetByCode(code); }
        public Distributor GetByCustomerId(int customerId) { return _dal.GetByCustomerId(customerId); }
        public List<DistributorLevel> GetLevels() { return _dal.GetLevels(); }

        public List<Distributor> GetPaged(int pageIndex, int pageSize, out int totalCount, int statusFilter)
        {
            return _dal.GetPaged(pageIndex, pageSize, out totalCount, statusFilter);
        }

        /// <summary>
        /// 客户申请成为分销商：生成唯一推广码
        /// </summary>
        public string Apply(int customerId, string note)
        {
            if (customerId <= 0) throw new ArgumentException("请先登录或注册客户账号");
            Distributor existing = _dal.GetByCustomerId(customerId);
            if (existing != null) return existing.Code;

            string prefix = _settings.GetValue("DistributorCodePrefix", "TM");
            string code = prefix + StringHelper.GenerateOrderNo().Substring(6, 8).ToUpperInvariant();
            return _dal.Apply(customerId, code, note ?? string.Empty);
        }

        public void Approve(int id, string admin) { _dal.Approve(id, admin); }
        public void Reject(int id, string admin, string note) { _dal.Reject(id, admin, note); }
        public void SetStatus(int id, int status) { _dal.SetStatus(id, status); }

        public decimal GetMinWithdrawAmount()
        {
            return _settings.GetDecimal("WithdrawAmountPerRequest", _settings.GetDecimal("MinWithdrawAmount", 100m));
        }

        public void SetPayPalAccount(int distributorId, string account)
        {
            new WithdrawalBLL().SetPayPalAccount(distributorId, account);
        }

        public decimal GetDefaultCommissionRate()
        {
            return _settings.GetDecimal("DefaultCommissionRate", 0.05m);
        }
    }
}
