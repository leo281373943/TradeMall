using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.Web.Controllers
{
    /// <summary>
    /// 后台运营：商品/分类管理、评价审核、优惠券、Banner、询价、订阅
    /// 与 AdminController 共享登录 Session
    /// </summary>
    public partial class AdminController : Controller
    {
        private readonly TradeMall.DAL.CategoryDAL _categoryDal = new TradeMall.DAL.CategoryDAL();
        private readonly CategoryBLL _categoryBll = new CategoryBLL();
        private readonly ProductBLL _productBll = new ProductBLL();
        private readonly ProductReviewBLL _reviewBll = new ProductReviewBLL();
        private readonly CouponBLL _couponBll = new CouponBLL();
        private readonly SiteContentBLL _contentBll = new SiteContentBLL();

        /*-------------------- 商品管理 --------------------*/
        public ActionResult Products(int page = 1)
        {
            int total;
            ViewData["Products"] = _productBll.GetAllPaged(page, 20, out total);
            ViewData["TotalCount"] = total;
            ViewData["PageIndex"] = page;
            ViewData["Categories"] = _categoryBll.GetAll(false);
            return View();
        }

        public ActionResult EditProduct(int id = 0)
        {
            Product product = id > 0 ? _productBll.GetById(id) : new Product();
            if (id > 0 && product == null) return HttpNotFound();
            ViewData["Categories"] = _categoryBll.GetAll(false);
            List<ProductImage> imgs = id > 0 ? _productBll.GetImages(id) : new List<ProductImage>();
            ViewData["Images"] = imgs;
            List<string> urls = new List<string>();
            foreach (ProductImage im in imgs)
            {
                if (!string.IsNullOrEmpty(im.ImageUrl)) urls.Add(im.ImageUrl);
            }
            ViewData["ImageUrlsText"] = string.Join("\n", urls.ToArray());
            return View(product);
        }

        [HttpPost]
        [ValidateInput(false)]
        public ActionResult EditProduct(Product product, string imageUrls)
        {
            try
            {
                // 富文本内容白名单清洗，防止存储型 XSS
                product.Description = HtmlSanitizer.Clean(product.Description);
                if (product.Id > 0)
                {
                    // 保留已有销量/浏览数，避免编辑覆盖
                    Product old = _productBll.GetById(product.Id);
                    if (old != null)
                    {
                        product.SoldCount = old.SoldCount;
                        product.ViewCount = old.ViewCount;
                    }
                }
                int id = _productBll.Save(product);
                if (imageUrls != null)
                {
                    // 编辑时按预览列表（含移除与排序）重建，避免重复追加
                    _productBll.DeleteImages(id);
                    string[] urls = imageUrls.Split(new char[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                    int order = 1;
                    foreach (string url in urls)
                    {
                        string u = url.Trim();
                        if (!string.IsNullOrEmpty(u))
                        {
                            _productBll.AddImage(id, u, product.Name, order++);
                        }
                    }
                }
                TempData["Message"] = "产品已保存";
                return RedirectToAction("Products");
            }
            catch (Exception ex)
            {
                ViewData["Error"] = ex.Message;
                ViewData["Categories"] = _categoryBll.GetAll(false);
                ViewData["Images"] = product.Id > 0 ? _productBll.GetImages(product.Id) : new List<ProductImage>();
                return View(product);
            }
        }

        [HttpPost]
        public ActionResult DeleteProduct(int id)
        {
            _productBll.Delete(id);
            TempData["Message"] = "产品已删除";
            return RedirectToAction("Products");
        }

        [HttpPost]
        public ActionResult ToggleProduct(int id, bool active)
        {
            Product p = _productBll.GetById(id);
            if (p != null)
            {
                p.IsActive = active;
                _productBll.Save(p);
            }
            TempData["Message"] = active ? "产品已上架" : "产品已下架";
            return RedirectToAction("Products");
        }

        /*-------------------- 分类管理 --------------------*/
        public ActionResult Categories()
        {
            ViewData["Categories"] = _categoryBll.GetAll(false);
            return View();
        }

        [HttpPost]
        public ActionResult SaveCategory(int id, string name, string slug, int parentId, string description, bool isActive)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("分类名称不能为空");
                Category category = id > 0 ? _categoryBll.GetById(id) : new Category();
                if (id > 0 && category == null) throw new ArgumentException("分类不存在");
                category.Name = name.Trim();
                string candidate = string.IsNullOrWhiteSpace(slug)
                    ? TradeMall.Common.StringHelper.ToSlug(name)
                    : slug.Trim().ToLowerInvariant();
                if (!System.Text.RegularExpressions.Regex.IsMatch(candidate, @"^[a-z0-9\-]+$"))
                    throw new ArgumentException("Slug 只能包含小写字母、数字与连字符（用于 SEO 路由）");
                Category duplicate = _categoryDal.GetBySlug(candidate);
                if (duplicate != null && duplicate.Id != category.Id)
                    throw new ArgumentException("该 Slug 已被其它分类使用，请更换");
                category.Slug = candidate;
                category.ParentId = parentId;
                category.Description = description;
                category.IsActive = isActive;
                if (id > 0) _categoryDal.Update(category);
                else _categoryDal.Insert(category);
                TempData["Message"] = "分类已保存";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Categories");
        }

        [HttpPost]
        public ActionResult DeleteCategory(int id)
        {
            try
            {
                _categoryDal.Delete(id);
                TempData["Message"] = "分类已删除";
            }
            catch (SqlException ex)
            {
                TempData["Error"] = ex.Number == 547
                    ? "无法删除：该分类下存在产品或子分类"
                    : "删除失败，请稍后重试";
            }
            catch (Exception)
            {
                TempData["Error"] = "删除失败，请稍后重试";
            }
            return RedirectToAction("Categories");
        }

        /*-------------------- 评价审核 --------------------*/
        public ActionResult Reviews(int page = 1, int status = -1)
        {
            int total;
            ViewData["Reviews"] = _reviewBll.GetPaged(page, 20, out total, status);
            ViewData["TotalCount"] = total;
            ViewData["PageIndex"] = page;
            ViewData["Status"] = status;
            ViewData["VirtualMembers"] = new CustomerBLL().GetVirtuals();
            int productTotal;
            ViewData["Products"] = _productBll.GetAllPaged(1, 500, out productTotal);
            ViewData["Categories"] = _categoryBll.GetAll(false);
            return View();
        }

        [HttpPost]
        public ActionResult ReviewStatus(int id, int status)
        {
            _reviewBll.SetStatus(id, status);
            TempData["Message"] = status == (int)TradeMall.Model.ReviewStatus.Approved ? "评价已通过" : (status == (int)TradeMall.Model.ReviewStatus.Rejected ? "评价已拒绝" : "评价已设为待审");
            return RedirectToAction("Reviews");
        }

        [HttpPost]
        public ActionResult DeleteReview(int id)
        {
            _reviewBll.Delete(id);
            TempData["Message"] = "评价已删除";
            return RedirectToAction("Reviews");
        }

        /*-------------------- 优惠券管理 --------------------*/
        public ActionResult Coupons()
        {
            ViewData["Coupons"] = _couponBll.GetAll();
            return View();
        }

        [HttpPost]
        public ActionResult SaveCoupon(Coupon coupon)
        {
            try
            {
                _couponBll.Save(coupon);
                TempData["Message"] = "优惠券已保存";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Coupons");
        }

        [HttpPost]
        public ActionResult DeleteCoupon(int id)
        {
            _couponBll.Delete(id);
            TempData["Message"] = "优惠券已删除";
            return RedirectToAction("Coupons");
        }

        /*-------------------- Banner 管理 --------------------*/
        public ActionResult Banners()
        {
            ViewData["Banners"] = _contentBll.GetBanners(false);
            return View();
        }

        [HttpPost]
        public ActionResult SaveBanner(Banner banner)
        {
            try
            {
                _contentBll.SaveBanner(banner);
                TempData["Message"] = "轮播广告已保存";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Banners");
        }

        [HttpPost]
        public ActionResult DeleteBanner(int id)
        {
            _contentBll.DeleteBanner(id);
            TempData["Message"] = "轮播广告已删除";
            return RedirectToAction("Banners");
        }

        /*-------------------- 询价与订阅 --------------------*/
        public ActionResult Inquiries(int status = -1)
        {
            ViewData["Inquiries"] = _contentBll.GetInquiries(status);
            ViewData["Status"] = status;
            return View();
        }

        [HttpPost]
        public ActionResult InquiryStatus(int id, int status)
        {
            _contentBll.SetInquiryStatus(id, status);
            TempData["Message"] = "状态已更新";
            return RedirectToAction("Inquiries");
        }

        [HttpPost]
        public ActionResult DeleteInquiry(int id)
        {
            _contentBll.DeleteInquiry(id);
            TempData["Message"] = "留言已删除";
            return RedirectToAction("Inquiries");
        }

        public ActionResult Subscribers()
        {
            ViewData["Subscribers"] = _contentBll.GetSubscribers();
            return View();
        }
    }
}
