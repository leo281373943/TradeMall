using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using TradeMall.Common;
using TradeMall.DAL;
using TradeMall.Model;

namespace TradeMall.BLL
{
    /// <summary>
    /// 支付业务逻辑层：西联汇款人工核验 + PayPal IPN 自动核验入账
    /// </summary>
    public class PaymentBLL
    {
        private readonly PaymentDAL _dal = new PaymentDAL();
        private readonly OrderBLL _orderBll = new OrderBLL();
        private readonly CommissionBLL _commissionBll = new CommissionBLL();
        private readonly MemberBLL _memberBll = new MemberBLL();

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

        /// <summary>
        /// 核验西联汇款：确认收款即视为成单，自动触发分销佣金计算，并记录核验人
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

        /// <summary>
        /// 处理 PayPal IPN 异步通知：
        /// 1) 回传 PayPal 验签；2) 校验商户/订单/币种/状态/金额；
        /// 3) 事务内入账并更新订单；4) 触发分销佣金与会员积分。
        /// 任何验签或字段不符均拒绝入账；重复通知幂等忽略。
        /// </summary>
        public bool ProcessPayPalIpn(string rawBody, out string message)
        {
            message = string.Empty;
            string verify = PayPalHelper.VerifyIpn(rawBody, null);
            if (!string.Equals(verify, "VERIFIED", StringComparison.OrdinalIgnoreCase))
            {
                message = "PayPal IPN verification failed: " + verify;
                return false;
            }

            Dictionary<string, string> ipn = PayPalHelper.ParseIpn(rawBody);
            Order order = _orderBll.GetByOrderNo(PayPalHelper.Get(ipn, "invoice"));
            if (order == null)
            {
                message = "Order not found for IPN invoice";
                return false;
            }

            string error;
            if (!PayPalHelper.ValidateIpnFields(ipn, order.OrderNo, order.TotalAmount, out error))
            {
                message = error;
                return false;
            }

            string txnId = PayPalHelper.Get(ipn, "txn_id");
            decimal amount;
            if (!decimal.TryParse(PayPalHelper.Get(ipn, "mc_gross"), NumberStyles.Number,
                CultureInfo.InvariantCulture, out amount))
            {
                message = "Invalid IPN amount";
                return false;
            }

            try
            {
                int orderId = _dal.RecordPayPalPayment(order.Id, txnId,
                    PayPalHelper.Get(ipn, "payer_email"),
                    PayPalHelper.Get(ipn, "payment_status"),
                    PayPalHelper.Get(ipn, "mc_currency"),
                    amount,
                    "PayPal IPN verified");
                if (orderId > 0)
                {
                    _commissionBll.GenerateForOrder(orderId);
                    _memberBll.EarnPointsForOrder(orderId);
                    message = "PayPal payment recorded and order confirmed";
                }
                else
                {
                    message = "Duplicate IPN or order status changed, ignored";
                }
                return true;
            }
            catch (SqlException ex)
            {
                // 唯一索引冲突：并发重复通知，视为幂等成功
                if (ex.Number == 2601 || ex.Number == 2627)
                {
                    message = "Duplicate PayPal transaction, ignored";
                    return true;
                }
                message = "Database error while recording PayPal payment";
                return false;
            }
        }
    }
}
