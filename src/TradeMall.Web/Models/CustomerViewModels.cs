using System.ComponentModel.DataAnnotations;

namespace TradeMall.Web.Models
{
    /// <summary>客户注册表单</summary>
    public class CustomerRegisterViewModel
    {
        [Required(ErrorMessage = "请填写姓名")]
        public string Name { get; set; }

        [Required(ErrorMessage = "请填写邮箱")]
        [RegularExpression(@"^[\w\-\.]+@([\w-]+\.)+[a-zA-Z]{2,}$", ErrorMessage = "邮箱格式不正确")]
        public string Email { get; set; }

        public string Phone { get; set; }
        public string Country { get; set; }

        [Required(ErrorMessage = "请填写登录密码")]
        [StringLength(20, MinimumLength = 6, ErrorMessage = "密码至少 6 位")]
        public string Password { get; set; }

        [Required(ErrorMessage = "请再次输入密码")]
        public string ConfirmPassword { get; set; }
    }

    /// <summary>客户资料修改表单</summary>
    public class CustomerProfileViewModel
    {
        public string Email { get; set; }

        [Required(ErrorMessage = "请填写姓名")]
        public string Name { get; set; }

        public string Phone { get; set; }
        public string Country { get; set; }
        public string OldPassword { get; set; }
        public string NewPassword { get; set; }
        public string ConfirmNewPassword { get; set; }
    }
}
