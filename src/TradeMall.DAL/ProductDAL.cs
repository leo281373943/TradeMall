using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>
    /// 产品数据访问层（含多图、视频、分页、搜索）
    /// </summary>
    public class ProductDAL
    {
        private const string BaseColumns = @"Id, CategoryId, Name, Slug, ModelNumber, ShortDescription, Description,
                                            Price, SalePrice, Stock, Moq, SoldCount, ViewCount, Tags, Weight,
                                            MainImage, VideoUrl, VideoProvider,
                                            IsFeatured, IsActive, MetaTitle, MetaDescription, MetaKeywords, CreatedOn";

        public List<Product> GetFeatured(int count)
        {
            string sql = "SELECT TOP (" + count + ") " + BaseColumns +
                         " FROM dbo.Products WHERE IsActive = 1 AND IsFeatured = 1 ORDER BY CreatedOn DESC";
            List<Product> list = new List<Product>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Product>(reader));
            }
            return list;
        }

        public List<Product> GetLatest(int count)
        {
            string sql = "SELECT TOP (" + count + ") " + BaseColumns +
                         " FROM dbo.Products WHERE IsActive = 1 ORDER BY CreatedOn DESC";
            List<Product> list = new List<Product>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Product>(reader));
            }
            return list;
        }

        /// <summary>
        /// 按分类分页获取产品（SQL Server 2008 R2 使用 ROW_NUMBER 分页）
        /// </summary>
        public List<Product> GetByCategory(int categoryId, int pageIndex, int pageSize, out int totalCount)
        {
            string where = "IsActive = 1";
            if (categoryId > 0) where += " AND CategoryId = @CategoryId";

            totalCount = System.Convert.ToInt32(
                SqlHelper.ExecuteScalar("SELECT COUNT(*) FROM dbo.Products WHERE " + where,
                    categoryId > 0 ? SqlHelper.Param("@CategoryId", categoryId) : null));

            int start = (pageIndex - 1) * pageSize + 1;
            int end = pageIndex * pageSize;
            string sql = @"SELECT * FROM (
                              SELECT " + BaseColumns + @", ROW_NUMBER() OVER (ORDER BY IsFeatured DESC, CreatedOn DESC) AS RowNum
                              FROM dbo.Products WHERE " + where + @"
                           ) AS Paged WHERE RowNum BETWEEN @Start AND @End ORDER BY RowNum";

            List<SqlParameter> parameters = new List<SqlParameter>();
            if (categoryId > 0) parameters.Add(SqlHelper.Param("@CategoryId", categoryId));
            parameters.Add(SqlHelper.Param("@Start", start));
            parameters.Add(SqlHelper.Param("@End", end));

            List<Product> list = new List<Product>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, parameters.ToArray()))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Product>(reader));
            }
            return list;
        }

        /// <summary>
        /// 关键字搜索（产品名称 / 型号 / 简介）
        /// </summary>
        public List<Product> Search(string keyword, int pageIndex, int pageSize, out int totalCount)
        {
            string where = "IsActive = 1 AND (Name LIKE @Keyword OR ModelNumber LIKE @Keyword OR ShortDescription LIKE @Keyword)";
            string kw = "%" + keyword + "%";

            totalCount = System.Convert.ToInt32(SqlHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.Products WHERE " + where,
                SqlHelper.Param("@Keyword", kw)));

            int start = (pageIndex - 1) * pageSize + 1;
            int end = pageIndex * pageSize;
            string sql = @"SELECT * FROM (
                              SELECT " + BaseColumns + @", ROW_NUMBER() OVER (ORDER BY CreatedOn DESC) AS RowNum
                              FROM dbo.Products WHERE " + where + @"
                           ) AS Paged WHERE RowNum BETWEEN @Start AND @End ORDER BY RowNum";

            List<Product> list = new List<Product>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql,
                SqlHelper.Param("@Keyword", kw), SqlHelper.Param("@Start", start), SqlHelper.Param("@End", end)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Product>(reader));
            }
            return list;
        }

        public Product GetById(int id)
        {
            return GetOne("SELECT " + BaseColumns + " FROM dbo.Products WHERE Id = @Id", SqlHelper.Param("@Id", id));
        }

        public Product GetBySlug(string slug)
        {
            return GetOne("SELECT " + BaseColumns + " FROM dbo.Products WHERE Slug = @Slug AND IsActive = 1",
                SqlHelper.Param("@Slug", slug));
        }

        private Product GetOne(string sql, SqlParameter parameter)
        {
            Product product = null;
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, parameter))
            {
                if (reader.Read()) product = SqlHelper.ToEntity<Product>(reader);
            }
            if (product != null)
            {
                product.Images = GetImages(product.Id);
                product.Specs = GetSpecs(product.Id);
            }
            return product;
        }

        /// <summary>产品规格参数</summary>
        public List<ProductSpec> GetSpecs(int productId)
        {
            string sql = "SELECT * FROM dbo.ProductSpecs WHERE ProductId = @ProductId ORDER BY SortOrder, Id";
            List<ProductSpec> list = new List<ProductSpec>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, SqlHelper.Param("@ProductId", productId)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<ProductSpec>(reader));
            }
            return list;
        }

        /// <summary>促销商品</summary>
        public List<Product> GetDeals(int count)
        {
            string sql = "SELECT TOP (" + count + ") " + BaseColumns +
                         " FROM dbo.Products WHERE IsActive = 1 AND SalePrice IS NOT NULL AND SalePrice > 0 AND SalePrice < Price" +
                         " ORDER BY (Price - SalePrice) DESC";
            List<Product> list = new List<Product>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Product>(reader));
            }
            return list;
        }

        /// <summary>热销商品</summary>
        public List<Product> GetBestSellers(int count)
        {
            string sql = "SELECT TOP (" + count + ") " + BaseColumns +
                         " FROM dbo.Products WHERE IsActive = 1 ORDER BY SoldCount DESC";
            List<Product> list = new List<Product>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Product>(reader));
            }
            return list;
        }

        /// <summary>相关推荐（同分类，排除自身）</summary>
        public List<Product> GetRelated(int productId, int categoryId, int count)
        {
            string sql = "SELECT TOP (" + count + ") " + BaseColumns +
                         " FROM dbo.Products WHERE IsActive = 1 AND Id <> @Id AND CategoryId = @CategoryId ORDER BY SoldCount DESC";
            List<Product> list = new List<Product>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql,
                SqlHelper.Param("@Id", productId), SqlHelper.Param("@CategoryId", categoryId)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Product>(reader));
            }
            if (list.Count < count)
            {
                string moreSql = "SELECT TOP (" + (count - list.Count) + ") " + BaseColumns +
                                 " FROM dbo.Products WHERE IsActive = 1 AND Id <> @Id AND CategoryId <> @CategoryId ORDER BY IsFeatured DESC, SoldCount DESC";
                using (SqlDataReader reader = SqlHelper.ExecuteReader(moreSql,
                    SqlHelper.Param("@Id", productId), SqlHelper.Param("@CategoryId", categoryId)))
                {
                    while (reader.Read()) list.Add(SqlHelper.ToEntity<Product>(reader));
                }
            }
            return list;
        }

        /// <summary>后台商品分页列表（含停售）</summary>
        public List<Product> GetAllPaged(int pageIndex, int pageSize, out int totalCount)
        {
            totalCount = System.Convert.ToInt32(SqlHelper.ExecuteScalar("SELECT COUNT(*) FROM dbo.Products"));
            int start = (pageIndex - 1) * pageSize + 1;
            int end = pageIndex * pageSize;
            string sql = @"SELECT * FROM (
                              SELECT " + BaseColumns + @", ROW_NUMBER() OVER (ORDER BY Id DESC) AS RowNum
                              FROM dbo.Products
                           ) AS Paged WHERE RowNum BETWEEN @Start AND @End ORDER BY RowNum";
            List<Product> list = new List<Product>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql,
                SqlHelper.Param("@Start", start), SqlHelper.Param("@End", end)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Product>(reader));
            }
            return list;
        }

        /// <summary>按筛选排序获取产品（前台列表增强）</summary>
        public List<Product> GetFiltered(int categoryId, string sort, bool dealsOnly, int pageIndex, int pageSize,
            out int totalCount, decimal? minPrice = null, decimal? maxPrice = null, int? maxMoq = null)
        {
            string where = "IsActive = 1";
            if (categoryId > 0) { where += " AND CategoryId = @CategoryId"; }
            if (dealsOnly) { where += " AND SalePrice IS NOT NULL AND SalePrice > 0 AND SalePrice < Price"; }
            if (minPrice.HasValue && minPrice.Value > 0) { where += " AND ISNULL(NULLIF(SalePrice,0), Price) >= @MinPrice"; }
            if (maxPrice.HasValue && maxPrice.Value > 0) { where += " AND ISNULL(NULLIF(SalePrice,0), Price) <= @MaxPrice"; }
            if (maxMoq.HasValue && maxMoq.Value > 0) { where += " AND Moq <= @MaxMoq"; }

            string orderBy;
            switch (sort)
            {
                case "price_asc": orderBy = "EffectivePrice ASC, Id DESC"; break;
                case "price_desc": orderBy = "EffectivePrice DESC, Id DESC"; break;
                case "best_selling": orderBy = "SoldCount DESC, Id DESC"; break;
                case "newest": orderBy = "CreatedOn DESC, Id DESC"; break;
                default: orderBy = "IsFeatured DESC, CreatedOn DESC"; break;
            }

            string fromSql = @"(SELECT " + BaseColumns + @", ISNULL(NULLIF(SalePrice,0), Price) AS EffectivePrice
                                FROM dbo.Products WHERE " + where + ") AS T";
            totalCount = System.Convert.ToInt32(SqlHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM " + fromSql, BuildFilterParams(categoryId, minPrice, maxPrice, maxMoq)));

            int start = (pageIndex - 1) * pageSize + 1;
            int end = pageIndex * pageSize;
            string sql = @"SELECT * FROM (
                              SELECT T.*, ROW_NUMBER() OVER (ORDER BY " + orderBy + @") AS RowNum
                              FROM " + fromSql + @"
                           ) AS Paged WHERE RowNum BETWEEN @Start AND @End ORDER BY RowNum";

            List<SqlParameter> parameters = new List<SqlParameter>(BuildFilterParams(categoryId, minPrice, maxPrice, maxMoq));
            parameters.Add(SqlHelper.Param("@Start", start));
            parameters.Add(SqlHelper.Param("@End", end));

            List<Product> list = new List<Product>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, parameters.ToArray()))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Product>(reader));
            }
            return list;
        }

        /// <summary>每次构造全新的 SqlParameter 实例，避免跨命令复用冲突</summary>
        private static SqlParameter[] BuildFilterParams(int categoryId, decimal? minPrice, decimal? maxPrice, int? maxMoq)
        {
            List<SqlParameter> ps = new List<SqlParameter>();
            if (categoryId > 0) { ps.Add(SqlHelper.Param("@CategoryId", categoryId)); }
            if (minPrice.HasValue && minPrice.Value > 0) { ps.Add(SqlHelper.Param("@MinPrice", minPrice.Value)); }
            if (maxPrice.HasValue && maxPrice.Value > 0) { ps.Add(SqlHelper.Param("@MaxPrice", maxPrice.Value)); }
            if (maxMoq.HasValue && maxMoq.Value > 0) { ps.Add(SqlHelper.Param("@MaxMoq", maxMoq.Value)); }
            return ps.ToArray();
        }

        public void IncrementView(int productId)
        {
            SqlHelper.ExecuteNonQuery("UPDATE dbo.Products SET ViewCount = ViewCount + 1 WHERE Id = @Id",
                SqlHelper.Param("@Id", productId));
        }

        public void IncrementSold(int productId, int quantity)
        {
            SqlHelper.ExecuteNonQuery("UPDATE dbo.Products SET SoldCount = SoldCount + @Qty WHERE Id = @Id",
                SqlHelper.Param("@Id", productId), SqlHelper.Param("@Qty", quantity));
        }

        /// <summary>
        /// 获取产品相册（多图）
        /// </summary>
        public List<ProductImage> GetImages(int productId)
        {
            string sql = "SELECT * FROM dbo.ProductImages WHERE ProductId = @ProductId ORDER BY SortOrder, Id";
            List<ProductImage> list = new List<ProductImage>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, SqlHelper.Param("@ProductId", productId)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<ProductImage>(reader));
            }
            return list;
        }

        public int Insert(Product product)
        {
            string sql = @"INSERT INTO dbo.Products
                (CategoryId, Name, Slug, ModelNumber, ShortDescription, Description, Price, SalePrice, Stock, Moq, SoldCount, ViewCount, Tags, Weight,
                 MainImage, VideoUrl, VideoProvider, IsFeatured, IsActive, MetaTitle, MetaDescription, MetaKeywords, CreatedOn)
                VALUES
                (@CategoryId, @Name, @Slug, @ModelNumber, @ShortDescription, @Description, @Price, @SalePrice, @Stock, @Moq, 0, 0, @Tags, @Weight,
                 @MainImage, @VideoUrl, @VideoProvider, @IsFeatured, @IsActive, @MetaTitle, @MetaDescription, @MetaKeywords, GETDATE());
                SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return System.Convert.ToInt32(SqlHelper.ExecuteScalar(sql,
                SqlHelper.Param("@CategoryId", product.CategoryId),
                SqlHelper.Param("@Name", product.Name),
                SqlHelper.Param("@Slug", product.Slug),
                SqlHelper.Param("@ModelNumber", product.ModelNumber),
                SqlHelper.Param("@ShortDescription", product.ShortDescription),
                SqlHelper.Param("@Description", product.Description),
                SqlHelper.Param("@Price", product.Price),
                SqlHelper.Param("@SalePrice", product.SalePrice),
                SqlHelper.Param("@Stock", product.Stock),
                SqlHelper.Param("@Moq", product.Moq),
                SqlHelper.Param("@Tags", product.Tags),
                SqlHelper.Param("@Weight", product.Weight),
                SqlHelper.Param("@MainImage", product.MainImage),
                SqlHelper.Param("@VideoUrl", product.VideoUrl),
                SqlHelper.Param("@VideoProvider", product.VideoProvider),
                SqlHelper.Param("@IsFeatured", product.IsFeatured),
                SqlHelper.Param("@IsActive", product.IsActive),
                SqlHelper.Param("@MetaTitle", product.MetaTitle),
                SqlHelper.Param("@MetaDescription", product.MetaDescription),
                SqlHelper.Param("@MetaKeywords", product.MetaKeywords)));
        }

        public void Update(Product product)
        {
            string sql = @"UPDATE dbo.Products SET
                CategoryId=@CategoryId, Name=@Name, Slug=@Slug, ModelNumber=@ModelNumber,
                ShortDescription=@ShortDescription, Description=@Description, Price=@Price, SalePrice=@SalePrice,
                Stock=@Stock, Moq=@Moq, Tags=@Tags, Weight=@Weight,
                MainImage=@MainImage, VideoUrl=@VideoUrl, VideoProvider=@VideoProvider,
                IsFeatured=@IsFeatured, IsActive=@IsActive,
                MetaTitle=@MetaTitle, MetaDescription=@MetaDescription, MetaKeywords=@MetaKeywords
                WHERE Id=@Id";
            SqlHelper.ExecuteNonQuery(sql,
                SqlHelper.Param("@Id", product.Id),
                SqlHelper.Param("@CategoryId", product.CategoryId),
                SqlHelper.Param("@Name", product.Name),
                SqlHelper.Param("@Slug", product.Slug),
                SqlHelper.Param("@ModelNumber", product.ModelNumber),
                SqlHelper.Param("@ShortDescription", product.ShortDescription),
                SqlHelper.Param("@Description", product.Description),
                SqlHelper.Param("@Price", product.Price),
                SqlHelper.Param("@SalePrice", product.SalePrice),
                SqlHelper.Param("@Stock", product.Stock),
                SqlHelper.Param("@Moq", product.Moq),
                SqlHelper.Param("@Tags", product.Tags),
                SqlHelper.Param("@Weight", product.Weight),
                SqlHelper.Param("@MainImage", product.MainImage),
                SqlHelper.Param("@VideoUrl", product.VideoUrl),
                SqlHelper.Param("@VideoProvider", product.VideoProvider),
                SqlHelper.Param("@IsFeatured", product.IsFeatured),
                SqlHelper.Param("@IsActive", product.IsActive),
                SqlHelper.Param("@MetaTitle", product.MetaTitle),
                SqlHelper.Param("@MetaDescription", product.MetaDescription),
                SqlHelper.Param("@MetaKeywords", product.MetaKeywords));
        }

        public void Delete(int id)
        {
            SqlHelper.ExecuteNonQuery("DELETE FROM dbo.Products WHERE Id = @Id", SqlHelper.Param("@Id", id));
        }

        public void AddImage(int productId, string imageUrl, string altText, int sortOrder)
        {
            string sql = "INSERT INTO dbo.ProductImages (ProductId, ImageUrl, AltText, SortOrder) VALUES (@ProductId, @ImageUrl, @AltText, @SortOrder)";
            SqlHelper.ExecuteNonQuery(sql,
                SqlHelper.Param("@ProductId", productId),
                SqlHelper.Param("@ImageUrl", imageUrl),
                SqlHelper.Param("@AltText", altText),
                SqlHelper.Param("@SortOrder", sortOrder));
        }

        /// <summary>清空产品的展示图片（编辑时按最新列表重建）</summary>
        public void DeleteImages(int productId)
        {
            SqlHelper.ExecuteNonQuery("DELETE FROM dbo.ProductImages WHERE ProductId = @ProductId",
                SqlHelper.Param("@ProductId", productId));
        }
    }
}
