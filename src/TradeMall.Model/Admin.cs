using System;

namespace TradeMall.Model
{
    /// <summary>
    /// 后台管理员实体
    /// </summary>
    public class Admin
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string DisplayName { get; set; }
        public int? RoleId { get; set; }
        public DateTime? LastLoginOn { get; set; }
        public string LastLoginIp { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedOn { get; set; }
        /// <summary>关联角色信息（只读展示列）</summary>
        public string RoleCode { get; set; }
        public string RoleName { get; set; }
        public string Permissions { get; set; }
    }
}
