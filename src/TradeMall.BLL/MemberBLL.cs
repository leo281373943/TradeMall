using System;
using System.Collections.Generic;
using TradeMall.Common;
using TradeMall.DAL;
using TradeMall.Model;

namespace TradeMall.BLL
{
    /// <summary>会员业务逻辑层：等级折扣、成长升级、积分发放/扣回/兑换、地址簿</summary>
    public class MemberBLL
    {
        private readonly MemberDAL _dal = new MemberDAL();
        private readonly OrderDAL _orderDal = new OrderDAL();
        private readonly CustomerDAL _customerDal = new CustomerDAL();
        private readonly SettingDAL _settingDal = new SettingDAL();
        private readonly CouponBLL _couponBll = new CouponBLL();

        /* -------------------- 会员等级 -------------------- */
        public List<MemberLevel> GetLevels(bool activeOnly) { return _dal.GetLevels(activeOnly); }
        public MemberLevel GetLevel(int id) { return _dal.GetLevel(id); }

        public MemberLevel GetCurrentLevel(Customer customer)
        {
            if (customer == null) return _dal.GetLevel(1);
            return _dal.GetLevel(customer.LevelId) ?? _dal.GetLevelBySpent(customer.TotalSpent);
        }

        /// <summary>获取当前会员可享的订单折扣比例</summary>
        public decimal GetDiscountRate(Customer customer)
        {
            MemberLevel level = GetCurrentLevel(customer);
            return level == null ? 0 : level.DiscountRate;
        }

        /// <summary>获取下一等级（用于展示成长进度）</summary>
        public MemberLevel GetNextLevel(Customer customer)
        {
            decimal spent = customer == null ? 0 : customer.TotalSpent;
            MemberLevel next = null;
            foreach (MemberLevel level in _dal.GetLevels(true))
            {
                if (level.MinSpent > spent && (next == null || level.MinSpent < next.MinSpent))
                    next = level;
            }
            return next;
        }

        /* -------------------- 订单积分与成长 -------------------- */
        /// <summary>订单确认收款后发放积分并升级（幂等）</summary>
        public void EarnPointsForOrder(int orderId)
        {
            Order order = _orderDal.GetById(orderId);
            if (order == null || order.Status == (int)OrderStatus.Cancelled) return;
            if (string.IsNullOrEmpty(order.OrderNo)) return;
            if (_dal.HasPointsForOrder(order.OrderNo, (int)MemberPointType.OrderEarn)) return;

            Customer customer = ResolveCustomer(order);
            if (customer == null) return;

            decimal totalSpent = _dal.GetTotalSpent(customer.Id, order.Email);
            MemberLevel level = _dal.GetLevelBySpent(totalSpent);
            _dal.UpdateSpentAndLevel(customer.Id, totalSpent, level == null ? 1 : level.Id);

            decimal baseRate = _settingDal.GetDecimal("PointsPerDollar", 1m);
            decimal pointsRate = level == null ? 1m : level.PointsRate;
            int points = (int)Math.Round(order.TotalAmount * pointsRate * baseRate);
            if (points > 0)
            {
                _dal.ChangePoints(customer.Id, points, (int)MemberPointType.OrderEarn,
                    order.OrderNo, "订单 " + order.OrderNo + " 消费获得积分");
            }
        }

        /// <summary>订单取消后扣回已发积分并重新核定等级（幂等）</summary>
        public void VoidPointsForOrder(int orderId)
        {
            Order order = _orderDal.GetById(orderId);
            if (order == null || string.IsNullOrEmpty(order.OrderNo)) return;
            if (_dal.HasPointsForOrder(order.OrderNo, (int)MemberPointType.OrderCancel)) return;

            Customer customer = ResolveCustomer(order);
            if (customer == null) return;

            int earned = _dal.GetEarnedPointsForOrder(order.OrderNo);
            if (earned > 0)
            {
                _dal.ChangePoints(customer.Id, -earned, (int)MemberPointType.OrderCancel,
                    order.OrderNo, "订单 " + order.OrderNo + " 取消，扣回积分");
            }
            decimal totalSpent = _dal.GetTotalSpent(customer.Id, order.Email);
            MemberLevel level = _dal.GetLevelBySpent(totalSpent);
            _dal.UpdateSpentAndLevel(customer.Id, totalSpent, level == null ? 1 : level.Id);
        }

