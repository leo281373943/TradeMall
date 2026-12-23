using System;
using System.Collections.Generic;
using System.Web;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Common;
using TradeMall.Model;
using TradeMall.Web.Models;
using TradeMall.Web.Helpers;

namespace TradeMall.Web.Controllers
{
    /// <summary>
    /// 后台管理：订单管理、西联汇款核验、发货状态更新
    /// </summary>
    public partial class AdminController : Controller
    {
        private const string AdminSessionKey = "TradeMall_Admin";
        private readonly AdminBLL _adminBll = new AdminBLL();
        private readonly AdminAuditBLL _auditBll = new AdminAuditBLL();
        private readonly OrderBLL _orderBll = new OrderBLL();
        private readonly PaymentBLL _paymentBll = new PaymentBLL();
        private readonly DistributorBLL _distributorBll = new DistributorBLL();
        private readonly CommissionBLL _commissionBll = new CommissionBLL();
        private readonly WithdrawalBLL _withdrawalBll = new WithdrawalBLL();

        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            base.OnActionExecuting(filterContext);
            string actionName = filterContext.ActionDescriptor.ActionName;
            if (actionName == "Login" || actionName == "Captcha") return;

            if (Session[AdminSessionKey] == null)
            {
                filterContext.Result = RedirectToAction("Login");
            }
        }

        public ActionResult Login()
        {
            return View();
        }

