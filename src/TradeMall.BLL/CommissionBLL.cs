using System;
using System.Collections.Generic;
using TradeMall.DAL;
using TradeMall.Model;

namespace TradeMall.BLL
{
    /// <summary>
    /// 佣金业务逻辑层
    /// </summary>
    public class CommissionBLL
    {
        private readonly CommissionDAL _dal = new CommissionDAL();
        private readonly CommissionRuleDAL _ruleDal = new CommissionRuleDAL();
        private readonly SettingDAL _settings = new SettingDAL();

        public List<CommissionRecord> GetByDistributor(int distributorId)
        {
            return _dal.GetByDistributor(distributorId);
        }

        public CommissionRecord GetById(int id)
        {
            return _dal.GetById(id);
        }

        public List<CommissionRecord> GetPaged(int pageIndex, int pageSize, out int totalCount, int statusFilter)
        {
            return _dal.GetPaged(pageIndex, pageSize, out totalCount, statusFilter);
        }

        public List<CommissionRule> GetAllRules()
        {
            return _ruleDal.GetAll();
        }

        public CommissionRule GetRule(int id)
        {
            return _ruleDal.GetById(id);
        }

        public void SaveRule(CommissionRule rule)
        {
            if (rule == null) throw new ArgumentNullException("rule");
            if (string.IsNullOrEmpty(rule.Name)) throw new ArgumentException("规则名称不能为空");
            if (rule.CommissionValue < 0) throw new ArgumentException("佣金值不能为负数");
            if (rule.CommissionType == (int)CommissionType.Percentage && rule.CommissionValue > 1)
                throw new ArgumentException("百分比佣金不能超过 100%（最大值为 1）");
            _ruleDal.Save(rule);
        }

        public void DeleteRule(int id)
        {
            _ruleDal.Delete(id);
        }

        /// <summary>
        /// 订单成单后生成佣金（由支付核验或后台改状态触发）
        /// </summary>
        public decimal GenerateForOrder(int orderId)
        {
            int onStatus = _settings.GetInt("CommissionOnStatus", (int)OrderStatus.PaymentVerified);
            return _dal.GenerateForOrder(orderId, onStatus);
        }

        /// <summary>
        /// 订单取消/退款时作废佣金并扣回
        /// </summary>
        public void VoidForOrder(int orderId, string reason)
        {
            _dal.VoidForOrder(orderId, reason ?? string.Empty);
        }

        public void GetStats(out decimal available, out decimal settled, out int count)
        {
            _dal.GetStats(out available, out settled, out count);
        }

        public List<Setting> GetSettings()
        {
            return _settings.GetAll();
        }

        public void UpdateSetting(string key, string value, string description)
        {
            if (key == "DefaultCommissionRate")
            {
                decimal d;
                if (!decimal.TryParse(value, out d) || d < 0 || d > 1)
                    throw new ArgumentException("默认佣金比例必须为 0 到 1 之间的小数（如 0.10 表示 10%）");
            }
            else if (key == "MinWithdrawAmount")
            {
                decimal d;
                if (!decimal.TryParse(value, out d) || d < 0)
                    throw new ArgumentException("最低提现金额不能小于 0");
            }
            else if (key == "CommissionOnStatus")
            {
                int s;
                if (!int.TryParse(value, out s) || s < (int)OrderStatus.PaymentVerified || s > (int)OrderStatus.Completed)
                    throw new ArgumentException("计佣订单状态必须为已确认收款、已发货或已完成");
            }
            _settings.SetValue(key, value, description);
        }
    }
}
