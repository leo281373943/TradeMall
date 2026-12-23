using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace TradeMall.Common
{
    /// <summary>
    /// SEO 辅助工具：站点地图生成、Canonical URL、Meta 组合
    /// </summary>
    public static class SeoHelper
    {
        public class SitemapUrl
        {
            public string Location { get; set; }
            public DateTime? LastModified { get; set; }
            public string ChangeFreq { get; set; }
            public string Priority { get; set; }
        }

        /// <summary>
        /// 生成符合 sitemaps.org 协议的 XML 字符串（UTF-8）
        /// </summary>
        public static string BuildSitemapXml(List<SitemapUrl> urls)
        {
            StringBuilder sb = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.Encoding = Encoding.UTF8;
            settings.OmitXmlDeclaration = false;
            settings.Indent = true;

            using (XmlWriter writer = XmlWriter.Create(sb, settings))
            {
                writer.WriteStartDocument();
                writer.WriteStartElement("urlset", "http://www.sitemaps.org/schemas/sitemap/0.9");
                foreach (SitemapUrl item in urls)
                {
                    writer.WriteStartElement("url");
                    writer.WriteElementString("loc", item.Location);
                    if (item.LastModified.HasValue)
                    {
                        writer.WriteElementString("lastmod", item.LastModified.Value.ToString("yyyy-MM-dd"));
                    }
                    if (!string.IsNullOrEmpty(item.ChangeFreq))
                        writer.WriteElementString("changefreq", item.ChangeFreq);
                    if (!string.IsNullOrEmpty(item.Priority))
                        writer.WriteElementString("priority", item.Priority);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
                writer.WriteEndDocument();
            }
            return sb.ToString();
        }

        /// <summary>
        /// 组合页面标题：具体标题 - 站点名称
        /// </summary>
        public static string PageTitle(string title, string siteName)
        {
            if (string.IsNullOrEmpty(title)) return siteName;
            if (string.IsNullOrEmpty(siteName)) return title;
            return title + " - " + siteName;
        }

        /// <summary>
        /// 生成绝对地址（用于 canonical 与 sitemap）
        /// </summary>
        public static string AbsoluteUrl(string siteUrl, string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return siteUrl.TrimEnd('/') + "/";
            if (relativePath.StartsWith("http://") || relativePath.StartsWith("https://")) return relativePath;
            return siteUrl.TrimEnd('/') + "/" + relativePath.TrimStart('/');
        }
    }
}
