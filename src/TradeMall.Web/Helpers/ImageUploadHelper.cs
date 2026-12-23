using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Web;

namespace TradeMall.Web.Helpers
{
    /// <summary>上传成功后的图片信息</summary>
    public class UploadedImage
    {
        public string Url { get; set; }
        public string ThumbUrl { get; set; }
        public string FileName { get; set; }
        public string Category { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public long Size { get; set; }
        public DateTime CreatedOn { get; set; }
        public bool IsBuiltIn { get; set; }
    }

    /// <summary>
    /// 后台图片上传核心：扩展名 + 文件头魔数 + GDI+ 解码三重校验，
    /// 随机文件名 + 分类按月分目录 + 缩略图 + 路径穿越防护，兼容 .NET 3.5/4.0。
    /// </summary>
    public static class ImageUploadHelper
    {
        private const long MaxBytes = 5L * 1024 * 1024; // 单图 5MB
        private const int MaxDimension = 8000;          // 防止超大像素解压炸弹
        private const int ThumbMax = 320;

        private static readonly HashSet<string> AllowedExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".gif"
        };

        private static readonly HashSet<string> AllowedCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "products", "banners", "editor", "general", "reviews"
        };

        /// <summary>单条评价最多允许上传的图片数</summary>
        public const int MaxReviewImages = 5;

        public static string UploadRootVirtual
        {
            get { return "~/Content/uploads"; }
        }

        public static string UploadRootPhysical
        {
            get { return HttpContext.Current.Server.MapPath(UploadRootVirtual); }
        }

        public static bool IsValidCategory(string category)
        {
            return !string.IsNullOrEmpty(category) && AllowedCategories.Contains(category);
        }

        /// <summary>保存单张上传图片，失败时返回 null 并通过 error 输出中文原因</summary>
        public static UploadedImage Save(HttpPostedFileBase file, string category, out string error)
        {
            error = null;
            if (file == null || file.ContentLength <= 0)
            {
                error = "请选择要上传的图片文件";
                return null;
            }
            if (file.ContentLength > MaxBytes)
            {
                error = "图片不能超过 5MB";
                return null;
            }
            if (!IsValidCategory(category))
            {
                error = "图片用途分类无效";
                return null;
            }

            string ext = Path.GetExtension(file.FileName ?? "");
            if (!AllowedExt.Contains(ext))
            {
                error = "仅支持 JPG、PNG、GIF 格式图片";
                return null;
            }

            byte[] bytes = new byte[file.ContentLength];
            int read = 0;
            while (read < bytes.Length)
            {
                int n = file.InputStream.Read(bytes, read, bytes.Length - read);
                if (n <= 0) break;
                read += n;
            }
            if (read != bytes.Length)
            {
                error = "读取上传文件失败";
                return null;
            }
            if (!HasValidSignature(bytes, ext))
            {
                error = "文件内容不是有效的图片（扩展名与内容不符）";
                return null;
            }

            int width, height;
            using (MemoryStream ms = new MemoryStream(bytes))
            using (Image img = Image.FromStream(ms, false, true))
            {
                width = img.Width;
                height = img.Height;
            }
            if (width <= 0 || height <= 0 || width > MaxDimension || height > MaxDimension)
            {
                error = "图片尺寸超出允许范围（最大 8000×8000）";
                return null;
            }

            string month = DateTime.Now.ToString("yyyyMM");
            string relDir = "Content/uploads/" + category + "/" + month;
            string dir = HttpContext.Current.Server.MapPath("~/" + relDir);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            string baseName = DateTime.Now.ToString("yyyyMMddHHmmss") + "_" +
                              Guid.NewGuid().ToString("N").Substring(0, 8);
            string fileName = baseName + ext.ToLowerInvariant();
            string thumbName = baseName + "_thumb.jpg";
            string fullPath = Path.Combine(dir, fileName);
            string thumbPath = Path.Combine(dir, thumbName);

            try
            {
                File.WriteAllBytes(fullPath, bytes);
                CreateThumbnail(bytes, thumbPath);
            }
            catch (Exception ex)
            {
                TryDelete(fullPath);
                TryDelete(thumbPath);
                error = "保存图片失败：" + ex.Message;
                return null;
            }

            string url = "/" + relDir + "/" + fileName;
            return new UploadedImage
            {
                Url = url,
                ThumbUrl = "/" + relDir + "/" + thumbName,
                FileName = fileName,
                Category = category,
                Width = width,
                Height = height,
                Size = bytes.Length,
                CreatedOn = DateTime.Now,
                IsBuiltIn = false
            };
        }

