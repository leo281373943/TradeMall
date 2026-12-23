using System;
using System.Collections.Generic;
using System.Text;
using System.Web;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Model;

namespace TradeMall.Web.Filters
{
    /// <summary>
    /// 后台操作审计：自动记录管理员登录/登出及所有后台写操作（POST），
    /// 包含操作人、模块、动作、目标、操作摘要、IP、结果、时间；密码/验证码/令牌等敏感字段不记录。
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true, AllowMultiple = false)]
    public sealed class AdminAuditAttribute : FilterAttribute, IActionFilter
    {
        private const string ItemKey = "TradeMall_AdminAuditState";
        private static readonly AdminAuditBLL AuditBll = new AdminAuditBLL();
        private static readonly string[] IdKeys = new string[]
        {
            "id", "orderId", "paymentId", "customerId", "productId", "categoryId", "couponId", "bannerId", "adminId"
        };

        private sealed class AuditState
        {
            public string Controller;
            public string Action;
            public string Method;
            public string Module;
            public string Target;
            public string Detail;
            public string Ip;
            public string UserAgent;
            public Admin Admin;
            public bool ShouldLog;
        }

        public void OnActionExecuting(ActionExecutingContext filterContext)
        {
            string controller = GetController(filterContext);
            if (string.IsNullOrEmpty(controller) ||
                !controller.StartsWith("Admin", StringComparison.OrdinalIgnoreCase)) return;

            string action = GetAction(filterContext);
            if (action == "Captcha" || action == "MediaPicker" || action == "AuditLogs") return;

            bool isPost = string.Equals(filterContext.HttpContext.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase);
            if (!isPost && action != "Logout") return;

            HttpRequestBase req = filterContext.HttpContext.Request;
            AuditState state = new AuditState();
            state.Controller = controller;
            state.Action = action;
            state.Method = req.HttpMethod;
            state.Module = ResolveModule(controller, action);
            state.Ip = GetIp(req);
            state.UserAgent = Trim(req.UserAgent, 256);
            state.Admin = filterContext.HttpContext.Session["TradeMall_Admin"] as Admin;
            state.ShouldLog = true;

            string[] parts = ExtractParams(filterContext.ActionParameters);
            state.Target = parts[0];
            state.Detail = parts[1];
            filterContext.HttpContext.Items[ItemKey] = state;
        }

        public void OnActionExecuted(ActionExecutedContext filterContext)
        {
            AuditState state = filterContext.HttpContext.Items[ItemKey] as AuditState;
            if (state == null || !state.ShouldLog) return;
            filterContext.HttpContext.Items[ItemKey] = null;

            Admin admin = state.Admin;
            if (admin == null && state.Action == "Login")
            {
                string username = filterContext.HttpContext.Request.Form["username"];
                if (!string.IsNullOrEmpty(username))
                {
                    admin = new Admin { Username = username };
                }
            }

            string result = "成功";
            if (filterContext.Exception != null)
            {
                result = "失败";
            }
            else
            {
                object auditResult = filterContext.Controller.ViewData["AuditResult"];
                if (auditResult != null && !string.IsNullOrEmpty(auditResult.ToString()))
                {
                    result = auditResult.ToString();
                }
                else
                {
                    object viewError = filterContext.Controller.ViewData["Error"];
                    if (viewError != null && !string.IsNullOrEmpty(viewError.ToString()))
                    {
                        result = "失败";
                    }
                }
            }

            string detail = state.Detail;
            object auditDetail = filterContext.Controller.ViewData["AuditDetail"];
            if (auditDetail != null && !string.IsNullOrEmpty(auditDetail.ToString()))
            {
                detail = auditDetail.ToString();
            }
            else if (state.Action == "Login" && result == "成功")
            {
                detail = "登录成功";
            }
            else if (state.Action == "Logout")
            {
                detail = "退出登录";
            }
            else if (result == "失败")
            {
                object err = filterContext.Controller.ViewData["Error"];
                if (err != null && !string.IsNullOrEmpty(err.ToString()))
                {
                    detail = Append(detail, err.ToString());
                }
                if (filterContext.Exception != null)
                {
                    detail = Append(detail, "系统异常：" + filterContext.Exception.GetType().Name);
                }
            }

            AuditBll.Write(admin, state.Module, state.Action, state.Method,
                state.Target, detail, state.Ip, state.UserAgent, result);
        }

        private static string[] ExtractParams(IDictionary<string, object> parameters)
        {
            List<string> targets = new List<string>();
            List<string> details = new List<string>();
            if (parameters == null) return new string[] { null, null };

            foreach (KeyValuePair<string, object> kv in parameters)
            {
                string key = kv.Key;
                if (IsSensitive(key)) continue;
                object value = kv.Value;
                if (value == null) continue;

                string text;
                if (value is string) text = (string)value;
                else if (value is DateTime) text = ((DateTime)value).ToString("yyyy-MM-dd");
                else if (value is int || value is long || value is decimal || value is bool)
                {
                    text = Convert.ToString(value);
                }
                else continue; // 跳过复杂对象（表单模型等）

                text = Trim(text, 120);
                if (string.IsNullOrEmpty(text)) continue;

                foreach (string idKey in IdKeys)
                {
                    if (string.Equals(key, idKey, StringComparison.OrdinalIgnoreCase))
                    {
                        targets.Add(key + "=" + text);
                        break;
                    }
                }
                details.Add(key + "=" + text);
            }
            return new string[] { string.Join(", ", targets.ToArray()), string.Join("；", details.ToArray()) };
        }

        private static bool IsSensitive(string key)
        {
            if (string.IsNullOrEmpty(key) || key.StartsWith("__", StringComparison.Ordinal)) return true;
            string lower = key.ToLowerInvariant();
            if (lower.Contains("password") || lower.Contains("captcha") || lower.Contains("token") ||
                lower.Contains("secret") || lower.Contains("description") || lower.Contains("imageurls"))
                return true;
            return lower == "file" || lower == "files" || lower == "form" || lower == "model" ||
                   lower == "banner" || lower == "coupon" || lower == "product" || lower == "category" ||
                   lower == "level" || lower == "rule";
        }

        private static string ResolveModule(string controller, string action)
        {
            if (action == "Admins" || action == "EditAdmin" || action == "ToggleAdmin" ||
                action == "ResetAdminPassword" || action == "DeleteAdmin" || action == "Roles" ||
                action == "EditRole" || action == "ToggleRole" || action == "DeleteRole") return "管理员与角色";
            if (action == "Media" || action == "MediaPicker" || action == "Upload" ||
                action == "UploadMulti" || action == "DeleteImage") return "图片素材";
            if (action == "Members" || action == "AdjustPoints" || action == "MemberPoints" ||
                action == "MemberLevels" || action == "SaveMemberLevels" || action == "SaveMemberLevel" ||
                action == "AddVirtualMember" || action == "DeleteVirtualMember") return "会员管理";
            if (action == "Reviews" || action == "ReviewStatus" || action == "DeleteReview" || action == "PublishReview" ||
                action == "Questions" || action == "PublishQuestion" || action == "AnswerQuestion" ||
                action == "QuestionStatus" || action == "DeleteQuestion" ||
                action == "Inquiries" || action == "InquiryStatus" || action == "DeleteInquiry" ||
                action == "Subscribers") return "订单与服务";
            if (action == "Products" || action == "EditProduct" || action == "DeleteProduct" ||
                action == "ToggleProduct" || action == "Categories" || action == "SaveCategory" ||
                action == "DeleteCategory" || action == "Coupons" || action == "SaveCoupon" ||
                action == "DeleteCoupon" || action == "Banners" || action == "SaveBanner" ||
                action == "DeleteBanner") return "商品与内容";
            if (action == "Orders" || action == "Ship" || action == "Complete" || action == "CancelOrder" ||
                action == "ExportOrders" || action == "Payments" || action == "VerifyPayment" || action == "PaymentSettings") return "订单与支付";
            if (action == "Distributors" || action == "ApproveDistributor" || action == "RejectDistributor" ||
                action == "ToggleDistributor" || action == "CommissionRules" || action == "EditRule" ||
                action == "DeleteRule" || action == "Commissions" || action == "VoidCommission" ||
                action == "Withdrawals" || action == "ReviewWithdrawal" || action == "MarkWithdrawalPaid") return "分销管理";
            return "系统管理";
        }

        private static string GetController(ActionExecutingContext ctx)
        {
            object value;
            return ctx.RouteData.Values.TryGetValue("controller", out value) ? Convert.ToString(value) : null;
        }

        private static string GetAction(ActionExecutingContext ctx)
        {
            object value;
            return ctx.RouteData.Values.TryGetValue("action", out value) ? Convert.ToString(value) : null;
        }

        private static string GetIp(HttpRequestBase req)
        {
            string ip = req.UserHostAddress;
            if (string.IsNullOrEmpty(ip)) ip = req.ServerVariables["HTTP_X_FORWARDED_FOR"];
            if (!string.IsNullOrEmpty(ip) && ip.IndexOf(',') >= 0) ip = ip.Split(',')[0].Trim();
            return Trim(ip, 64);
        }

        private static string Append(string a, string b)
        {
            if (string.IsNullOrEmpty(a)) return b;
            if (string.IsNullOrEmpty(b)) return a;
            return a + "；" + b;
        }

        private static string Trim(string text, int max)
        {
            if (string.IsNullOrEmpty(text)) return null;
            return text.Length > max ? text.Substring(0, max) : text;
        }
    }
}
