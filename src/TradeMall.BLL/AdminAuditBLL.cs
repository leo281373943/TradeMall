using System;
using System.Collections.Generic;
using TradeMall.DAL;
using TradeMall.Model;

namespace TradeMall.BLL
{
    /// <summary>后台审计日志业务逻辑层</summary>
    public class AdminAuditBLL
    {
        private readonly AdminAuditDAL _dal = new AdminAuditDAL();

        public void Write(Admin admin, string module, string action, string method,
            string target, string detail, string ip, string userAgent, string result)
        {
            AdminAuditLog log = new AdminAuditLog();
            log.AdminId = admin != null && admin.Id > 0 ? (int?)admin.Id : null;
            log.AdminUsername = admin != null ? admin.Username : null;
            log.Module = Truncate(module, 50) ?? "系统管理";
            log.Action = Truncate(action, 80) ?? "Unknown";
            log.Method = Truncate(method, 10) ?? "POST";
            log.Target = Truncate(target, 120);
            log.Detail = Truncate(detail, 900);
            log.IpAddress = Truncate(ip, 64);
            log.UserAgent = Truncate(userAgent, 256);
            log.Result = string.IsNullOrEmpty(result) ? "成功" : result;
            log.CreatedOn = DateTime.Now;
            _dal.Insert(log);
        }

        public List<AdminAuditLog> GetPaged(int pageIndex, int pageSize, out int totalCount,
            string module, string result, string keyword, DateTime? from, DateTime? to)
        {
            return _dal.GetPaged(pageIndex, pageSize, out totalCount, module, result, keyword, from, to);
        }

        public List<string> GetModules()
        {
            return _dal.GetModules();
        }

        private static string Truncate(string text, int max)
        {
            if (string.IsNullOrEmpty(text)) return null;
            return text.Length > max ? text.Substring(0, max) : text;
        }
    }
}
