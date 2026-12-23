using System;

namespace TradeMall.Web.Helpers
{
    /// <summary>前台英文站对分销模块中文状态文案的展示映射（模型 StatusText 为后台中文）</summary>
    public static class DistributorLabel
    {
        public static string DistributorStatus(string text)
        {
            switch (text)
            {
                case "申请中": return "Pending";
                case "正常": return "Active";
                case "已冻结": return "Frozen";
                case "已拒绝": return "Rejected";
                default: return string.IsNullOrEmpty(text) ? "Unknown" : text;
            }
        }

        public static string LevelName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Standard";
            switch (name)
            {
                case "普通分销商": return "Standard Distributor";
                case "白银分销商": return "Silver Distributor";
                case "黄金分销商": return "Gold Distributor";
                case "钻石分销商": return "Diamond Distributor";
                default: return name;
            }
        }

        public static string CommissionStatus(string text)
        {
            switch (text)
            {
                case "未生效": return "Inactive (Pending)";
                case "待提现": return "Available";
                case "已作废": return "Void";
                case "已结算": return "Settled";
                default: return string.IsNullOrEmpty(text) ? "Unknown" : text;
            }
        }

        public static string WithdrawalStatus(string text)
        {
            switch (text)
            {
                case "待审核": return "Pending Review";
                case "审核通过·待打款": return "Approved · Awaiting PayPal Payout";
                case "已完成": return "Completed";
                case "已拒绝": return "Rejected";
                default: return string.IsNullOrEmpty(text) ? "Unknown" : text;
            }
        }

        public static string CommissionRemark(string remark)
        {
            if (string.IsNullOrEmpty(remark)) return "";
            if (remark.IndexOf("订单完成满", StringComparison.Ordinal) >= 0) return "Credited after the order completion holding period";
            if (remark.IndexOf("订单未达完成状态", StringComparison.Ordinal) >= 0) return "Voided: order did not reach completed status";
            if (remark.IndexOf("订单取消", StringComparison.Ordinal) >= 0) return "Voided: order cancelled";
            return remark.Replace("订单", "Order")
                         .Replace("佣金", "commission")
                         .Replace("作废", "voided")
                         .Replace("取消", "cancelled");
        }
    }
}
