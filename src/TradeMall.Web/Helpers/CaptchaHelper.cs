using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Web;
using System.Security.Cryptography;

namespace TradeMall.Web.Helpers
{
    /// <summary>
    /// 后台登录图形验证码：4 位数字，Session 存储，一次性校验，5 分钟有效，带干扰线与噪点
    /// </summary>
    public static class CaptchaHelper
    {
        public const string SessionKey = "TradeMall_AdminCaptcha";
        public const string TimeKey = "TradeMall_AdminCaptchaTime";
        private const int Width = 118;
        private const int Height = 40;
        private const int Length = 4;
        private const int ValidMinutes = 5;
        private static readonly char[] Digits = "0123456789".ToCharArray();

        /// <summary>生成并保存新验证码，返回 PNG 图片字节</summary>
        public static byte[] Create()
        {
            string code = GenerateCode();
            HttpContext ctx = HttpContext.Current;
            ctx.Session[SessionKey] = code;
            ctx.Session[TimeKey] = DateTime.UtcNow;
            return Render(code);
        }

        private static string GenerateCode()
        {
            byte[] buf = new byte[Length];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(buf);
            }
            char[] chars = new char[Length];
            for (int i = 0; i < Length; i++)
            {
                chars[i] = Digits[buf[i] % Digits.Length];
            }
            return new string(chars);
        }

        /// <summary>校验验证码（一次性，忽略首尾空格，超时失效）</summary>
        public static bool Validate(string input)
        {
            HttpContext ctx = HttpContext.Current;
            string expected = ctx.Session[SessionKey] as string;
            object timeObj = ctx.Session[TimeKey];
            ctx.Session[SessionKey] = null;
            ctx.Session[TimeKey] = null;
            if (string.IsNullOrEmpty(expected) || timeObj == null) return false;
            DateTime created = Convert.ToDateTime(timeObj);
            if ((DateTime.UtcNow - created).TotalMinutes > ValidMinutes) return false;
            if (string.IsNullOrEmpty(input)) return false;
            return string.Equals(expected, input.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private static byte[] Render(string code)
        {
            using (Bitmap bmp = new Bitmap(Width, Height, PixelFormat.Format24bppRgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.FromArgb(244, 248, 253));

                Random rnd = new Random();
                for (int i = 0; i < 3; i++)
                {
                    using (Pen pen = new Pen(Color.FromArgb(185 + rnd.Next(45), 205 + rnd.Next(40), 225 + rnd.Next(30)), 1))
                    {
                        g.DrawLine(pen, rnd.Next(Width), rnd.Next(Height), rnd.Next(Width), rnd.Next(Height));
                    }
                }
                for (int i = 0; i < 35; i++)
                {
                    bmp.SetPixel(rnd.Next(Width), rnd.Next(Height), Color.FromArgb(185, 200, 220));
                }

                Color[] palette = {
                    Color.FromArgb(20, 60, 120),
                    Color.FromArgb(30, 75, 140),
                    Color.FromArgb(45, 50, 90),
                    Color.FromArgb(15, 90, 100)
                };
                using (Font font = new Font("Arial", 22, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    for (int i = 0; i < code.Length; i++)
                    {
                        int x = 12 + i * 26;
                        int y = 5 + rnd.Next(0, 4);
                        using (SolidBrush brush = new SolidBrush(palette[rnd.Next(palette.Length)]))
                        {
                            g.DrawString(code[i].ToString(), font, brush, x, y);
                        }
                    }
                }
                using (MemoryStream ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    return ms.ToArray();
                }
            }
        }
    }
}
