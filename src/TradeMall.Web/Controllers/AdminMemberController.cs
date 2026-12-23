using System;
using System.Collections.Generic;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Model;

namespace TradeMall.Web.Controllers
{
    /// <summary>后台会员管理：会员列表、积分调整、会员等级配置</summary>
    public partial class AdminController : Controller
    {
        private readonly MemberBLL _memberBll = new MemberBLL();

        public ActionResult Members(int page = 1, int v = -1)
        {
            int total;
            List<MemberListItem> members = _memberBll.GetMemberList(page, 20, out total, v);
            ViewData["Members"] = members;
            ViewData["TotalCount"] = total;
            ViewData["PageIndex"] = page;
            ViewData["VirtualFilter"] = v;
            ViewData["Levels"] = _memberBll.GetLevels(false);
            return View();
        }

        [HttpPost]
        public ActionResult AdjustPoints(int customerId, int delta, string remark)
        {
            try
            {
                int balance = _memberBll.AdjustPoints(customerId, delta, remark);
                TempData["Message"] = "积分已调整，当前余额：" + balance + " 分";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Members");
        }

        /// <summary>查看指定会员的积分变动明细</summary>
        public ActionResult MemberPoints(int customerId, int page = 1, int type = 0)
        {
            Customer customer = new TradeMall.DAL.CustomerDAL().GetById(customerId);
            if (customer == null)
            {
                TempData["Error"] = "会员不存在";
                return RedirectToAction("Members");
            }
            if (type < 0 || type > 4) type = 0;
            int total;
            ViewData["Points"] = _memberBll.GetPoints(customerId, page, 20, out total, type);
            ViewData["TotalCount"] = total;
            ViewData["PageIndex"] = page;
            ViewData["TypeFilter"] = type;
            int earned, spent, recordCount;
            _memberBll.GetPointsSummary(customerId, out earned, out spent, out recordCount);
            ViewData["TotalEarned"] = earned;
            ViewData["TotalSpent"] = spent;
            ViewData["RecordCount"] = recordCount;
            ViewData["Customer"] = customer;
            return View();
        }

        public ActionResult MemberLevels()
        {
            ViewData["Levels"] = _memberBll.GetLevels(false);
            return View();
        }

        [HttpPost]
        public ActionResult SaveMemberLevels(FormCollection form)
        {
            try
            {
                foreach (MemberLevel lv in _memberBll.GetLevels(false))
                {
                    string prefix = "lv_" + lv.Id + "_";
                    if (form[prefix + "Name"] == null) continue;
                    MemberLevel item = new MemberLevel();
                    item.Id = lv.Id;
                    item.Name = form[prefix + "Name"];
                    item.MinSpent = ParseDecimal(form[prefix + "MinSpent"], 0);
                    item.DiscountRate = ParseDecimal(form[prefix + "DiscountRate"], 0);
                    item.PointsRate = ParseDecimal(form[prefix + "PointsRate"], 1);
                    item.SortOrder = ParseInt(form[prefix + "SortOrder"], 0);
                    item.Description = form[prefix + "Description"];
                    item.IsActive = form[prefix + "IsActive"] == "true";
                    ValidateLevel(item);
                    _memberBll.SaveLevel(item);
                }
                TempData["Message"] = "会员等级配置已保存";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("MemberLevels");
        }

        [HttpPost]
        public ActionResult SaveMemberLevel(MemberLevel level)
        {
            try
            {
                ValidateLevel(level);
                _memberBll.SaveLevel(level);
                TempData["Message"] = "会员等级已新增";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("MemberLevels");
        }

        private static void ValidateLevel(MemberLevel level)
        {
            if (level == null) throw new ArgumentException("等级数据无效");
            if (string.IsNullOrEmpty(level.Name)) throw new ArgumentException("请填写等级名称");
            if (level.DiscountRate < 0 || level.DiscountRate > 1)
                throw new ArgumentException("折扣比例须在 0 到 1 之间（如 0.05 表示 5%）");
            if (level.PointsRate < 0) throw new ArgumentException("积分倍率不能为负数");
            if (level.MinSpent < 0) throw new ArgumentException("消费门槛不能为负数");
        }

        private static decimal ParseDecimal(string value, decimal fallback)
        {
            decimal result;
            return decimal.TryParse(value, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out result) ? result : fallback;
        }

        private static int ParseInt(string value, int fallback)
        {
            int result;
            return int.TryParse(value, out result) ? result : fallback;
        }
    }
}