        private Customer ResolveCustomer(Order order)
        {
            if (order.CustomerId.HasValue && order.CustomerId.Value > 0)
                return _customerDal.GetById(order.CustomerId.Value);
            if (!string.IsNullOrEmpty(order.Email))
                return _customerDal.GetByEmail(order.Email);
            return null;
        }

        /* -------------------- 积分流水与兑换 -------------------- */
        public List<MemberPoint> GetPoints(int customerId, int pageIndex, int pageSize, out int totalCount)
        {
            return _dal.GetPoints(customerId, pageIndex, pageSize, out totalCount);
        }

        public List<MemberPoint> GetPoints(int customerId, int pageIndex, int pageSize, out int totalCount, int typeFilter)
        {
            return _dal.GetPoints(customerId, pageIndex, pageSize, out totalCount, typeFilter);
        }

        public void GetPointsSummary(int customerId, out int totalEarned, out int totalSpent, out int recordCount)
        {
            _dal.GetPointsSummary(customerId, out totalEarned, out totalSpent, out recordCount);
        }

        public int AdjustPoints(int customerId, int delta, string remark)
        {
            if (customerId <= 0) throw new ArgumentException("客户无效");
            if (delta == 0) throw new ArgumentException("调整积分数不能为 0");
            Customer customer = _customerDal.GetById(customerId);
            if (customer == null) throw new ArgumentException("客户不存在");
            return _dal.ChangePoints(customerId, delta, (int)MemberPointType.AdminAdjust, null,
                string.IsNullOrEmpty(remark) ? "后台调整" : remark);
        }

        /// <summary>积分兑换 5 美元优惠券（满 30 美元可用，限本人一次）</summary>
        public string RedeemCoupon(int customerId, Customer customer)
        {
            int cost = _settingDal.GetInt("PointsRedeemCost", 500);
            if (customer == null || customer.PointsBalance < cost)
                throw new InvalidOperationException("积分不足，需满 " + cost + " 积分才能兑换");

            string code = "MP" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
            _dal.ChangePoints(customerId, -cost, (int)MemberPointType.Redeem, null,
                "兑换 " + cost + " 积分优惠券 " + code);

            try
            {
                Coupon coupon = new Coupon();
                coupon.Code = code;
                coupon.Description = "会员积分兑换 5 美元优惠券（客户 #" + customerId + "）";
                coupon.DiscountType = (int)CouponDiscountType.FixedAmount;
                coupon.Value = 5m;
                coupon.MinOrderAmount = 30m;
                coupon.MaxUses = 1;
                coupon.ValidFrom = DateTime.Now;
                coupon.ValidTo = DateTime.Now.AddDays(90);
                coupon.IsActive = true;
                _couponBll.Save(coupon);
            }
            catch
            {
                // 补偿：优惠券生成失败则退回积分
                _dal.ChangePoints(customerId, cost, (int)MemberPointType.AdminAdjust, null, "积分兑换失败退回");
                throw;
            }
            return code;
        }

        /* -------------------- 收货地址簿 -------------------- */
        public List<CustomerAddress> GetAddresses(int customerId) { return _dal.GetAddresses(customerId); }
        public CustomerAddress GetAddress(int id, int customerId) { return _dal.GetAddress(id, customerId); }
        public void SaveAddress(CustomerAddress addr) { _dal.SaveAddress(addr); }
        public void DeleteAddress(int id, int customerId) { _dal.DeleteAddress(id, customerId); }
        public void SetDefaultAddress(int id, int customerId) { _dal.SetDefaultAddress(id, customerId); }

        /* -------------------- 后台会员管理 -------------------- */
        public List<MemberListItem> GetMemberList(int pageIndex, int pageSize, out int totalCount)
        {
            return _dal.GetMemberList(pageIndex, pageSize, out totalCount);
        }

        public List<MemberListItem> GetMemberList(int pageIndex, int pageSize, out int totalCount, int virtualFilter)
        {
            return _dal.GetMemberList(pageIndex, pageSize, out totalCount, virtualFilter);
        }

        public void SaveLevel(MemberLevel level) { _dal.SaveLevel(level); }
    }
}
