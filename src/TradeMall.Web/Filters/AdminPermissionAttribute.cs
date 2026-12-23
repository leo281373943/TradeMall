using System;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using TradeMall.BLL;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.Web.Filters
{
    /// <summary>
    /// 后台 RBAC 权限校验：按 Action 所需权限码检查当前管理员角色权限。
    /// 每次请求从数据库刷新会话中的管理员与权限，停用账号或调整角色/权限后立即生效；
    /// 未在权限映射表中的 Action 默认仅超级管理员可访问。
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true, AllowMultiple = false)]
    public sealed class AdminPermissionAttribute : FilterAttribute, IActionFilter
    {
        private static readonly AdminBLL AdminBll = new AdminBLL();

        public void OnActionExecuting(ActionExecutingContext filterContext)
        {
            object ctrl;
            string controller = filterContext.RouteData.Values.TryGetValue("controller", out ctrl)
                ? Convert.ToString(ctrl) : null;
            if (string.IsNullOrEmpty(controller) ||
                !controller.StartsWith("Admin", StringComparison.OrdinalIgnoreCase)) return;

            object act;
            string action = filterContext.RouteData.Values.TryGetValue("action", out act)
                ? Convert.ToString(act) : null;
            if (action == "Login" || action == "Captcha" || action == "Logout" || action == "AccessDenied") return;

            HttpSessionStateBase session = filterContext.HttpContext.Session;
            Admin sessionAdmin = session["TradeMall_Admin"] as Admin;
            if (sessionAdmin == null) return; // 由 AdminController.OnActionExecuting 负责跳转登录

            Admin current = AdminBll.GetById(sessionAdmin.Id);
            if (current == null)
            {
                session["TradeMall_Admin"] = null;
                filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(
                    new { controller = "Admin", action = "Login" }));
                return;
            }
            session["TradeMall_Admin"] = current;

            string required = AdminPermissions.Required(action);
            if (string.IsNullOrEmpty(required)) required = AdminPermissions.All;
            if (AdminPermissions.Has(current.Permissions, required)) return;

            filterContext.Controller.ViewData["AuditResult"] = "失败";
            filterContext.Controller.ViewData["AuditDetail"] =
                "越权访问被拒绝，需要权限：" + AdminPermissions.Label(required);
            filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(
                new { controller = "Admin", action = "AccessDenied" }));
        }

        public void OnActionExecuted(ActionExecutedContext filterContext)
        {
        }
    }
}
