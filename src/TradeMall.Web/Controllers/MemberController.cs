using System;
using System.Collections.Generic;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Model;

namespace TradeMall.Web.Controllers
{
    /// <summary>前台会员中心：等级权益、成长进度、积分明细与兑换、收货地址簿</summary>
    public class MemberController : BaseController
    {
        private readonly MemberBLL _memberBll = new MemberBLL();
        private readonly OrderBLL _orderBll = new OrderBLL();

        private ActionResult RequireLogin(string action)
        {
            if (CurrentCustomer == null)
                return RedirectToAction("Login", "Customer", new { returnUrl = "/Member/" + action });
            return null;
        }

        public ActionResult Index()
        {
            ActionResult gate = RequireLogin("Index");
            if (gate != null) return gate;
            Customer customer = CurrentCustomer;
            MemberLevel level = _memberBll.GetCurrentLevel(customer);
            MemberLevel nextLevel = _memberBll.GetNextLevel(customer);

            ViewData["Customer"] = customer;
            ViewData["Level"] = level;
            ViewData["NextLevel"] = nextLevel;
            ViewData["Levels"] = _memberBll.GetLevels(true);
            ViewData["Orders"] = _orderBll.GetByCustomer(customer.Id, customer.Email);
            ViewData["Addresses"] = _memberBll.GetAddresses(customer.Id);
            int pointsTotal;
            ViewData["Points"] = _memberBll.GetPoints(customer.Id, 1, 6, out pointsTotal);
            ViewData["PointsTotal"] = pointsTotal;
            SetSeo("Member Center", "Your membership level, points and benefits", "member,points,rewards", "/Member/Index");
            SetBreadcrumb("Home", "Member Center");
            return View();
        }

        public ActionResult Points(int page = 1, int type = 0)
        {
            ActionResult gate = RequireLogin("Points");
            if (gate != null) return gate;
            Customer customer = CurrentCustomer;
            if (type < 0 || type > 4) type = 0;
            int total;
            ViewData["Points"] = _memberBll.GetPoints(customer.Id, page, 20, out total, type);
            ViewData["TotalCount"] = total;
            ViewData["PageIndex"] = page;
            ViewData["TypeFilter"] = type;
            int earned, spent, recordCount;
            _memberBll.GetPointsSummary(customer.Id, out earned, out spent, out recordCount);
            ViewData["TotalEarned"] = earned;
            ViewData["TotalSpent"] = spent;
            ViewData["RecordCount"] = recordCount;
            ViewData["Level"] = _memberBll.GetCurrentLevel(customer);
            SetSeo("Points History", "View your membership points activity", "points,rewards,history", "/Member/Points");
            SetBreadcrumb("Home", "Member Center", "Points");
            return View();
        }

        public ActionResult Redeem()
        {
            ActionResult gate = RequireLogin("Redeem");
            if (gate != null) return gate;
            ViewData["Customer"] = CurrentCustomer;
            ViewData["Level"] = _memberBll.GetCurrentLevel(CurrentCustomer);
            ViewData["RedeemCost"] = new TradeMall.DAL.SettingDAL().GetInt("PointsRedeemCost", 500);
            SetSeo("Redeem Points", "Redeem points for a coupon", "redeem,points,coupon", "/Member/Redeem");
            SetBreadcrumb("Home", "Member Center", "Redeem Points");
            return View();
        }

        [HttpPost]
        public ActionResult Redeem(string confirm)
        {
            ActionResult gate = RequireLogin("Redeem");
            if (gate != null) return gate;
            try
            {
                string code = _memberBll.RedeemCoupon(CurrentCustomer.Id, CurrentCustomer);
                TempData["Message"] = "Redeemed successfully! Your coupon code is " + code + " ($5 off orders over $30, valid 90 days).";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ViewData["Error"] = ex.Message;
                ViewData["Customer"] = CurrentCustomer;
                ViewData["Level"] = _memberBll.GetCurrentLevel(CurrentCustomer);
                ViewData["RedeemCost"] = new TradeMall.DAL.SettingDAL().GetInt("PointsRedeemCost", 500);
                return View();
            }
        }

        public ActionResult Addresses(int edit = 0)
        {
            ActionResult gate = RequireLogin("Addresses");
            if (gate != null) return gate;
            Customer customer = CurrentCustomer;
            ViewData["Addresses"] = _memberBll.GetAddresses(customer.Id);
            ViewData["Editing"] = edit > 0 ? _memberBll.GetAddress(edit, customer.Id) : null;
            SetSeo("Shipping Addresses", "Manage your shipping addresses", "address,shipping", "/Member/Addresses");
            SetBreadcrumb("Home", "Member Center", "Addresses");
            return View();
        }

        [HttpPost]
        public ActionResult SaveAddress(CustomerAddress model)
        {
            ActionResult gate = RequireLogin("Addresses");
            if (gate != null) return gate;
            try
            {
                model.CustomerId = CurrentCustomer.Id;
                _memberBll.SaveAddress(model);
                TempData["Message"] = "Address saved.";
                return RedirectToAction("Addresses");
            }
            catch (Exception ex)
            {
                ViewData["Error"] = ex.Message;
                ViewData["Addresses"] = _memberBll.GetAddresses(CurrentCustomer.Id);
                ViewData["Editing"] = model;
                return View("Addresses");
            }
        }

        [HttpPost]
        public ActionResult DeleteAddress(int id)
        {
            ActionResult gate = RequireLogin("Addresses");
            if (gate != null) return gate;
            _memberBll.DeleteAddress(id, CurrentCustomer.Id);
            TempData["Message"] = "Address deleted.";
            return RedirectToAction("Addresses");
        }

        [HttpPost]
        public ActionResult SetDefaultAddress(int id)
        {
            ActionResult gate = RequireLogin("Addresses");
            if (gate != null) return gate;
            _memberBll.SetDefaultAddress(id, CurrentCustomer.Id);
            TempData["Message"] = "Default address updated.";
            return RedirectToAction("Addresses");
        }
    }
}
