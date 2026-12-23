using System.Collections.Generic;

namespace TradeMall.Web.Helpers
{
    /// <summary>后台审计动作中文标签映射</summary>
    public static class AdminAuditLabel
    {
        private static readonly Dictionary<string, string> Actions = new Dictionary<string, string>
        {
            { "Login", "登录后台" },
            { "Logout", "退出登录" },
            { "ChangePassword", "修改登录密码" },
            { "VerifyPayment", "核验西联汇款" }, { "PayPalIpn", "PayPal 异步通知" },
            { "PaymentSettings", "保存支付设置" },
            { "Ship", "标记发货" },
            { "Complete", "完成订单" },
            { "CancelOrder", "取消订单" },
            { "ExportOrders", "导出订单对账表" },
            { "ApproveDistributor", "审核通过分销商" },
            { "RejectDistributor", "驳回分销商申请" },
            { "ToggleDistributor", "启停分销商" },
            { "EditRule", "保存佣金规则" },
            { "DeleteRule", "删除佣金规则" },
            { "Currencies", "保存币种汇率" },
            { "UpdateSetting", "更新系统设置" },
            { "VoidCommission", "作废佣金记录" },
            { "ReviewWithdrawal", "审核提现申请" },
            { "MarkWithdrawalPaid", "确认提现已打款" },
            { "EditProduct", "保存商品" },
            { "DeleteProduct", "删除商品" },
            { "ToggleProduct", "启停商品" },
            { "SaveCategory", "保存分类" },
            { "DeleteCategory", "删除分类" },
            { "ReviewStatus", "审核商品评价" },
            { "DeleteReview", "删除商品评价" },
            { "PublishReview", "发布虚拟会员评价" },
            { "PublishQuestion", "发布虚拟会员产品问答" },
            { "AnswerQuestion", "回复产品问答" },
            { "QuestionStatus", "设置产品问答状态" },
            { "DeleteQuestion", "删除产品问答" },
            { "AddVirtualMember", "添加虚拟会员" },
            { "DeleteVirtualMember", "删除虚拟会员" },
            { "SaveCoupon", "保存优惠券" },
            { "DeleteCoupon", "删除优惠券" },
            { "SaveBanner", "保存首页轮播" },
            { "DeleteBanner", "删除首页轮播" },
            { "InquiryStatus", "处理询价留言" },
            { "DeleteInquiry", "删除询价留言" },
            { "AdjustPoints", "调整会员积分" },
            { "SaveMemberLevels", "保存会员等级配置" },
            { "SaveMemberLevel", "保存会员等级" },
            { "Upload", "上传图片" },
            { "UploadMulti", "批量上传图片" },
            { "DeleteImage", "删除图片" },
            { "EditAdmin", "保存管理员账号" },
            { "ToggleAdmin", "启停管理员账号" },
            { "ResetAdminPassword", "重置管理员密码" },
            { "DeleteAdmin", "删除管理员账号" },
            { "EditRole", "保存角色权限" },
            { "ToggleRole", "启停角色" },
            { "DeleteRole", "删除角色" }
        };

        public static string Action(string action)
        {
            if (string.IsNullOrEmpty(action)) return string.Empty;
            string label;
            return Actions.TryGetValue(action, out label) ? label : action;
        }
    }
}
