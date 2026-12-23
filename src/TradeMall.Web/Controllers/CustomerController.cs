using System;
using System.Collections.Generic;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Common;
using TradeMall.Model;
using TradeMall.Web.Models;

namespace TradeMall.Web.Controllers
{
    /// <summary>
    /// 客户账户中心：注册、登录、个人资料、我的订单。
    /// 与分销商体系打通：客户可查看自己的订单并申请成为分销商。
    /// </summary>
    public class CustomerController : BaseController
    {
        private readonly CustomerBLL _customerBll = new CustomerBLL();
        private readonly OrderBLL _orderBll = new OrderBLL();
        private readonly DistributorBLL _distributorBll = new DistributorBLL();

        public ActionResult Index()
        {
            Customer customer = CurrentCustomer;
            if (customer == null) return RedirectToAction("Login", new { returnUrl = "/Customer/Index" });

            ViewData["Customer"] = customer;
            ViewData["MemberLevel"] = new MemberBLL().GetCurrentLevel(customer);
            ViewData["Distributor"] = _distributorBll.GetByCustomerId(customer.Id);
            ViewData["Orders"] = _orderBll.GetByCustomer(customer.Id, customer.Email);
            SetSeo("My Account", "Manage your profile and orders", "my account,orders", "/Customer/Index");
            SetBreadcrumb("Home", "My Account");
            return View();
        }

        public ActionResult Login(string returnUrl)
        {
            if (CurrentCustomer != null) return RedirectToAction("Index");
            ViewData["ReturnUrl"] = returnUrl;
            SetSeo("Sign In", "Sign in to your TradeMall account", "sign in,login", "/Customer/Login");
            SetBreadcrumb("Home", "Sign In");
            return View();
        }

        [HttpPost]
        public ActionResult Login(string email, string password, string returnUrl)
        {
            string ip = Request.UserHostAddress ?? string.Empty;
            int locked = LoginGuard.LockedSecondsRemaining("customer", email, ip);
            if (locked > 0)
            {
                ViewData["Error"] = "Too many failed attempts. Please try again in " + Math.Ceiling(locked / 60.0) + " minute(s).";
                ViewData["ReturnUrl"] = returnUrl;
                return View();
            }
            Customer customer = _customerBll.GetByEmail(email);
            if (customer == null || !_customerBll.VerifyPassword(customer, password))
            {
                LoginGuard.RecordFailure("customer", email, ip);
                ViewData["Error"] = "Invalid email or password. Please try again.";
                ViewData["ReturnUrl"] = returnUrl;
                return View();
            }
            if (!customer.IsActive)
            {
                ViewData["Error"] = "This account has been deactivated. Please contact support.";
                ViewData["ReturnUrl"] = returnUrl;
                return View();
            }
            LoginGuard.Reset("customer", email, ip);
            RenewSessionAfterLogin(); // 重建会话标识，防会话固定
            Session[CustomerSessionKey] = customer.Id;
            new WishlistBLL().MergeSessionToCustomer(WishlistSessionId, customer.Id);
            if (!string.IsNullOrEmpty(returnUrl) && returnUrl.StartsWith("/") && !returnUrl.StartsWith("//"))
                return Redirect(returnUrl);
            return RedirectToAction("Index");
        }

        public ActionResult Register()
        {
            if (CurrentCustomer != null) return RedirectToAction("Index");
            SetSeo("Create Account", "Register a TradeMall account to track orders and earn commissions",
                "register,sign up,distributor", "/Customer/Register");
            SetBreadcrumb("Home", "Create Account");
            return View(new CustomerRegisterViewModel());
        }

        [HttpPost]
        public ActionResult Register(CustomerRegisterViewModel model)
        {
            // 校验失败时保留已输入的密码，避免用户重新填写（仅失败回显，成功即跳转）
            ViewData["KeepPassword"] = true;
            // 密码非空时先做复杂性校验，确保与其他字段错误一并展示，不必反复提交
            if (!string.IsNullOrEmpty(model.Password))
            {
                string policyError;
                if (!PasswordPolicy.ValidateEn(model.Password, model.Email, out policyError))
                    ModelState.AddModelError("Password", policyError);
            }
            if (!ModelState.IsValid) return View(model);
            if (model.Password != model.ConfirmPassword)
            {
                ModelState.AddModelError("ConfirmPassword", "The two passwords do not match.");
                return View(model);
            }
            try
            {
                Customer customer = _customerBll.Register(model.Email, model.Name, model.Phone,
                    model.Country, model.Password);
                RenewSessionAfterLogin(); // 重建会话标识，防会话固定
                Session[CustomerSessionKey] = customer.Id;
                new WishlistBLL().MergeSessionToCustomer(WishlistSessionId, customer.Id);
                TempData["Message"] = "Registration successful. Welcome to TradeMall!";
                return RedirectToAction("Index");
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("Email", ex.Message);
                return View(model);
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        public ActionResult Logout()
        {
            Session[CustomerSessionKey] = null;
            TempData["Message"] = "You have signed out securely.";
            return RedirectToAction("Index", "Home");
        }

        public ActionResult Orders()
        {
            Customer customer = CurrentCustomer;
            if (customer == null) return RedirectToAction("Login", new { returnUrl = "/Customer/Orders" });
            ViewData["Customer"] = customer;
            ViewData["Orders"] = _orderBll.GetByCustomer(customer.Id, customer.Email);
            SetSeo("My Orders", "View your order history", "my orders", "/Customer/Orders");
            SetBreadcrumb("Home", "My Account", "My Orders");
            return View();
        }

        public ActionResult Profile()
        {
            Customer customer = CurrentCustomer;
            if (customer == null) return RedirectToAction("Login", new { returnUrl = "/Customer/Profile" });
            CustomerProfileViewModel model = new CustomerProfileViewModel();
            model.Email = customer.Email;
            model.Name = customer.Name;
            model.Phone = customer.Phone;
            model.Country = customer.Country;
            SetBreadcrumb("Home", "My Account", "Profile");
            return View(model);
        }

        [HttpPost]
        public ActionResult Profile(CustomerProfileViewModel model)
        {
            Customer customer = CurrentCustomer;
            if (customer == null) return RedirectToAction("Login", new { returnUrl = "/Customer/Profile" });
            model.Email = customer.Email;
            ViewData["KeepPassword"] = true;
            if (!string.IsNullOrEmpty(model.NewPassword))
            {
                string policyError;
                if (!PasswordPolicy.ValidateEn(model.NewPassword, customer.Email, out policyError))
                    ModelState.AddModelError("NewPassword", policyError);
                if (model.NewPassword != model.ConfirmNewPassword)
                    ModelState.AddModelError("ConfirmNewPassword", "The two new passwords do not match.");
            }
            if (!ModelState.IsValid) return View(model);
            try
            {
                _customerBll.UpdateProfile(customer.Id, model.Name, model.Phone, model.Country);
                if (!string.IsNullOrEmpty(model.NewPassword))
                {
                    _customerBll.ChangePassword(customer.Id, model.OldPassword, model.NewPassword);
                }
                TempData["Message"] = "Your profile has been updated.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }
    }
}
