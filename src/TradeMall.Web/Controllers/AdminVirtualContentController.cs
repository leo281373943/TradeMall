using System;
using System.Collections.Generic;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Model;
using TradeMall.Web.Helpers;

namespace TradeMall.Web.Controllers
{
    /// <summary>
    /// 后台信任内容运营：虚拟会员管理、虚拟会员评价发布、产品问答管理与回复
    /// 与 AdminController 共享登录 Session，权限与审计由全局过滤器统一处理
    /// </summary>
    public partial class AdminController : Controller
    {
        private readonly CustomerBLL _customerBll = new CustomerBLL();
        private readonly ProductReviewBLL _publishReviewBll = new ProductReviewBLL();
        private readonly ProductQuestionBLL _questionBll = new ProductQuestionBLL();

        /*-------------------- 虚拟会员 --------------------*/
        [HttpPost]
        public ActionResult AddVirtualMember(string email, string name, string country)
        {
            try
            {
                Customer c = _customerBll.AddVirtual(email, name, country);
                TempData["Message"] = "虚拟会员已添加：" + c.Name + "（" + c.Email + "），可用于发布评价和问答";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Members", new { v = 1 });
        }

        [HttpPost]
        public ActionResult DeleteVirtualMember(int id)
        {
            try
            {
                Customer c = _customerBll.GetById(id);
                if (c == null || !c.IsVirtual) throw new ArgumentException("虚拟会员不存在");
                new TradeMall.DAL.CustomerDAL().DeleteVirtual(id);
                TempData["Message"] = "虚拟会员已删除，其已发布的评价与问答已保留";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Members", new { v = 1 });
        }

        /*-------------------- 发布虚拟会员评价 --------------------*/
        [HttpPost]
        public ActionResult PublishReview(int productId, int customerId, int rating, string title, string content, bool verified)
        {
            try
            {
                string imageError;
                List<string> imageUrls = ImageUploadHelper.SaveReviewImages(Request.Files, "images", out imageError);
                if (imageError != null)
                {
                    TempData["Error"] = "评价图片上传失败：" + imageError;
                }
                else
                {
                    _publishReviewBll.PublishVirtual(productId, customerId, rating, title, content, verified,
                        string.Join(",", imageUrls.ToArray()));
                    TempData["Message"] = "虚拟会员评价已发布，前台立即显示";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Reviews");
        }

        /*-------------------- 产品问答 --------------------*/
        public ActionResult Questions(int page = 1, int status = -1)
        {
            if (page < 1) page = 1;
            int total;
            ViewData["Questions"] = _questionBll.GetPaged(page, 20, out total, status);
            ViewData["TotalCount"] = total;
            ViewData["PageIndex"] = page;
            ViewData["Status"] = status;
            ViewData["VirtualMembers"] = _customerBll.GetVirtuals();
            ViewData["Products"] = GetAdminProductOptions();
            ViewData["Categories"] = new CategoryBLL().GetAll(false);
            return View();
        }

        [HttpPost]
        public ActionResult PublishQuestion(int productId, int customerId, string question, string answer)
        {
            try
            {
                _questionBll.PublishVirtual(productId, customerId, question, answer);
                TempData["Message"] = "虚拟会员产品问答已发布，前台立即显示";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Questions");
        }

        [HttpPost]
        public ActionResult AnswerQuestion(int id, string answer, int status = 1)
        {
            try
            {
                _questionBll.Answer(id, answer, status >= 0 ? status : (int)TradeMall.Model.QuestionStatus.Approved);
                TempData["Message"] = "问答回复已保存" + (status == (int)TradeMall.Model.QuestionStatus.Approved ? "，前台已显示" : "");
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Questions");
        }

        [HttpPost]
        public ActionResult QuestionStatus(int id, int status)
        {
            _questionBll.SetStatus(id, status);
            TempData["Message"] = status == (int)TradeMall.Model.QuestionStatus.Approved ? "问答已通过并前台显示" :
                (status == (int)TradeMall.Model.QuestionStatus.Rejected ? "问答已拒绝" : "问答已设为待审");
            return RedirectToAction("Questions");
        }

        [HttpPost]
        public ActionResult DeleteQuestion(int id)
        {
            _questionBll.Delete(id);
            TempData["Message"] = "问答已删除";
            return RedirectToAction("Questions");
        }

        private List<Product> GetAdminProductOptions()
        {
            int total;
            return new ProductBLL().GetAllPaged(1, 500, out total);
        }
    }
}
