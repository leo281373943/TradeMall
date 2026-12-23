using System;
using System.Collections.Generic;

namespace TradeMall.Common
{
    /// <summary>
    /// 后台权限目录与 Action 权限映射（兼容 .NET Framework 3.5）
    /// 权限以功能码为单位保存在 AdminRoles.Permissions（逗号分隔），* 代表全部权限。
    /// </summary>
    public static class AdminPermissions
    {
        public const string All = "*";

        /// <summary>权限分组（用于角色编辑页勾选矩阵）</summary>
        public static readonly string[] Groups = new string[]
        {
            "总览与系统", "订单与服务", "商品与营销", "会员管理", "分销管理"
        };

        private static readonly Dictionary<string, string> Labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "dashboard", "数据看板" },
            { "auditlogs", "审计日志" },
            { "admins", "管理员与角色" },
            { "changepassword", "修改密码" },
            { "orders", "订单管理" },
            { "payments", "西联汇款核验" },
            { "paymentsettings", "支付设置" },
            { "reviews", "评价审核" },
            { "questions", "产品问答" },
            { "inquiries", "询价留言" },
            { "subscribers", "邮件订阅" },
            { "products", "商品管理" },
            { "categories", "分类管理" },
            { "coupons", "优惠券" },
            { "banners", "首页轮播" },
            { "media", "图片素材库" },
            { "currencies", "币种汇率" },
            { "members", "会员列表" },
            { "memberlevels", "会员等级" },
            { "distributors", "分销商" },
            { "commissionrules", "佣金规则" },
            { "commissions", "佣金记录" },
            { "withdrawals", "提现审核" }
        };

        private static readonly Dictionary<string, string> GroupCodes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "总览与系统", "dashboard,auditlogs,admins,changepassword" },
            { "订单与服务", "orders,payments,paymentsettings,reviews,questions,inquiries,subscribers" },
            { "商品与营销", "products,categories,coupons,banners,media,currencies" },
            { "会员管理", "members,memberlevels" },
            { "分销管理", "distributors,commissionrules,commissions,withdrawals" }
        };

        /// <summary>后台 Action 所需权限码；未列出的 Action 视为仅超级管理员可访问</summary>
        private static readonly Dictionary<string, string> ActionMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Index", "dashboard" },
            { "Orders", "orders" }, { "Ship", "orders" }, { "Complete", "orders" }, { "CancelOrder", "orders" }, { "ExportOrders", "orders" },
            { "Payments", "payments" }, { "VerifyPayment", "payments" },
            { "PaymentSettings", "paymentsettings" },
            { "Reviews", "reviews" }, { "ReviewStatus", "reviews" }, { "DeleteReview", "reviews" }, { "PublishReview", "reviews" },
            { "Questions", "questions" }, { "PublishQuestion", "questions" }, { "AnswerQuestion", "questions" },
            { "QuestionStatus", "questions" }, { "DeleteQuestion", "questions" },
            { "AddVirtualMember", "members" }, { "DeleteVirtualMember", "members" },
            { "Inquiries", "inquiries" }, { "InquiryStatus", "inquiries" }, { "DeleteInquiry", "inquiries" },
            { "Subscribers", "subscribers" },
            { "Products", "products" }, { "EditProduct", "products" }, { "DeleteProduct", "products" }, { "ToggleProduct", "products" },
            { "Categories", "categories" }, { "SaveCategory", "categories" }, { "DeleteCategory", "categories" },
            { "Coupons", "coupons" }, { "SaveCoupon", "coupons" }, { "DeleteCoupon", "coupons" },
            { "Banners", "banners" }, { "SaveBanner", "banners" }, { "DeleteBanner", "banners" },
            { "Media", "media" }, { "MediaPicker", "media" }, { "Upload", "media" }, { "UploadMulti", "media" }, { "DeleteImage", "media" },
            { "Currencies", "currencies" },
            { "Members", "members" }, { "MemberPoints", "members" }, { "AdjustPoints", "members" },
            { "MemberLevels", "memberlevels" }, { "SaveMemberLevels", "memberlevels" }, { "SaveMemberLevel", "memberlevels" },
            { "Distributors", "distributors" }, { "ApproveDistributor", "distributors" },
            { "RejectDistributor", "distributors" }, { "ToggleDistributor", "distributors" },
            { "CommissionRules", "commissionrules" }, { "EditRule", "commissionrules" },
            { "DeleteRule", "commissionrules" }, { "UpdateSetting", "commissionrules" },
            { "Commissions", "commissions" }, { "VoidCommission", "commissions" },
            { "Withdrawals", "withdrawals" }, { "ReviewWithdrawal", "withdrawals" }, { "MarkWithdrawalPaid", "withdrawals" },
            { "AuditLogs", "auditlogs" },
            { "ChangePassword", "changepassword" },
            { "Admins", "admins" }, { "EditAdmin", "admins" }, { "SaveAdmin", "admins" },
            { "DeleteAdmin", "admins" }, { "ToggleAdmin", "admins" }, { "ResetAdminPassword", "admins" },
            { "Roles", "admins" }, { "EditRole", "admins" }, { "SaveRole", "admins" },
            { "ToggleRole", "admins" }, { "DeleteRole", "admins" }
        };

        public static string[] CodesInGroup(string group)
        {
            string raw;
            if (!GroupCodes.TryGetValue(group, out raw)) return new string[0];
            return raw.Split(',');
        }

        public static string Label(string code)
        {
            string label;
            return Labels.TryGetValue(code, out label) ? label : code;
        }

        public static bool IsValid(string code)
        {
            return !string.IsNullOrEmpty(code) && Labels.ContainsKey(code);
        }

        /// <summary>获取 Action 对应权限码；返回 null 表示仅超级管理员可访问</summary>
        public static string Required(string action)
        {
            string code;
            return ActionMap.TryGetValue(action, out code) ? code : null;
        }

        /// <summary>校验授权权限串是否包含指定权限</summary>
        public static bool Has(string granted, string permission)
        {
            if (string.IsNullOrEmpty(granted)) return false;
            if (granted.Trim() == All) return true;
            if (string.IsNullOrEmpty(permission)) return false;
            // 修改密码对所有已登录管理员开放
            if (string.Equals(permission, "changepassword", StringComparison.OrdinalIgnoreCase)) return true;
            foreach (string item in granted.Split(','))
            {
                if (string.Equals(item.Trim(), permission, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>清洗权限列表：仅保留合法权限码并去重，包含 * 时归一为全部权限</summary>
        public static string Normalize(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            List<string> result = new List<string>();
            foreach (string piece in raw.Split(new char[] { ',', ' ', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string code = piece.Trim().ToLowerInvariant();
                if (code == All) return All;
                if (IsValid(code) && !result.Contains(code)) result.Add(code);
            }
            result.Sort(StringComparer.Ordinal);
            return string.Join(",", result.ToArray());
        }
    }
}
