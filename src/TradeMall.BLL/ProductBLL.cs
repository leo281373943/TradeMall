using System;
using System.Collections.Generic;
using TradeMall.Common;
using TradeMall.DAL;
using TradeMall.Model;

namespace TradeMall.BLL
{
    /// <summary>
    /// 产品业务逻辑层
    /// </summary>
    public class ProductBLL
    {
        private readonly ProductDAL _dal = new ProductDAL();

        public List<Product> GetFeatured(int count)
        {
            return _dal.GetFeatured(count);
        }

        public List<Product> GetLatest(int count)
        {
            return _dal.GetLatest(count);
        }

        public List<Product> GetDeals(int count)
        {
            return _dal.GetDeals(count);
        }

        public List<Product> GetBestSellers(int count)
        {
            return _dal.GetBestSellers(count);
        }

        public List<Product> GetRelated(int productId, int categoryId, int count)
        {
            return _dal.GetRelated(productId, categoryId, count);
        }

        public List<Product> GetAllPaged(int pageIndex, int pageSize, out int totalCount)
        {
            if (pageIndex < 1) pageIndex = 1;
            if (pageSize < 1) pageSize = 20;
            return _dal.GetAllPaged(pageIndex, pageSize, out totalCount);
        }

        public List<Product> GetFiltered(int categoryId, string sort, bool dealsOnly, int pageIndex, int pageSize,
            out int totalCount, decimal? minPrice = null, decimal? maxPrice = null, int? maxMoq = null)
        {
            if (pageIndex < 1) pageIndex = 1;
            if (pageSize < 1) pageSize = 12;
            return _dal.GetFiltered(categoryId, sort, dealsOnly, pageIndex, pageSize, out totalCount, minPrice, maxPrice, maxMoq);
        }

        public void IncrementView(int productId)
        {
            if (productId > 0) _dal.IncrementView(productId);
        }

        public void IncrementSold(int productId, int quantity)
        {
            if (productId > 0 && quantity > 0) _dal.IncrementSold(productId, quantity);
        }

        public List<Product> GetByCategory(int categoryId, int pageIndex, int pageSize, out int totalCount)
        {
            if (pageIndex < 1) pageIndex = 1;
            if (pageSize < 1) pageSize = 12;
            return _dal.GetByCategory(categoryId, pageIndex, pageSize, out totalCount);
        }

        public List<Product> Search(string keyword, int pageIndex, int pageSize, out int totalCount)
        {
            if (pageIndex < 1) pageIndex = 1;
            if (pageSize < 1) pageSize = 12;
            if (string.IsNullOrEmpty(keyword))
            {
                return _dal.GetByCategory(0, pageIndex, pageSize, out totalCount);
            }
            return _dal.Search(keyword.Trim(), pageIndex, pageSize, out totalCount);
        }

        public Product GetById(int id)
        {
            return id > 0 ? _dal.GetById(id) : null;
        }

        public Product GetBySlug(string slug)
        {
            return string.IsNullOrEmpty(slug) ? null : _dal.GetBySlug(slug);
        }

        public List<ProductImage> GetImages(int productId)
        {
            return _dal.GetImages(productId);
        }

        /// <summary>
        /// 保存产品：自动生成 Slug 与 SEO 字段，执行基本校验
        /// </summary>
        public int Save(Product product)
        {
            if (product == null) throw new ArgumentNullException("product");
            // 纯文本字段规范化：解码误存的 HTML 实体，避免 &quot; 等字面量在页面显示
            product.Name = HtmlSanitizer.PlainText(product.Name);
            product.ShortDescription = HtmlSanitizer.PlainText(product.ShortDescription);
            product.MetaTitle = HtmlSanitizer.PlainText(product.MetaTitle);
            product.MetaDescription = HtmlSanitizer.PlainText(product.MetaDescription);
            product.MetaKeywords = HtmlSanitizer.PlainText(product.MetaKeywords);
            if (string.IsNullOrEmpty(product.Name)) throw new ArgumentException("产品名称不能为空");
            if (product.CategoryId <= 0) throw new ArgumentException("请选择产品分类");
            if (product.Price < 0) throw new ArgumentException("产品价格不能为负数");
            if (product.SalePrice.HasValue && product.SalePrice.Value <= 0) product.SalePrice = null;
            if (product.SalePrice.HasValue && product.SalePrice.Value >= product.Price) product.SalePrice = null;
            if (product.Moq < 1) product.Moq = 1;
            if (product.Weight <= 0) product.Weight = 0.5m;

            if (string.IsNullOrEmpty(product.Slug)) product.Slug = StringHelper.ToSlug(product.Name);
            if (string.IsNullOrEmpty(product.MetaTitle)) product.MetaTitle = product.Name;
            if (string.IsNullOrEmpty(product.MetaDescription))
                product.MetaDescription = StringHelper.Truncate(StringHelper.StripHtml(product.Description), 160);
            if (string.IsNullOrEmpty(product.MetaKeywords)) product.MetaKeywords = product.Name;

            if (product.Id > 0)
            {
                _dal.Update(product);
                return product.Id;
            }
            return _dal.Insert(product);
        }

        public void Delete(int id)
        {
            if (id > 0) _dal.Delete(id);
        }

        public void AddImage(int productId, string imageUrl, string altText, int sortOrder)
        {
            if (productId <= 0 || string.IsNullOrEmpty(imageUrl))
                throw new ArgumentException("图片参数不完整");
            _dal.AddImage(productId, imageUrl, altText, sortOrder);
        }

        /// <summary>清空产品展示图片，供编辑页按最新排序重建</summary>
        public void DeleteImages(int productId)
        {
            if (productId <= 0) return;
            _dal.DeleteImages(productId);
        }
    }
}
