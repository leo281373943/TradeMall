using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using TradeMall.Model;

namespace TradeMall.Web.Models
{
    /// <summary>
    /// 结算页表单模型（含基本数据注解校验，MVC 3 原生支持）
    /// 注意：DisplayNameAttribute 在 .NET 2.0+ 均可用，兼容 .NET 3.5 目标框架
    /// 面向海外买家，提示文案统一英文
    /// </summary>
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Please enter the recipient name")]
        [DisplayName("Full Name")]
        public string CustomerName { get; set; }

        [Required(ErrorMessage = "Please enter your email address")]
        [RegularExpression(@"^[\w\-\.]+@([\w-]+\.)+[a-zA-Z]{2,}$", ErrorMessage = "Please enter a valid email address")]
        [DisplayName("Email")]
        public string Email { get; set; }

        [DisplayName("Phone")]
        public string Phone { get; set; }

        [Required(ErrorMessage = "Please enter your country")]
        [DisplayName("Country")]
        public string Country { get; set; }

        [Required(ErrorMessage = "Please enter your shipping address")]
        [DisplayName("Shipping Address")]
        public string Address { get; set; }

        [DisplayName("Order Notes")]
        public string Notes { get; set; }

        public List<CartItem> CartItems { get; set; }
        public decimal TotalAmount { get; set; }

        public CheckoutViewModel()
        {
            CartItems = new List<CartItem>();
        }
    }

    /// <summary>
    /// 西联汇款 MTCN 提交表单
    /// </summary>
    public class MtcnViewModel
    {
        public string OrderNo { get; set; }
        public string Token { get; set; }

        [Required(ErrorMessage = "Please enter the MTCN")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "MTCN must be 10 digits")]
        [DisplayName("MTCN (10 digits)")]
        public string Mtcn { get; set; }

        [Required(ErrorMessage = "Please enter the sender name")]
        [DisplayName("Sender Name")]
        public string SenderName { get; set; }

        [DisplayName("Amount Sent (USD)")]
        public decimal? Amount { get; set; }

        [DisplayName("Sent Date (yyyy-MM-dd)")]
        public string SentDate { get; set; }
    }

    /// <summary>PayPal 支付页视图模型</summary>
    public class PayPalViewModel
    {
        public string OrderNo { get; set; }
        public string Token { get; set; }
        public decimal Amount { get; set; }
    }
}
