using System;

namespace TradeMall.Web.Helpers
{
    /// <summary>前台英文站对后台中文会员文案（等级名称、积分类型/备注）的展示映射</summary>
    public static class MemberLabel
    {
        public static string LevelName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Standard";
            switch (name)
            {
                case "普通会员": return "Standard";
                case "银卡会员": return "Silver";
                case "金卡会员": return "Gold";
                case "钻石会员": return "Platinum";
                default: return name;
            }
        }

        public static string LevelDescription(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Earn points on every verified order.";
            switch (name)
            {
                case "普通会员": return "Register free and earn 1 point per USD spent.";
                case "银卡会员": return "Spend 200 USD for 2% off and 1.5x points.";
                case "金卡会员": return "Spend 1,000 USD for 5% off and 2x points.";
                case "钻石会员": return "Spend 5,000 USD for 8% off and 3x points.";
                default: return name;
            }
        }

        /// <summary>积分流水类型英文显示（对应 MemberPointType）</summary>
        public static string PointTypeText(int type)
        {
            switch (type)
            {
                case 1: return "Order Earned";
                case 2: return "Coupon Redemption";
                case 3: return "Account Adjustment";
                case 4: return "Order Cancellation";
                default: return "Other";
            }
        }

        /// <summary>系统生成的中文积分备注转英文；管理员自定义备注原样返回</summary>
        public static string PointRemark(string remark)
        {
            if (string.IsNullOrEmpty(remark)) return "";
            string s = remark.Trim();
            const string earnSuffix = " 消费获得积分";
            if (s.StartsWith("订单 ") && s.EndsWith(earnSuffix))
                return "Order " + s.Substring(3, s.Length - 3 - earnSuffix.Length) + " - points earned";
            const string cancelSuffix = " 取消，扣回积分";
            if (s.StartsWith("订单 ") && s.EndsWith(cancelSuffix))
                return "Order " + s.Substring(3, s.Length - 3 - cancelSuffix.Length) + " cancelled - points reversed";
            if (s.StartsWith("兑换 "))
            {
                string rest = s.Substring(3);
                const string mid = " 积分优惠券 ";
                int idx = rest.IndexOf(mid, StringComparison.Ordinal);
                if (idx > 0)
                    return "Redeemed " + rest.Substring(0, idx) + " points for coupon " + rest.Substring(idx + mid.Length);
            }
            if (s == "后台调整") return "Account adjustment";
            if (s == "积分兑换失败退回") return "Failed redemption refund";
            return s;
        }
    }
}
