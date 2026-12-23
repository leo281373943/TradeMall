using System.ComponentModel.DataAnnotations;

namespace TradeMall.Web.Models
{
    /// <summary>客户注册表单</summary>
    public class CustomerRegisterViewModel
    {
        [Required(ErrorMessage = "Please enter your full name")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Please enter your email address")]
        [RegularExpression(@"^[\w\-\.]+@([\w-]+\.)+[a-zA-Z]{2,}$", ErrorMessage = "Please enter a valid email address")]
        public string Email { get; set; }

        public string Phone { get; set; }
        public string Country { get; set; }

        [Required(ErrorMessage = "Please enter a login password")]
        [StringLength(20, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
        public string Password { get; set; }

        [Required(ErrorMessage = "Please confirm your password")]
        public string ConfirmPassword { get; set; }
    }

    /// <summary>客户资料修改表单</summary>
    public class CustomerProfileViewModel
    {
        public string Email { get; set; }

        [Required(ErrorMessage = "Please enter your full name")]
        public string Name { get; set; }

        public string Phone { get; set; }
        public string Country { get; set; }
        public string OldPassword { get; set; }
        public string NewPassword { get; set; }
        public string ConfirmNewPassword { get; set; }
    }
}