        /// <summary>
        /// 保存评价图片（input name="images"，支持单张或多张），逐张走扩展名 + 魔数 + GDI+ 校验；
        /// 任一失败则删除本次已保存的图片并通过 error 返回原因，返回值为站内相对 URL 列表。
        /// </summary>
        public static List<string> SaveReviewImages(HttpFileCollectionBase files, string fieldName, out string error)
        {
            error = null;
            List<string> urls = new List<string>();
            if (files == null) return urls;
            List<HttpPostedFileBase> picked = new List<HttpPostedFileBase>();
            for (int i = 0; i < files.Count; i++)
            {
                string key = files.GetKey(i);
                if (string.Equals(key, fieldName, StringComparison.OrdinalIgnoreCase))
                    picked.Add(files[i]);
            }
            if (picked.Count == 0) return urls;
            if (picked.Count > MaxReviewImages)
            {
                error = "评价图片最多上传 " + MaxReviewImages + " 张";
                return urls;
            }
            for (int i = 0; i < picked.Count; i++)
            {
                HttpPostedFileBase posted = picked[i];
                if (posted == null || posted.ContentLength <= 0) continue; // 忽略浏览器空文件控件
                string imageError;
                UploadedImage img = Save(posted, "reviews", out imageError);
                if (img == null)
                {
                    for (int j = 0; j < urls.Count; j++)
                    {
                        string ignored;
                        Delete(urls[j], out ignored);
                    }
                    urls.Clear();
                    error = imageError;
                    return urls;
                }
                urls.Add(img.Url);
            }
            return urls;
        }

        /// <summary>列出已上传图片（按时间倒序，支持分类与分页）</summary>
        public static List<UploadedImage> ListUploaded(string category, int pageIndex, int pageSize, out int totalCount)
        {
            List<UploadedImage> list = new List<UploadedImage>();
            totalCount = 0;
            string root = UploadRootPhysical;
            if (!Directory.Exists(root)) return list;

            string filterDir = string.IsNullOrEmpty(category) || category == "all"
                ? root
                : Path.Combine(root, category);
            if (!Directory.Exists(filterDir)) return list;

            string[] files = Directory.GetFiles(filterDir, "*.*", SearchOption.AllDirectories);
            List<FileInfo> infos = new List<FileInfo>();
            foreach (string f in files)
            {
                string ext = Path.GetExtension(f);
                if (!AllowedExt.Contains(ext)) continue;
                if (f.EndsWith("_thumb.jpg", StringComparison.OrdinalIgnoreCase)) continue;
                infos.Add(new FileInfo(f));
            }
            infos.Sort(delegate(FileInfo a, FileInfo b) { return b.CreationTimeUtc.CompareTo(a.CreationTimeUtc); });
            totalCount = infos.Count;

            int start = (pageIndex - 1) * pageSize;
            if (start >= totalCount) return list;
            int end = Math.Min(start + pageSize, totalCount);
            for (int i = start; i < end; i++)
            {
                FileInfo fi = infos[i];
                string rel = fi.FullName.Substring(root.Length).Replace('\\', '/').TrimStart('/');
                string[] parts = rel.Split('/');
                string cat = parts.Length > 1 ? parts[0] : "general";
                string url = "/Content/uploads/" + rel;
                string dir = Path.GetDirectoryName(fi.FullName);
                string thumbName = Path.GetFileNameWithoutExtension(fi.Name) + "_thumb.jpg";
                string thumbFull = Path.Combine(dir, thumbName);
                list.Add(new UploadedImage
                {
                    Url = url,
                    ThumbUrl = File.Exists(thumbFull)
                        ? url.Substring(0, url.LastIndexOf('/') + 1) + thumbName
                        : url,
                    FileName = fi.Name,
                    Category = cat,
                    Size = fi.Length,
                    CreatedOn = fi.CreationTime,
                    IsBuiltIn = false
                });
            }
            return list;
        }

