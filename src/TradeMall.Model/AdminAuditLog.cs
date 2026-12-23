using System;

namespace TradeMall.Model
{
    /// <summary>
    /// 后台操作审计日志
    /// </summary>
    public class AdminAuditLog
    {
        public int Id { get; set; }
        public int? AdminId { get; set; }
        public string AdminUsername { get; set; }
        public string Module { get; set; }
        public string Action { get; set; }
        public string Method { get; set; }
        public string Target { get; set; }
        public string Detail { get; set; }
        public string IpAddress { get; set; }
        public string UserAgent { get; set; }
        public string Result { get; set; }
        public DateTime CreatedOn { get; set; }
    }
}
