using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using TradeMall.Model;

namespace TradeMall.Web.Models
{
    /// <summary>分销商申请表单</summary>
    public class DistributorApplyViewModel
    {
        [Required(ErrorMessage = "Please enter your full name")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Please enter your email")]
        [RegularExpression(@"^[\w\-\.]+@([\w-]+\.)+[a-zA-Z]{2,}$", ErrorMessage = "Please enter a valid email address")]
        public string Email { get; set; }

        public string Phone { get; set; }
        public string Country { get; set; }

        [Required(ErrorMessage = "Please enter a login password")]
        [StringLength(20, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
        public string Password { get; set; }

        public string Note { get; set; }
    }

    /// <summary>佣金提现表单</summary>
    public class WithdrawViewModel
    {
        [Required(ErrorMessage = "请填写提现金额")]
        [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "提现金额必须大于 0")]
        public decimal Amount { get; set; }

        public string PaymentMethod { get; set; }

        [Required(ErrorMessage = "请填写收款账号/姓名")]
        public string PaymentAccount { get; set; }

        public string Remark { get; set; }
        public decimal Available { get; set; }
        public decimal MinAmount { get; set; }
    }

    /// <summary>佣金规则编辑表单</summary>
    public class CommissionRuleViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int Scope { get; set; }

        /// <summary>分类/产品目标 ID（Scope=分类或产品时使用）</summary>
        public int TargetId { get; set; }

        /// <summary>产品作用域目标 ID（独立于分类下拉，避免依赖脚本同步）</summary>
        public int ProductTargetId { get; set; }

        /// <summary>分销商专属作用域的目标分销商 ID</summary>
        public int? DistributorId { get; set; }

        public int CommissionType { get; set; }
        public decimal CommissionValue { get; set; }
        public decimal? MaxCommission { get; set; }
        public int Priority { get; set; }
        public bool IsActive { get; set; }
        public DateTime? EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public DateTime CreatedOn { get; set; }
        public List<Category> Categories { get; set; }
        public List<Product> Products { get; set; }
        public List<Distributor> Distributors { get; set; }

        public CommissionRuleViewModel()
        {
            Categories = new List<Category>();
            Products = new List<Product>();
            Distributors = new List<Distributor>();
            IsActive = true;
            CommissionType = (int)TradeMall.Model.CommissionType.Percentage;
        }
    }
}