        /// <summary>图形验证码图片，禁用缓存</summary>
        public ActionResult Captcha()
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.AppendHeader("Pragma", "no-cache");
            byte[] bytes = CaptchaHelper.Create();
            return File(bytes, "image/png");
        }

        [HttpPost]
        public ActionResult Login(string username, string password, string captcha)
        {
            string ip = Request.UserHostAddress ?? string.Empty;
            int locked = LoginGuard.LockedSecondsRemaining("admin", username, ip);
            if (locked > 0)
            {
                ViewData["Error"] = "登录失败次数过多，请 " + Math.Ceiling(locked / 60.0) + " 分钟后再试。";
                return View();
            }
            if (!CaptchaHelper.Validate(captcha))
            {
                LoginGuard.RecordFailure("admin", username, ip);
                ViewData["Error"] = "验证码错误或已过期，请重新输入";
                return View();
            }
            Admin admin;
            if (_adminBll.Login(username, password, out admin))
            {
                LoginGuard.Reset("admin", username, ip);
                _adminBll.UpdateLastLogin(admin.Id, ip);
                Session.Clear(); // 清除旧会话预置数据，防会话固定
                Session[AdminSessionKey] = admin;
                return RedirectToAction("Index");
            }
            LoginGuard.RecordFailure("admin", username, ip);
            ViewData["Error"] = "用户名或密码错误";
            return View();
        }

        public ActionResult Logout()
        {
            Session[AdminSessionKey] = null;
            return RedirectToAction("Login");
        }

        /// <summary>权限不足提示页</summary>
        public ActionResult AccessDenied()
        {
            Admin admin = Session[AdminSessionKey] as Admin;
            ViewData["AdminName"] = admin == null ? "" :
                (!string.IsNullOrEmpty(admin.DisplayName) ? admin.DisplayName : admin.Username);
            ViewData["RoleName"] = admin == null ? "" : (admin.RoleName ?? "未分配角色");
            ViewData["MetaTitle"] = "权限不足 - 管理后台";
            return View();
        }

        public ActionResult ChangePassword()
        {
            ViewData["RuleSummary"] = PasswordPolicy.RuleSummary;
            return View();
        }

        [HttpPost]
        public ActionResult ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            Admin current = Session[AdminSessionKey] as Admin;
            if (current == null) return RedirectToAction("Login");
            string error;
            if (_adminBll.ChangePassword(current.Id, oldPassword, newPassword, confirmPassword, out error))
            {
                Admin refreshed = _adminBll.GetById(current.Id);
                if (refreshed != null) Session[AdminSessionKey] = refreshed;
                ViewData["AuditDetail"] = "修改登录密码";
                TempData["Message"] = "登录密码修改成功，下次登录请使用新密码。";
                return RedirectToAction("ChangePassword");
            }
            ViewData["RuleSummary"] = PasswordPolicy.RuleSummary;
            ViewData["Error"] = error;
            ViewData["AuditDetail"] = "修改登录密码失败：" + error;
            ViewData["AuditResult"] = "失败";
            return View();
        }

        public ActionResult AuditLogs(string module = "", string result = "", string keyword = "",
            string from = "", string to = "", int page = 1)
        {
            if (page < 1) page = 1;
            DateTime? fromDate = null;
            DateTime? toDate = null;
            DateTime parsed;
            if (DateTime.TryParse(from, out parsed)) fromDate = parsed.Date;
            if (DateTime.TryParse(to, out parsed)) toDate = parsed.Date;

            int total;
            List<AdminAuditLog> logs = _auditBll.GetPaged(page, 20, out total, module, result, keyword, fromDate, toDate);
            ViewData["Logs"] = logs;
            ViewData["TotalCount"] = total;
            ViewData["PageIndex"] = page;
            ViewData["Modules"] = _auditBll.GetModules();
            ViewData["Module"] = module;
            ViewData["Result"] = result;
            ViewData["Keyword"] = keyword;
            ViewData["From"] = from;
            ViewData["To"] = to;
            ViewData["MetaTitle"] = "审计日志 - 管理后台";
            return View();
        }

        public ActionResult Index()
        {
            int total;
            List<Order> orders = _orderBll.GetPaged(1, 8, out total);
            int totalOrders;
            decimal totalSales;
            int pendingOrders;
            _orderBll.GetOrderStats(out totalOrders, out totalSales, out pendingOrders);

            int pendingPayments;
            _paymentBll.GetPending(1, 1, out pendingPayments);

            int pendingDistributors, totalDistributors;
            _distributorBll.GetPaged(1, 1, out pendingDistributors, (int)DistributorStatus.Applied);
            _distributorBll.GetPaged(1, 1, out totalDistributors, -1);

            int pendingWithdrawals;
            _withdrawalBll.GetPaged(1, 1, out pendingWithdrawals, (int)WithdrawalStatus.Pending);

            decimal availableCommission, settledCommission;
            int commissionCount;
            _commissionBll.GetStats(out availableCommission, out settledCommission, out commissionCount);

            ViewData["Orders"] = orders;
            ViewData["TotalOrders"] = totalOrders;
            ViewData["TotalSales"] = totalSales;
            ViewData["PendingOrders"] = pendingOrders;
            ViewData["PendingPayments"] = pendingPayments;
            ViewData["PendingDistributors"] = pendingDistributors;
            ViewData["TotalDistributors"] = totalDistributors;
            ViewData["PendingWithdrawals"] = pendingWithdrawals;
            ViewData["AvailableCommission"] = availableCommission;
            ViewData["SettledCommission"] = settledCommission;
            ViewData["CommissionCount"] = commissionCount;
            int pendingReviewsTotal;
            _reviewBll.GetPaged(1, 1, out pendingReviewsTotal, (int)TradeMall.Model.ReviewStatus.Pending);
            ViewData["PendingReviews"] = pendingReviewsTotal;
            ViewData["NewInquiries"] = _contentBll.GetNewInquiryCount();
            int productCount;
            _productBll.GetAllPaged(1, 1, out productCount);
            ViewData["ProductCount"] = productCount;
            return View();
        }

        public ActionResult Orders(int page = 1, int status = -1, string keyword = "")
        {
            if (status < -1 || status > 5) status = -1;
            keyword = (keyword ?? "").Trim();
            int total;
            ViewData["Orders"] = _orderBll.GetPaged(page, 20, out total, status, keyword);
            ViewData["TotalCount"] = total;
            ViewData["PageIndex"] = page;
            ViewData["StatusFilter"] = status;
            ViewData["Keyword"] = keyword;
            return View();
        }

        /// <summary>导出订单对账表（CSV，UTF-8 BOM，Excel 可直接打开）</summary>
        public ActionResult ExportOrders(int status = -1, string keyword = "")
        {
            if (status < -1 || status > 5) status = -1;
            keyword = (keyword ?? "").Trim();
            List<Order> orders = _orderBll.GetForExport(status, keyword);
            System.Text.StringBuilder csv = new System.Text.StringBuilder();
            csv.AppendLine("订单号,客户,邮箱,电话,国家,金额(USD),小计,折扣,运费,支付方式,汇款单号,状态,下单时间,完成时间");
            foreach (Order o in orders)
            {
                csv.AppendLine(string.Join(",", new string[]
                {
                    Csv(o.OrderNo), Csv(o.CustomerName), Csv(o.Email), Csv(o.Phone), Csv(o.Country),
                    o.TotalAmount.ToString("0.00"), o.SubtotalAmount.ToString("0.00"),
                    o.DiscountAmount.ToString("0.00"), o.ShippingFee.ToString("0.00"),
                    Csv(o.PaymentMethodLabel), Csv(o.Mtcn), Csv(o.StatusText),
                    o.CreatedOn.ToString("yyyy-MM-dd HH:mm:ss"),
                    o.CompletedOn.HasValue ? o.CompletedOn.Value.ToString("yyyy-MM-dd HH:mm:ss") : ""
                }));
            }
            byte[] bom = new byte[] { 0xEF, 0xBB, 0xBF };
            byte[] data = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            byte[] file = new byte[bom.Length + data.Length];
            Array.Copy(bom, 0, file, 0, bom.Length);
            Array.Copy(data, 0, file, bom.Length, data.Length);
            Admin admin = Session[AdminSessionKey] as Admin;
            string ip = Request.UserHostAddress ?? "";
            _auditBll.Write(admin, "订单与支付", "ExportOrders", "GET", "",
                "导出订单对账表，状态=" + status + "，关键词=" + keyword + "，共 " + orders.Count + " 笔",
                ip, Request.UserAgent, "成功");
            return File(file, "text/csv", "orders_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv");
        }

        private static string Csv(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            string s = value.Replace("\"", "\"\"");
            // 防 CSV 公式注入：以 = + - @ 或制表符/回车开头的文本前置单引号，避免 Excel 执行公式
            if ("=+-@\t\r".IndexOf(s[0]) >= 0) s = "'" + s;
            if (s.IndexOfAny(new char[] { ',', '"', '\n', '\r' }) >= 0) return "\"" + s + "\"";
            return s;
        }

        /// <summary>
        /// 待核验的西联汇款列表
        /// </summary>
        public ActionResult Payments(int page = 1)
        {
            int total;
            ViewData["Payments"] = _paymentBll.GetPending(page, 20, out total);
            ViewData["VerifiedPayments"] = _paymentBll.GetVerified(10);
            ViewData["TotalCount"] = total;
            ViewData["PageIndex"] = page;
            return View();
        }

        /// <summary>支付设置：PayPal 商户收款邮箱与运行环境（后台可配置，即时生效）</summary>
        public ActionResult PaymentSettings()
        {
            TradeMall.DAL.SettingDAL settings = new TradeMall.DAL.SettingDAL();
            ViewData["PayPalBusiness"] = settings.GetValue("PayPalBusiness", AppConfig.PayPalBusiness);
            ViewData["PayPalMode"] = settings.GetValue("PayPalMode", AppConfig.PayPalMode);
            ViewData["MetaTitle"] = "支付设置 - 管理后台";
            return View();
        }

        [HttpPost]
        public ActionResult PaymentSettings(FormCollection form)
        {
            TradeMall.DAL.SettingDAL settings = new TradeMall.DAL.SettingDAL();
            string business = (form["PayPalBusiness"] ?? string.Empty).Trim();
            string mode = (form["PayPalMode"] ?? string.Empty).Trim().ToLowerInvariant();
            ViewData["PayPalBusiness"] = business;
            ViewData["PayPalMode"] = mode;

            string error = null;
            if (business.Length == 0 || business.Length > 200 ||
                !System.Text.RegularExpressions.Regex.IsMatch(business,
                    @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"))
            {
                error = "请输入有效的 PayPal 商户收款邮箱";
            }
            else if (mode != "sandbox" && mode != "live")
            {
                error = "PayPal 运行环境只能选择沙箱测试（sandbox）或正式收款（live）";
            }
            if (error != null)
            {
                ViewData["Error"] = error;
                ViewData["AuditResult"] = "失败";
                ViewData["AuditDetail"] = "保存支付设置失败：" + error;
                ViewData["MetaTitle"] = "支付设置 - 管理后台";
                return View();
            }

            settings.SetValue("PayPalBusiness", business,
                "PayPal 商户收款邮箱（Business 账户，后台支付设置可修改）");
            settings.SetValue("PayPalMode", mode,
                "PayPal 运行环境：sandbox=沙箱测试，live=正式收款（后台支付设置可修改）");
            ViewData["AuditDetail"] = "保存支付设置：PayPal 商户邮箱=" + business + "，运行环境=" + mode;
            TempData["Message"] = "支付设置已保存，前台 PayPal 收款与异步通知验签将立即按新设置生效。";
            return RedirectToAction("PaymentSettings");
        }

        [HttpPost]
        public ActionResult VerifyPayment(int paymentId, string notes)
        {
            try
            {
                Admin admin = Session[AdminSessionKey] as Admin;
                _paymentBll.Verify(paymentId, notes, admin == null ? "admin" : admin.Username);
                TempData["Message"] = "汇款已核验，订单状态已更新为“已确认收款”";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Payments");
        }

        [HttpPost]
        public ActionResult Ship(int orderId)
        {
            try
            {
                _orderBll.UpdateStatus(orderId, (int)OrderStatus.Shipped);
                TempData["Message"] = "订单已标记为发货";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Orders");
        }

        [HttpPost]
        public ActionResult Complete(int orderId)
        {
            try
            {
                _orderBll.UpdateStatus(orderId, (int)OrderStatus.Completed);
                TempData["Message"] = "订单已完成";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Orders");
        }

        [HttpPost]
        public ActionResult CancelOrder(int orderId)
        {
            try
            {
                _orderBll.UpdateStatus(orderId, (int)OrderStatus.Cancelled);
                TempData["Message"] = "订单已取消，相关佣金已作废";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Orders");
        }

        /*-------------------- 分销商管理 --------------------*/

        public ActionResult Distributors(int page = 1, int status = -1)
        {
            int total;
            ViewData["Distributors"] = _distributorBll.GetPaged(page, 20, out total, status);
            ViewData["TotalCount"] = total;
            ViewData["PageIndex"] = page;
            ViewData["StatusFilter"] = status;
            return View();
        }

        [HttpPost]
        public ActionResult ApproveDistributor(int id)
        {
            _distributorBll.Approve(id, AdminName);
            TempData["Message"] = "分销商已通过审核";
            return RedirectToAction("Distributors");
        }

        [HttpPost]
        public ActionResult RejectDistributor(int id, string note)
        {
            _distributorBll.Reject(id, AdminName, note);
            TempData["Message"] = "分销商申请已拒绝";
            return RedirectToAction("Distributors");
        }

        [HttpPost]
        public ActionResult ToggleDistributor(int id, int status)
        {
            _distributorBll.SetStatus(id, status);
            return RedirectToAction("Distributors");
        }

        /*-------------------- 佣金规则 --------------------*/

        public ActionResult CommissionRules()
        {
            ViewData["Rules"] = _commissionBll.GetAllRules();
            ViewData["Settings"] = _commissionBll.GetSettings();
            return View();
        }

        public ActionResult EditRule(int id = 0)
        {
            CommissionRuleViewModel model = new CommissionRuleViewModel();
            if (id > 0)
            {
                CommissionRule rule = _commissionBll.GetRule(id);
                if (rule == null) return HttpNotFound();
                model.Id = rule.Id;
                model.Name = rule.Name;
                model.Scope = rule.Scope;
                model.TargetId = rule.TargetId;
                model.ProductTargetId = rule.TargetId;
                model.DistributorId = rule.DistributorId;
                model.CommissionType = rule.CommissionType;
                model.CommissionValue = rule.CommissionValue;
                model.MaxCommission = rule.MaxCommission;
                model.Priority = rule.Priority;
                model.IsActive = rule.IsActive;
                model.EffectiveFrom = rule.EffectiveFrom;
                model.EffectiveTo = rule.EffectiveTo;
                model.CreatedOn = rule.CreatedOn;
            }
            FillRuleLists(model);
            return View(model);
        }

        [HttpPost]
        public ActionResult EditRule(CommissionRuleViewModel model)
        {
            if (!ModelState.IsValid)
            {
                FillRuleLists(model);
                return View(model);
            }
            try
            {
                CommissionRule rule = new CommissionRule();
                rule.Id = model.Id;
                rule.Name = model.Name;
                rule.Scope = model.Scope;
                // 根据作用域选取正确的目标 ID，避免编辑时把目标清空或串用分类/产品 ID
                if (model.Scope == (int)CommissionScope.Product) rule.TargetId = model.ProductTargetId;
                else if (model.Scope == (int)CommissionScope.Distributor) rule.TargetId = 0;
                else rule.TargetId = model.TargetId;
                rule.DistributorId = model.Scope == (int)CommissionScope.Distributor ? model.DistributorId : null;
                rule.CommissionType = model.CommissionType;
                rule.CommissionValue = model.CommissionValue;
                rule.MaxCommission = model.MaxCommission;
                rule.Priority = model.Priority;
                rule.IsActive = model.IsActive;
                rule.EffectiveFrom = model.EffectiveFrom;
                rule.EffectiveTo = model.EffectiveTo;
                rule.CreatedOn = model.CreatedOn;
                if (rule.DistributorId.HasValue && rule.DistributorId.Value <= 0) rule.DistributorId = null;
                _commissionBll.SaveRule(rule);
                TempData["Message"] = "佣金规则已保存";
                return RedirectToAction("CommissionRules");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                FillRuleLists(model);
                return View(model);
            }
        }

        [HttpPost]
        public ActionResult DeleteRule(int id)
        {
            _commissionBll.DeleteRule(id);
            return RedirectToAction("CommissionRules");
        }

        /// <summary>多币种汇率配置（仅影响前台展示换算，订单/佣金/西联均以 USD 结算）</summary>
        public ActionResult Currencies()
        {
            TradeMall.DAL.SettingDAL settings = new TradeMall.DAL.SettingDAL();
            Dictionary<string, decimal> rates = new Dictionary<string, decimal>();
            foreach (string code in TradeMall.Web.Helpers.CurrencyHelper.Codes)
            {
                if (code == "USD") continue;
                rates[code] = settings.GetDecimal("CurrencyRate_" + code,
                    code == "EUR" ? 0.92m : (code == "GBP" ? 0.79m : 7.20m));
            }
            ViewData["Rates"] = rates;
            return View();
        }

        [HttpPost]
        public ActionResult Currencies(FormCollection form)
        {
            TradeMall.DAL.SettingDAL settings = new TradeMall.DAL.SettingDAL();
            try
            {
                foreach (string code in TradeMall.Web.Helpers.CurrencyHelper.Codes)
                {
                    if (code == "USD") continue;
                    string raw = form["rate_" + code];
                    decimal rate;
                    if (decimal.TryParse(raw, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out rate)
                        && rate > 0 && rate < 100000)
                    {
                        settings.SetValue("CurrencyRate_" + code,
                            rate.ToString(System.Globalization.CultureInfo.InvariantCulture),
                            "Display exchange rate: 1 USD = " + rate + " " + code);
                    }
                }
                TempData["Message"] = "显示币种与汇率已更新";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Currencies");
        }

        [HttpPost]
        public ActionResult UpdateSetting(string key, string value, string description)
        {
            try
            {
                _commissionBll.UpdateSetting(key, value, description);
                TempData["Message"] = "参数已更新";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("CommissionRules");
        }

        private void FillRuleLists(CommissionRuleViewModel model)
        {
            ProductBLL productBll = new ProductBLL();
            CategoryBLL categoryBll = new CategoryBLL();
            model.Categories = categoryBll.GetAll(true) ?? new List<Category>();
            int total;
            model.Products = productBll.GetByCategory(0, 1, 200, out total) ?? new List<Product>();
            model.Distributors = _distributorBll.GetPaged(1, 200, out total, -1) ?? new List<Distributor>();

            // 若规则当前目标不在列表中（停用/超出分页），补一个占位项，避免保存时被静默清零
            EnsureCategoryOption(model.Categories, model.Scope == (int)CommissionScope.Category ? model.TargetId : 0);
            EnsureProductOption(model.Products, model.Scope == (int)CommissionScope.Product ? model.ProductTargetId : 0);
            EnsureDistributorOption(model.Distributors,
                model.Scope == (int)CommissionScope.Distributor && model.DistributorId.HasValue ? model.DistributorId.Value : 0);
        }

        private static void EnsureCategoryOption(List<Category> list, int targetId)
        {
            if (targetId <= 0) return;
            foreach (Category item in list) if (item.Id == targetId) return;
            Category placeholder = new Category();
            placeholder.Id = targetId;
            placeholder.Name = "分类 #" + targetId + "（已停用或超出列表）";
            list.Insert(0, placeholder);
        }

        private static void EnsureProductOption(List<Product> list, int targetId)
        {
            if (targetId <= 0) return;
            foreach (Product item in list) if (item.Id == targetId) return;
            Product placeholder = new Product();
            placeholder.Id = targetId;
            placeholder.Name = "产品 #" + targetId + "（已停用或超出列表）";
            list.Insert(0, placeholder);
        }

        private static void EnsureDistributorOption(List<Distributor> list, int targetId)
        {
            if (targetId <= 0) return;
            foreach (Distributor item in list) if (item.Id == targetId) return;
            Distributor placeholder = new Distributor();
            placeholder.Id = targetId;
            placeholder.Code = "分销商 #" + targetId + "（超出列表）";
            list.Insert(0, placeholder);
        }

        /*-------------------- 佣金与提现 --------------------*/

        public ActionResult Commissions(int page = 1, int status = -1)
        {
            int total;
            ViewData["Commissions"] = _commissionBll.GetPaged(page, 20, out total, status);
            ViewData["TotalCount"] = total;
            ViewData["PageIndex"] = page;
            ViewData["StatusFilter"] = status;
            return View();
        }

        [HttpPost]
        public ActionResult VoidCommission(int id, string reason)
        {
            CommissionRecord record = _commissionBll.GetById(id);
            if (record != null && record.Status != (int)CommissionStatus.Settled
                && record.Status != (int)CommissionStatus.Void)
            {
                _commissionBll.VoidForOrder(record.OrderId, reason);
                TempData["Message"] = "佣金已作废";
            }
            return RedirectToAction("Commissions");
        }

        public ActionResult Withdrawals(int page = 1, int status = -1)
        {
            int total;
            ViewData["Withdrawals"] = _withdrawalBll.GetPaged(page, 20, out total, status);
            ViewData["TotalCount"] = total;
            ViewData["PageIndex"] = page;
            ViewData["StatusFilter"] = status;
            return View();
        }

        [HttpPost]
        public ActionResult ReviewWithdrawal(int id, bool approve, string remark)
        {
            try
            {
                bool ok = approve ? _withdrawalBll.Approve(id, AdminName, remark)
                                  : _withdrawalBll.Reject(id, AdminName, remark);
                TempData[ok ? "Message" : "Error"] = ok
                    ? (approve ? "审核通过，请通过 PayPal 线下打款至分销商账号后点击「已打款」" : "提现申请已拒绝")
                    : "申请状态已变化，请刷新后重试";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Withdrawals");
        }

        [HttpPost]
        public ActionResult MarkWithdrawalPaid(int id, string remark)
        {
            try
            {
                bool ok = _withdrawalBll.MarkPaid(id, AdminName, remark);
                TempData[ok ? "Message" : "Error"] = ok
                    ? "已确认打款，申请单已自动转为「已完成」"
                    : "仅「审核通过·待打款」的申请可确认打款，请刷新后重试";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Withdrawals");
        }

        private string AdminName
        {
            get
            {
                Admin admin = Session[AdminSessionKey] as Admin;
                return admin == null ? "admin" : admin.Username;
            }
        }
    }
}
