using System;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Common;
using TradeMall.DAL;
using TradeMall.Model;
using TradeMall.Web.Models;

namespace TradeMall.Web.Controllers
{
    /// <summary>
    /// 分销商中心：注册推广码、查看推荐客户与佣金、申请提现
    /// </summary>
    public class DistributorController : BaseController
    {
        private const string SessionKey = "TradeMall_DistributorId";
        private readonly DistributorBLL _bll = new DistributorBLL();
        private readonly CustomerBLL _customerBll = new CustomerBLL();
        private readonly CommissionBLL _commissionBll = new CommissionBLL();
        private readonly WithdrawalBLL _withdrawalBll = new WithdrawalBLL();

        private Distributor CurrentDistributor
        {
            get
            {
                if (Session[SessionKey] == null) return null;
                int id;
                if (!int.TryParse(Session[SessionKey].ToString(), out id)) return null;
                Distributor distributor = _bll.GetById(id);
                return distributor != null && distributor.Status == (int)DistributorStatus.Approved
                    ? distributor : null;
            }
        }

        /// <summary>推广链接入口：/ref/CODE -> 记录来源并跳转首页</summary>
        public ActionResult Refer(string code)
        {
            Distributor distributor = _bll.GetByCode(code);
            if (distributor == null)
            {
                ViewData["Error"] = "Invalid referral code or the distributor has not been approved.";
                return View("Apply", new DistributorApplyViewModel());
            }
            Session[RefCodeSessionKey] = distributor.Code;
            ViewData["Referrer"] = distributor;
            return RedirectToAction("Index", "Home");
        }

        /// <summary>分销商重点宣传页：佣金等级、收益示例、加盟流程与 FAQ</summary>
        public ActionResult Program()
        {
            ViewData["Levels"] = _bll.GetLevels();
            ViewData["MinWithdraw"] = _bll.GetMinWithdrawAmount();
            ViewData["ReferralCookieDays"] = new SettingDAL().GetInt("ReferralCookieDays", 30);
            ViewData["CommissionHoldDays"] = new SettingDAL().GetInt("CommissionHoldDays", 10);
            SetSeo("Affiliate Program - Earn 5% to 10% Commission",
                "Join the TradeMall affiliate program. Share your referral link and earn 5%-10% commission on every completed order, paid via PayPal or Western Union.",
                "affiliate program,distributor,referral commission,earn commission", "/Distributor/Program");
            SetBreadcrumb("Home", "Affiliate Program");
            return View();
        }

        public ActionResult Apply()
        {
            if (CurrentDistributor != null) return RedirectToAction("Index");
            DistributorApplyViewModel model = new DistributorApplyViewModel();
            Customer customer = CurrentCustomer;
            if (customer != null)
            {
                model.Name = customer.Name;
                model.Email = customer.Email;
                model.Phone = customer.Phone;
                model.Country = customer.Country;
            }
            SetSeo("Become a Distributor", "Apply to become a distributor and earn commissions by referring customers", "distributor,commission", "/Distributor/Apply");
            SetBreadcrumb("Home", "Become a Distributor");
            return View(model);
        }

