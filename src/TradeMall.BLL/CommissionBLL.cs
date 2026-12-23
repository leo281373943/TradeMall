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
        /// 订单成单后生成「未生效」佣金（由支付核验或后台改状态触发）
        /// </summary>
        public decimal GenerateForOrder(int orderId)
        {
            int onStatus = _settings.GetInt("CommissionOnStatus", (int)OrderStatus.PaymentVerified);
            return _dal.GenerateForOrder(orderId, onStatus);
        }

        /// <summary>
        /// 订单完成时为未生效佣金写入预计到账时间（完成时间 + 等待天数）
        /// </summary>
        public void MarkOrderCompleted(int orderId)
        {
            int holdDays = _settings.GetInt("CommissionHoldDays", 10);
            if (holdDays < 0) holdDays = 0;
            new OrderDAL().SetCommissionAvailableOn(orderId, holdDays);
            ActivateMatured();
        }

        /// <summary>
        /// 激活所有已达账期的佣金（完成满等待天数且订单仍为已完成）
        /// </summary>
        public void ActivateMatured()
        {
            _dal.ActivateMatured();
        }

        /// <summary>
        /// 订单取消/未达完成状态时作废佣金并扣回已到账金额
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
            else if (key == "CommissionHoldDays")
            {
                int d;
                if (!int.TryParse(value, out d) || d < 0 || d > 365)
                    throw new ArgumentException("佣金到账等待天数必须为 0 到 365 之间的整数（默认 10 天）");
            }
            else if (key == "WithdrawAmountPerRequest" || key == "MinWithdrawAmount")
            {
                decimal d;
                if (!decimal.TryParse(value, out d) || d <= 0)
                    throw new ArgumentException("每次提现金额必须大于 0（默认 100 美元）");
            }
            else if (key == "WithdrawMonthlyLimit")
            {
                int d;
                if (!int.TryParse(value, out d) || d < 1 || d > 12)
                    throw new ArgumentException("每月提现次数必须为 1 到 12 之间的整数（默认 1）");
            }
            _settings.SetValue(key, value, description);
        }
    }
}
