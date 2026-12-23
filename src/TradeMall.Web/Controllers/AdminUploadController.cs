using System;
using System.Collections.Generic;
using System.Web;
using System.Web.Mvc;
using TradeMall.Web.Helpers;

namespace TradeMall.Web.Controllers
{
    /// <summary>
    /// 后台图片上传与素材库（与 AdminController 共享登录 Session 与全局 CSRF 防护）
    /// </summary>
    public partial class AdminController : Controller
    {
        private const int MediaPageSize = 36;

        /// <summary>图片素材库管理页</summary>
        public ActionResult Media(string category = "all", int page = 1, bool picker = false)
        {
            if (page < 1) page = 1;
            if (string.IsNullOrEmpty(category)) category = "all";
            int total;
            List<UploadedImage> uploaded = ImageUploadHelper.ListUploaded(category, page, MediaPageSize, out total);
            List<UploadedImage> builtIn = new List<UploadedImage>();
            if (picker)
            {
                foreach (UploadedImage b in ImageUploadHelper.ListBuiltIn())
                {
                    if (category == "all" || b.Category == category) builtIn.Add(b);
                }
            }
            ViewData["Images"] = uploaded;
            ViewData["BuiltInImages"] = builtIn;
            ViewData["TotalCount"] = total;
            ViewData["PageIndex"] = page;
            ViewData["PageSize"] = MediaPageSize;
            ViewData["Category"] = category;
            return View(picker ? "MediaPicker" : "Media");
        }

        /// <summary>图片选择弹窗页（供上传组件调用）</summary>
        public ActionResult MediaPicker(string category = "all", int page = 1)
        {
            return Media(category, page, true);
        }

        /// <summary>单图上传，返回 JSON</summary>
        [HttpPost]
        public ActionResult Upload(string category, HttpPostedFileBase file)
        {
            string error;
            UploadedImage img = ImageUploadHelper.Save(file, category, out error);
            if (img == null) return Json(new { ok = false, message = error });
            return Json(new
            {
                ok = true,
                url = img.Url,
                thumbUrl = img.ThumbUrl,
                fileName = img.FileName,
                category = img.Category,
                width = img.Width,
                height = img.Height,
                size = img.Size
            });
        }

        /// <summary>多图上传，返回 JSON（逐张校验，部分成功也会返回成功列表与失败原因）</summary>
        [HttpPost]
        public ActionResult UploadMulti(string category)
        {
            List<object> okFiles = new List<object>();
            List<string> errors = new List<string>();
            HttpFileCollectionBase files = Request.Files;
            if (files == null || files.Count == 0)
            {
                return Json(new { ok = false, message = "请选择要上传的图片文件", files = okFiles, errors = errors });
            }
            for (int i = 0; i < files.Count; i++)
            {
                string error;
                HttpPostedFileBase posted = files[i];
                UploadedImage img = ImageUploadHelper.Save(posted, category, out error);
                if (img == null)
                {
                    errors.Add((posted == null || posted.FileName == null ? "未命名文件" : posted.FileName) + "：" + error);
                    continue;
                }
                okFiles.Add(new
                {
                    url = img.Url,
                    thumbUrl = img.ThumbUrl,
                    fileName = img.FileName,
                    category = img.Category,
                    width = img.Width,
                    height = img.Height,
                    size = img.Size
                });
            }
            return Json(new
            {
                ok = okFiles.Count > 0,
                message = errors.Count > 0 ? string.Join("；", errors.ToArray()) : "",
                files = okFiles,
                errors = errors
            });
        }

        /// <summary>删除已上传图片（仅限上传目录内）</summary>
        [HttpPost]
        public ActionResult DeleteImage(string url)
        {
            string error;
            bool ok = ImageUploadHelper.Delete(url, out error);
            return Json(new { ok = ok, message = ok ? "图片已删除" : error });
        }
    }
}
