using System;

namespace TradeMall.Model
{
    /// <summary>
    /// 后台管理员角色（RBAC）
    /// </summary>
    public class AdminRole
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }
        /// <summary>权限码逗号列表；* 表示全部权限</summary>
        public string Permissions { get; set; }
        /// <summary>系统内置角色：不可删除、不可改代码</summary>
        public bool IsSystem { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedOn { get; set; }
        /// <summary>该角色下的管理员数量（查询统计列）</summary>
        public int AdminCount { get; set; }
    }
}
