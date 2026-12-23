using System.Collections.Generic;
using TradeMall.DAL;
using TradeMall.Model;

namespace TradeMall.BLL
{
    /// <summary>
    /// 西联汇款业务逻辑层
    /// </summary>
    public class PaymentBLL
    {
        private readonly PaymentDAL _dal = new PaymentDAL();

        public List<PaymentRecord> GetByOrderId(int orderId)
        {
            return _dal.GetByOrderId(orderId);
        }

        public List<PaymentRecord> GetPending(int pageIndex, int pageSize, out int totalCount)
        {
            return _dal.GetPending(pageIndex, pageSize, out totalCount);
        }

        public List<PaymentRecord> GetVerified(int count)
        {
            return _dal.GetVerified(count);
        }

        private readonly CommissionBLL _commissionBll = new CommissionBLL();
        private readonly MemberBLL _memberBll = new MemberBLL();

        /// <summary>
        /// 核验汇款：确认收款即视为成单，自动触发分销佣金计算，并记录核验人
        /// </summary>
        public void Verify(int paymentId, string notes, string verifiedBy)
        {
            if (paymentId <= 0) return;

            // 核验在事务内完成并返回订单 Id；已核验/不存在的记录返回 0，不会重复计佣
            int orderId = _dal.Verify(paymentId, notes, verifiedBy);
            if (orderId > 0)
            {
                _commissionBll.GenerateForOrder(orderId);
                _memberBll.EarnPointsForOrder(orderId);
            }
        }
    }
}