        [HttpPost]
        public ActionResult Apply(DistributorApplyViewModel model)
        {
            Customer loggedIn = CurrentCustomer;
            if (loggedIn != null && string.Equals(loggedIn.Email, model.Email, StringComparison.OrdinalIgnoreCase))
            {
                ModelState.Remove("Password");
            }
            ViewData["KeepPassword"] = true;
            if (!ModelState.IsValid) return View(model);
            try
            {
                // 已登录客户直接复用身份；未登录时邮箱已存在必须校验密码，避免冒用
                Customer existing = _customerBll.GetByEmail(model.Email);
                Customer customer;
                if (loggedIn != null && string.Equals(loggedIn.Email, model.Email, StringComparison.OrdinalIgnoreCase))
                {
                    customer = loggedIn;
                }
                else if (existing != null)
                {
                    if (!_customerBll.VerifyPassword(existing, model.Password))
                        throw new ArgumentException("This email is already registered. Please enter the correct login password to apply.");
                    customer = existing;
                }
                else
                {
                    customer = _customerBll.Register(model.Email, model.Name, model.Phone, model.Country, model.Password);
                }
                string code = _bll.Apply(customer.Id, model.Note);
                ViewData["AppliedCode"] = code;
                SetSeo("Application Submitted", "Your distributor application has been submitted and is pending review", "distributor", "/Distributor/Apply");
                return View("Applied");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        /// <summary>分销商用注册邮箱登录分销中心</summary>
        public ActionResult Login()
        {
            if (CurrentDistributor != null) return RedirectToAction("Index");
            SetSeo("Distributor Sign In", "Sign in to your distributor center", "distributor,sign in", "/Distributor/Login");
            return View();
        }

        [HttpPost]
        public ActionResult Login(string email, string password)
        {
            string ip = Request.UserHostAddress ?? string.Empty;
            int locked = LoginGuard.LockedSecondsRemaining("distributor", email, ip);
            if (locked > 0)
            {
                ViewData["Error"] = "Too many failed attempts. Please try again in " + Math.Ceiling(locked / 60.0) + " minute(s).";
                return View();
            }
            Customer customer = _customerBll.GetByEmail(email);
            if (customer == null || !_customerBll.VerifyPassword(customer, password))
            {
                LoginGuard.RecordFailure("distributor", email, ip);
                ViewData["Error"] = "Invalid email or password.";
                return View();
            }
            LoginGuard.Reset("distributor", email, ip);
            Distributor distributor = _bll.GetByCustomerId(customer.Id);
            if (distributor == null)
            {
                ViewData["Error"] = "This email has not applied to become a distributor.";
                return View();
            }
            if (distributor.Status != (int)DistributorStatus.Approved)
            {
                ViewData["Error"] = "Your distributor account is not approved yet. Status: " + distributor.StatusText;
                return View();
            }
            RenewSessionAfterLogin(); // 重建会话标识，防会话固定
            Session[SessionKey] = distributor.Id;
            return RedirectToAction("Index");
        }

        public ActionResult Logout()
        {
            Session[SessionKey] = null;
            return RedirectToAction("Login");
        }

        /// <summary>分销中心首页：推广链接与业绩概览</summary>
        public ActionResult Index()
        {
            Distributor distributor = CurrentDistributor;
            if (distributor == null) return RedirectToAction("Login");

            ViewData["Distributor"] = distributor;
            ViewData["Referrals"] = new ReferralDAL().GetByDistributor(distributor.Id);
            ViewData["Commissions"] = _commissionBll.GetByDistributor(distributor.Id);
            ViewData["WithdrawalRequests"] = _withdrawalBll.GetByDistributor(distributor.Id);
            SetSeo("Distributor Center", "My referral link and commissions", "distributor center", "/Distributor/Index");
            SetBreadcrumb("Home", "Distributor Center");
            return View();
        }

        public ActionResult Commissions()
        {
            Distributor distributor = CurrentDistributor;
            if (distributor == null) return RedirectToAction("Login");
            ViewData["Distributor"] = distributor;
            ViewData["Commissions"] = _commissionBll.GetByDistributor(distributor.Id);
            ViewData["CommissionHoldDays"] = new SettingDAL().GetInt("CommissionHoldDays", 10);
            SetBreadcrumb("Home", "Distributor Center", "My Commissions");
            return View();
        }

        private void FillWithdrawViewData(Distributor distributor)
        {
            ViewData["Distributor"] = distributor;
            ViewData["Withdrawals"] = _withdrawalBll.GetByDistributor(distributor.Id);
            ViewData["FixedAmount"] = _withdrawalBll.FixedAmount;
            ViewData["MonthlyLimit"] = _withdrawalBll.MonthlyLimit;
            ViewData["CurrentMonthCount"] = _withdrawalBll.CountInCurrentMonth(distributor.Id);
            ViewData["HoldDays"] = new SettingDAL().GetInt("CommissionHoldDays", 10);
        }

        [HttpGet]
        public ActionResult Withdraw()
        {
            Distributor distributor = CurrentDistributor;
            if (distributor == null) return RedirectToAction("Login");
            WithdrawViewModel model = new WithdrawViewModel();
            model.Available = distributor.WithdrawableCommission;
            model.Unavailable = distributor.UnavailableCommission;
            model.MinAmount = _withdrawalBll.FixedAmount;
            model.Amount = _withdrawalBll.FixedAmount;
            model.PaymentMethod = "PayPal";
            model.PaymentAccount = distributor.PayPalAccount;
            FillWithdrawViewData(distributor);
            SetBreadcrumb("Home", "Distributor Center", "Withdraw");
            return View(model);
        }

        [HttpPost]
        [ActionName("Withdraw")]
        public ActionResult WithdrawSubmit(WithdrawViewModel model)
        {
            Distributor distributor = CurrentDistributor;
            if (distributor == null) return RedirectToAction("Login");
            FillWithdrawViewData(distributor);
            if (!ModelState.IsValid)
            {
                model.Available = distributor.WithdrawableCommission;
                model.Unavailable = distributor.UnavailableCommission;
                model.MinAmount = _withdrawalBll.FixedAmount;
                return View("Withdraw", model);
            }
            try
            {
                _withdrawalBll.Submit(distributor.Id, model.Remark);
                TempData["Message"] = "Withdrawal request submitted. Pending admin review.";
                return RedirectToAction("Withdraw");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                model.Available = distributor.WithdrawableCommission;
                model.Unavailable = distributor.UnavailableCommission;
                model.MinAmount = _withdrawalBll.FixedAmount;
                return View("Withdraw", model);
            }
        }

        /// <summary>设置/修改收款 PayPal 账号</summary>
        [HttpPost]
        public ActionResult SetPayPalAccount(string paypalAccount)
        {
            Distributor distributor = CurrentDistributor;
            if (distributor == null) return RedirectToAction("Login");
            try
            {
                _withdrawalBll.SetPayPalAccount(distributor.Id, paypalAccount);
                TempData["Message"] = "PayPal payout account saved.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Withdraw");
        }
    }
}
