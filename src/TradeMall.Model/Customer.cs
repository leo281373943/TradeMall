using System;

namespace TradeMall.Model
{
    /// <summary>
    /// 客户实体：注册客户可被审核成为分销商，也可作为被推荐人绑定推荐关系
    /// </summary>
    [Serializable]
    public class Customer
    {
        public int Id { get; set; }
        public string Email { get; set; }
        public string Name { get; set; }
        public string Phone { get; set; }
        public string Country { get; set; }
        public string PasswordHash { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime? LastOrderOn { get; set; }

        /// <summary>会员等级 Id（对应 MemberLevels）</summary>
        public int LevelId { get; set; }
        /// <summary>当前可用积分</summary>
        public int PointsBalance { get; set; }
        /// <summary>累计有效消费额（美元）</summary>
        public decimal TotalSpent { get; set; }
    }
}