        /// <summary>列出内置素材（产品图与轮播图），只读</summary>
        public static List<UploadedImage> ListBuiltIn()
        {
            List<UploadedImage> list = new List<UploadedImage>();
            string[] dirs = new string[] { "Content/images/products", "Content/images/banners" };
            foreach (string d in dirs)
            {
                string physical = HttpContext.Current.Server.MapPath("~/" + d);
                if (!Directory.Exists(physical)) continue;
                string cat = d.IndexOf("banners", StringComparison.OrdinalIgnoreCase) >= 0 ? "banners" : "products";
                foreach (string f in Directory.GetFiles(physical, "*.*", SearchOption.TopDirectoryOnly))
                {
                    if (!AllowedExt.Contains(Path.GetExtension(f))) continue;
                    string name = Path.GetFileName(f);
                    list.Add(new UploadedImage
                    {
                        Url = "/" + d + "/" + name,
                        ThumbUrl = "/" + d + "/" + name,
                        FileName = name,
                        Category = cat,
                        Size = new FileInfo(f).Length,
                        CreatedOn = new FileInfo(f).CreationTime,
                        IsBuiltIn = true
                    });
                }
            }
            return list;
        }

        /// <summary>删除已上传图片及其缩略图；仅允许删除上传目录内的文件</summary>
        public static bool Delete(string url, out string error)
        {
            error = null;
            UploadedImage dummy;
            string physical = ResolveUploadedPhysical(url, out dummy);
            if (physical == null)
            {
                error = "只能删除上传目录内的图片";
                return false;
            }
            if (!TryDelete(physical))
            {
                error = "删除图片失败，请检查文件权限";
                return false;
            }
            string dir = Path.GetDirectoryName(physical);
            string thumb = Path.Combine(dir, Path.GetFileNameWithoutExtension(physical) + "_thumb.jpg");
            TryDelete(thumb);
            return true;
        }

        /// <summary>把以 /Content/uploads/ 开头的 URL 安全解析为物理路径，阻止路径穿越</summary>
        public static string ResolveUploadedPhysical(string url, out UploadedImage info)
        {
            info = null;
            if (string.IsNullOrEmpty(url)) return null;
            string s = url.Trim();
            if (!s.StartsWith("/Content/uploads/", StringComparison.OrdinalIgnoreCase)) return null;
            // 统一分隔符并逐段白名单校验，禁止 .. / 反斜杠 / 冒号 / 空白控制字符
            s = s.Replace('\\', '/');
            if (s.IndexOf("..", StringComparison.Ordinal) >= 0 || s.IndexOf(':') >= 0) return null;
            string[] segs = s.Split('/');
            if (segs.Length < 5) return null; // "", Content, uploads, category, yyyyMM, file
            for (int i = 1; i < segs.Length; i++)
            {
                if (string.IsNullOrEmpty(segs[i]) || segs[i] == ".") return null;
                foreach (char ch in segs[i])
                {
                    if (char.IsControl(ch)) return null;
                }
            }
            if (!AllowedCategories.Contains(segs[3])) return null;
            if (!AllowedExt.Contains(Path.GetExtension(segs[segs.Length - 1]))) return null;

            string root = UploadRootPhysical;
            string full = Path.GetFullPath(HttpContext.Current.Server.MapPath("~" + s));
            if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return null;
            if (!File.Exists(full)) return null;

            info = new UploadedImage
            {
                Url = s,
                FileName = Path.GetFileName(full),
                Category = segs[3],
                Size = new FileInfo(full).Length,
                CreatedOn = new FileInfo(full).CreationTime,
                IsBuiltIn = false
            };
            return full;
        }

        public static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.0") + " KB";
            return (bytes / (1024.0 * 1024.0)).ToString("0.00") + " MB";
        }

        private static bool HasValidSignature(byte[] b, string ext)
        {
            if (b.Length < 12) return false;
            if (ext == ".jpg" || ext == ".jpeg")
                return b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF;
            if (ext == ".png")
                return b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47
                    && b[4] == 0x0D && b[5] == 0x0A && b[6] == 0x1A && b[7] == 0x0A;
            if (ext == ".gif")
                return b[0] == 0x47 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x38
                    && (b[4] == 0x37 || b[4] == 0x39) && b[5] == 0x61;
            return false;
        }

        private static void CreateThumbnail(byte[] bytes, string thumbPath)
        {
            using (MemoryStream ms = new MemoryStream(bytes))
            using (Image src = Image.FromStream(ms, false, true))
            {
                double scale = Math.Min((double)ThumbMax / src.Width, (double)ThumbMax / src.Height);
                if (scale > 1) scale = 1;
                int w = Math.Max(1, (int)Math.Round(src.Width * scale));
                int h = Math.Max(1, (int)Math.Round(src.Height * scale));
                using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb))
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.Clear(Color.White);
                    g.DrawImage(src, 0, 0, w, h);
                    bmp.Save(thumbPath, ImageFormat.Jpeg);
                }
            }
        }

        private static bool TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
                return true;
            }
            catch { return false; }
        }
    }
}
