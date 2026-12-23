using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>商品评价数据访问</summary>
    public class ProductReviewDAL
    {
        private const string SelectSql = @"SELECT r.*, p.Name AS ProductName
                                           FROM dbo.ProductReviews r
                                           LEFT JOIN dbo.Products p ON p.Id = r.ProductId";

        public List<ProductReview> GetByProduct(int productId, int status = (int)ReviewStatus.Approved)
        {
            List<ProductReview> list = new List<ProductReview>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                SelectSql + " WHERE r.ProductId = @ProductId AND r.Status = @Status ORDER BY r.CreatedOn DESC",
                SqlHelper.Param("@ProductId", productId), SqlHelper.Param("@Status", status)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<ProductReview>(reader));
            }
            return list;
        }

        public List<ProductReview> GetPaged(int pageIndex, int pageSize, out int totalCount, int statusFilter)
        {
            string where = statusFilter >= 0 ? "WHERE r.Status = @Status" : string.Empty;
            totalCount = Convert.ToInt32(SqlHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.ProductReviews r " + where,
                statusFilter >= 0 ? SqlHelper.Param("@Status", statusFilter) : null));
            int start = (pageIndex - 1) * pageSize + 1;
            int end = pageIndex * pageSize;
            string sql = @"SELECT * FROM (
                              SELECT r.*, p.Name AS ProductName,
                                     ROW_NUMBER() OVER (ORDER BY r.CreatedOn DESC) AS RowNum
                              " + SelectSql.Substring(SelectSql.IndexOf("FROM")) + " " + where + @"
                           ) AS Paged WHERE RowNum BETWEEN @Start AND @End ORDER BY RowNum";
            List<SqlParameter> ps = new List<SqlParameter>();
            if (statusFilter >= 0) ps.Add(SqlHelper.Param("@Status", statusFilter));
            ps.Add(SqlHelper.Param("@Start", start));
            ps.Add(SqlHelper.Param("@End", end));
            List<ProductReview> list = new List<ProductReview>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, ps.ToArray()))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<ProductReview>(reader));
            }
            return list;
        }

        public ReviewSummary GetSummary(int productId)
        {
            ReviewSummary s = new ReviewSummary();
            string sql = "SELECT Rating, COUNT(*) FROM dbo.ProductReviews WHERE ProductId = @ProductId AND Status = @Status GROUP BY Rating";
            int total = 0, sum = 0;
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql,
                SqlHelper.Param("@ProductId", productId), SqlHelper.Param("@Status", (int)ReviewStatus.Approved)))
            {
                while (reader.Read())
                {
                    int rating = reader.GetInt32(0);
                    int count = reader.GetInt32(1);
                    if (rating >= 1 && rating <= 5) s.StarCounts[rating - 1] = count;
                    total += count;
                    sum += rating * count;
                }
            }
            s.Count = total;
            s.AverageRating = total > 0 ? Math.Round((double)sum / total, 1) : 0;
            return s;
        }

        public int Add(ProductReview review)
        {
            string sql = @"INSERT INTO dbo.ProductReviews
                (ProductId, CustomerId, CustomerName, CustomerEmail, Rating, Title, Content, Images, IsVerifiedPurchase, Status, CreatedOn)
                VALUES (@ProductId, @CustomerId, @CustomerName, @CustomerEmail, @Rating, @Title, @Content, @Images, @Verified, @Status, GETDATE());
                SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return Convert.ToInt32(SqlHelper.ExecuteScalar(sql,
                SqlHelper.Param("@ProductId", review.ProductId),
                SqlHelper.Param("@CustomerId", review.CustomerId),
                SqlHelper.Param("@CustomerName", review.CustomerName),
                SqlHelper.Param("@CustomerEmail", review.CustomerEmail),
                SqlHelper.Param("@Rating", review.Rating),
                SqlHelper.Param("@Title", review.Title),
                SqlHelper.Param("@Content", review.Content),
                SqlHelper.Param("@Images", review.Images),
                SqlHelper.Param("@Verified", review.IsVerifiedPurchase),
                SqlHelper.Param("@Status", review.Status)));
        }

        /// <summary>同邮箱是否对该产品提交过评价</summary>
        public bool HasReviewed(int productId, string email)
        {
            if (string.IsNullOrEmpty(email)) return false;
            object result = SqlHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.ProductReviews WHERE ProductId = @ProductId AND CustomerEmail = @Email",
                SqlHelper.Param("@ProductId", productId), SqlHelper.Param("@Email", email));
            return result != null && Convert.ToInt32(result) > 0;
        }

        public void SetStatus(int id, int status)
        {
            SqlHelper.ExecuteNonQuery("UPDATE dbo.ProductReviews SET Status = @Status WHERE Id = @Id",
                SqlHelper.Param("@Id", id), SqlHelper.Param("@Status", status));
        }

        public void Delete(int id)
        {
            SqlHelper.ExecuteNonQuery("DELETE FROM dbo.ProductReviews WHERE Id = @Id", SqlHelper.Param("@Id", id));
        }
    }

    /// <summary>收藏夹数据访问</summary>
    public class WishlistDAL
    {
        private const string SelectSql = @"SELECT w.*, p.Name AS ProductName, p.Slug, p.MainImage, p.Price, p.SalePrice, p.Stock
                                           FROM dbo.WishlistItems w
                                           JOIN dbo.Products p ON p.Id = w.ProductId";

        public List<WishlistItem> GetForCustomer(int? customerId, string sessionId)
        {
            string where = "WHERE p.IsActive = 1 AND (";
            List<SqlParameter> ps = new List<SqlParameter>();
            if (customerId.HasValue && customerId.Value > 0)
            {
                where += "w.CustomerId = @CustomerId";
                ps.Add(SqlHelper.Param("@CustomerId", customerId.Value));
            }
            else if (!string.IsNullOrEmpty(sessionId))
            {
                where += "w.SessionId = @SessionId";
                ps.Add(SqlHelper.Param("@SessionId", sessionId));
            }
            else
            {
                where += "1 = 0";
            }
            where += ") ORDER BY w.CreatedOn DESC";

            List<WishlistItem> list = new List<WishlistItem>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(SelectSql + " " + where, ps.ToArray()))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<WishlistItem>(reader));
            }
            return list;
        }

        public bool Exists(int? customerId, string sessionId, int productId)
        {
            string where = "WHERE ProductId = @ProductId AND (";
            List<SqlParameter> ps = new List<SqlParameter>();
            ps.Add(SqlHelper.Param("@ProductId", productId));
            if (customerId.HasValue && customerId.Value > 0)
            {
                where += "CustomerId = @CustomerId";
                ps.Add(SqlHelper.Param("@CustomerId", customerId.Value));
            }
            else
            {
                where += "SessionId = @SessionId";
                ps.Add(SqlHelper.Param("@SessionId", sessionId ?? string.Empty));
            }
            where += ")";
            object result = SqlHelper.ExecuteScalar("SELECT COUNT(*) FROM dbo.WishlistItems " + where, ps.ToArray());
            return result != null && Convert.ToInt32(result) > 0;
        }

        public void Add(int? customerId, string sessionId, int productId)
        {
            SqlHelper.ExecuteNonQuery(
                "INSERT INTO dbo.WishlistItems (CustomerId, SessionId, ProductId, CreatedOn) VALUES (@CustomerId, @SessionId, @ProductId, GETDATE())",
                SqlHelper.Param("@CustomerId", customerId),
                SqlHelper.Param("@SessionId", sessionId ?? string.Empty),
                SqlHelper.Param("@ProductId", productId));
        }

        public void Remove(int? customerId, string sessionId, int productId)
        {
            string where = "WHERE ProductId = @ProductId AND (";
            List<SqlParameter> ps = new List<SqlParameter>();
            ps.Add(SqlHelper.Param("@ProductId", productId));
            if (customerId.HasValue && customerId.Value > 0)
            {
                where += "CustomerId = @CustomerId";
                ps.Add(SqlHelper.Param("@CustomerId", customerId.Value));
            }
            else
            {
                where += "SessionId = @SessionId";
                ps.Add(SqlHelper.Param("@SessionId", sessionId ?? string.Empty));
            }
            where += ")";
            SqlHelper.ExecuteNonQuery("DELETE FROM dbo.WishlistItems " + where, ps.ToArray());
        }

        /// <summary>登录后把游客会话收藏合并到客户名下</summary>
        public void MergeSessionToCustomer(string sessionId, int customerId)
        {
            if (string.IsNullOrEmpty(sessionId)) return;
            SqlHelper.ExecuteNonQuery(@"INSERT INTO dbo.WishlistItems (CustomerId, SessionId, ProductId, CreatedOn)
                                        SELECT @CustomerId, '', s.ProductId, GETDATE()
                                        FROM dbo.WishlistItems s
                                        WHERE s.SessionId = @SessionId
                                          AND NOT EXISTS (SELECT 1 FROM dbo.WishlistItems w WHERE w.CustomerId = @CustomerId AND w.ProductId = s.ProductId);
                                        DELETE FROM dbo.WishlistItems WHERE SessionId = @SessionId;",
                SqlHelper.Param("@CustomerId", customerId), SqlHelper.Param("@SessionId", sessionId));
        }
    }

    /// <summary>优惠券数据访问</summary>
    public class CouponDAL
    {
        public Coupon GetByCode(string code)
        {
            using (SqlDataReader reader = SqlHelper.ExecuteReader("SELECT * FROM dbo.Coupons WHERE Code = @Code",
                SqlHelper.Param("@Code", code)))
            {
                if (reader.Read()) return SqlHelper.ToEntity<Coupon>(reader);
            }
            return null;
        }

        public List<Coupon> GetAll()
        {
            List<Coupon> list = new List<Coupon>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader("SELECT * FROM dbo.Coupons ORDER BY Id DESC"))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Coupon>(reader));
            }
            return list;
        }

        public void Save(Coupon coupon)
        {
            if (coupon.Id > 0)
            {
                SqlHelper.ExecuteNonQuery(@"UPDATE dbo.Coupons SET Code=@Code, Description=@Description, DiscountType=@DiscountType,
                    Value=@Value, MinOrderAmount=@MinOrderAmount, MaxUses=@MaxUses, ValidFrom=@ValidFrom, ValidTo=@ValidTo, IsActive=@IsActive
                    WHERE Id=@Id",
                    SqlHelper.Param("@Id", coupon.Id), SqlHelper.Param("@Code", coupon.Code),
                    SqlHelper.Param("@Description", coupon.Description), SqlHelper.Param("@DiscountType", coupon.DiscountType),
                    SqlHelper.Param("@Value", coupon.Value), SqlHelper.Param("@MinOrderAmount", coupon.MinOrderAmount),
                    SqlHelper.Param("@MaxUses", coupon.MaxUses), SqlHelper.Param("@ValidFrom", coupon.ValidFrom),
                    SqlHelper.Param("@ValidTo", coupon.ValidTo), SqlHelper.Param("@IsActive", coupon.IsActive));
            }
            else
            {
                SqlHelper.ExecuteNonQuery(@"INSERT INTO dbo.Coupons
                    (Code, Description, DiscountType, Value, MinOrderAmount, MaxUses, UsedCount, ValidFrom, ValidTo, IsActive, CreatedOn)
                    VALUES (@Code, @Description, @DiscountType, @Value, @MinOrderAmount, @MaxUses, 0, @ValidFrom, @ValidTo, @IsActive, GETDATE())",
                    SqlHelper.Param("@Code", coupon.Code), SqlHelper.Param("@Description", coupon.Description),
                    SqlHelper.Param("@DiscountType", coupon.DiscountType), SqlHelper.Param("@Value", coupon.Value),
                    SqlHelper.Param("@MinOrderAmount", coupon.MinOrderAmount), SqlHelper.Param("@MaxUses", coupon.MaxUses),
                    SqlHelper.Param("@ValidFrom", coupon.ValidFrom), SqlHelper.Param("@ValidTo", coupon.ValidTo),
                    SqlHelper.Param("@IsActive", coupon.IsActive));
            }
        }

        public void IncrementUsed(int id)
        {
            SqlHelper.ExecuteNonQuery("UPDATE dbo.Coupons SET UsedCount = UsedCount + 1 WHERE Id = @Id", SqlHelper.Param("@Id", id));
        }

        public void Delete(int id)
        {
            SqlHelper.ExecuteNonQuery("DELETE FROM dbo.Coupons WHERE Id = @Id", SqlHelper.Param("@Id", id));
        }
    }

    /// <summary>Banner / 配送方式 / 询价 / 订阅 数据访问</summary>
    public class SiteContentDAL
    {
        public List<Banner> GetBanners(bool onlyActive)
        {
            string sql = "SELECT * FROM dbo.Banners " + (onlyActive ? "WHERE IsActive = 1 " : "") + "ORDER BY SortOrder, Id";
            List<Banner> list = new List<Banner>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Banner>(reader));
            }
            return list;
        }

        public void SaveBanner(Banner b)
        {
            if (b.Id > 0)
            {
                SqlHelper.ExecuteNonQuery(@"UPDATE dbo.Banners SET Title=@Title, Subtitle=@Subtitle, ButtonText=@ButtonText,
                    ButtonUrl=@ButtonUrl, ImageUrl=@ImageUrl, SortOrder=@SortOrder, IsActive=@IsActive WHERE Id=@Id",
                    SqlHelper.Param("@Id", b.Id), SqlHelper.Param("@Title", b.Title), SqlHelper.Param("@Subtitle", b.Subtitle),
                    SqlHelper.Param("@ButtonText", b.ButtonText), SqlHelper.Param("@ButtonUrl", b.ButtonUrl),
                    SqlHelper.Param("@ImageUrl", b.ImageUrl), SqlHelper.Param("@SortOrder", b.SortOrder),
                    SqlHelper.Param("@IsActive", b.IsActive));
            }
            else
            {
                SqlHelper.ExecuteNonQuery(@"INSERT INTO dbo.Banners (Title, Subtitle, ButtonText, ButtonUrl, ImageUrl, SortOrder, IsActive)
                    VALUES (@Title, @Subtitle, @ButtonText, @ButtonUrl, @ImageUrl, @SortOrder, @IsActive)",
                    SqlHelper.Param("@Title", b.Title), SqlHelper.Param("@Subtitle", b.Subtitle),
                    SqlHelper.Param("@ButtonText", b.ButtonText), SqlHelper.Param("@ButtonUrl", b.ButtonUrl),
                    SqlHelper.Param("@ImageUrl", b.ImageUrl), SqlHelper.Param("@SortOrder", b.SortOrder),
                    SqlHelper.Param("@IsActive", b.IsActive));
            }
        }

        public void DeleteBanner(int id)
        {
            SqlHelper.ExecuteNonQuery("DELETE FROM dbo.Banners WHERE Id = @Id", SqlHelper.Param("@Id", id));
        }

        public List<ShippingMethod> GetShippingMethods()
        {
            List<ShippingMethod> list = new List<ShippingMethod>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader("SELECT * FROM dbo.ShippingMethods WHERE IsActive = 1 ORDER BY SortOrder, Id"))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<ShippingMethod>(reader));
            }
            return list;
        }

        public ShippingMethod GetShippingMethod(string code)
        {
            foreach (ShippingMethod m in GetShippingMethods())
            {
                if (string.Equals(m.Code, code, StringComparison.OrdinalIgnoreCase)) return m;
            }
            return null;
        }

        public int AddInquiry(Inquiry inquiry)
        {
            string sql = @"INSERT INTO dbo.Inquiries (Name, Email, Country, Subject, Message, Status, CreatedOn)
                           VALUES (@Name, @Email, @Country, @Subject, @Message, 0, GETDATE());
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return Convert.ToInt32(SqlHelper.ExecuteScalar(sql,
                SqlHelper.Param("@Name", inquiry.Name), SqlHelper.Param("@Email", inquiry.Email),
                SqlHelper.Param("@Country", inquiry.Country), SqlHelper.Param("@Subject", inquiry.Subject),
                SqlHelper.Param("@Message", inquiry.Message)));
        }

        public List<Inquiry> GetInquiries(int statusFilter)
        {
            string where = statusFilter >= 0 ? "WHERE Status = @Status" : "";
            List<Inquiry> list = new List<Inquiry>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                "SELECT * FROM dbo.Inquiries " + where + " ORDER BY CreatedOn DESC",
                statusFilter >= 0 ? SqlHelper.Param("@Status", statusFilter) : null))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Inquiry>(reader));
            }
            return list;
        }

        public void SetInquiryStatus(int id, int status)
        {
            SqlHelper.ExecuteNonQuery("UPDATE dbo.Inquiries SET Status = @Status WHERE Id = @Id",
                SqlHelper.Param("@Id", id), SqlHelper.Param("@Status", status));
        }

        public void DeleteInquiry(int id)
        {
            SqlHelper.ExecuteNonQuery("DELETE FROM dbo.Inquiries WHERE Id = @Id", SqlHelper.Param("@Id", id));
        }

        public int GetInquiryCount(int status)
        {
            return Convert.ToInt32(SqlHelper.ExecuteScalar("SELECT COUNT(*) FROM dbo.Inquiries WHERE Status = @Status",
                SqlHelper.Param("@Status", status)));
        }

        public bool Subscribe(string email)
        {
            object exists = SqlHelper.ExecuteScalar("SELECT COUNT(*) FROM dbo.NewsletterSubscribers WHERE Email = @Email",
                SqlHelper.Param("@Email", email));
            if (exists != null && Convert.ToInt32(exists) > 0) return false;
            SqlHelper.ExecuteNonQuery("INSERT INTO dbo.NewsletterSubscribers (Email, CreatedOn) VALUES (@Email, GETDATE())",
                SqlHelper.Param("@Email", email));
            return true;
        }

        public List<NewsletterSubscriber> GetSubscribers()
        {
            List<NewsletterSubscriber> list = new List<NewsletterSubscriber>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader("SELECT * FROM dbo.NewsletterSubscribers ORDER BY CreatedOn DESC"))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<NewsletterSubscriber>(reader));
            }
            return list;
        }
    }

    /// <summary>产品问答数据访问</summary>
    public class ProductQuestionDAL
    {
        private const string SelectSql = @"SELECT q.*, p.Name AS ProductName, p.Slug AS ProductSlug,
                                                  ISNULL(c.IsVirtual, 0) AS IsVirtual
                                           FROM dbo.ProductQuestions q
                                           LEFT JOIN dbo.Products p ON p.Id = q.ProductId
                                           LEFT JOIN dbo.Customers c ON c.Id = q.CustomerId";

        public List<ProductQuestion> GetByProduct(int productId, int status = (int)QuestionStatus.Approved)
        {
            List<ProductQuestion> list = new List<ProductQuestion>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                SelectSql + " WHERE q.ProductId = @ProductId AND q.Status = @Status ORDER BY q.CreatedOn DESC",
                SqlHelper.Param("@ProductId", productId), SqlHelper.Param("@Status", status)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<ProductQuestion>(reader));
            }
            return list;
        }

        public List<ProductQuestion> GetPaged(int pageIndex, int pageSize, out int totalCount, int statusFilter)
        {
            string where = statusFilter >= 0 ? "WHERE q.Status = @Status" : string.Empty;
            totalCount = Convert.ToInt32(SqlHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.ProductQuestions q " + where,
                statusFilter >= 0 ? SqlHelper.Param("@Status", statusFilter) : null));
            int start = (pageIndex - 1) * pageSize + 1;
            int end = pageIndex * pageSize;
            string sql = @"SELECT * FROM (
                              SELECT q.*, p.Name AS ProductName, p.Slug AS ProductSlug,
                                     ISNULL(c.IsVirtual, 0) AS IsVirtual,
                                     ROW_NUMBER() OVER (ORDER BY q.CreatedOn DESC) AS RowNum
                              " + SelectSql.Substring(SelectSql.IndexOf("FROM")) + " " + where + @"
                           ) AS Paged WHERE RowNum BETWEEN @Start AND @End ORDER BY RowNum";
            List<SqlParameter> ps = new List<SqlParameter>();
            if (statusFilter >= 0) ps.Add(SqlHelper.Param("@Status", statusFilter));
            ps.Add(SqlHelper.Param("@Start", start));
            ps.Add(SqlHelper.Param("@End", end));
            List<ProductQuestion> list = new List<ProductQuestion>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, ps.ToArray()))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<ProductQuestion>(reader));
            }
            return list;
        }

        public int Add(ProductQuestion q)
        {
            string sql = @"INSERT INTO dbo.ProductQuestions
                (ProductId, CustomerId, CustomerName, CustomerEmail, Country, Question, Answer, Status, CreatedOn, AnsweredOn)
                VALUES (@ProductId, @CustomerId, @CustomerName, @CustomerEmail, @Country, @Question, @Answer, @Status,
                        GETDATE(), CASE WHEN @Answer IS NULL THEN NULL ELSE GETDATE() END);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return Convert.ToInt32(SqlHelper.ExecuteScalar(sql,
                SqlHelper.Param("@ProductId", q.ProductId),
                SqlHelper.Param("@CustomerId", q.CustomerId),
                SqlHelper.Param("@CustomerName", q.CustomerName),
                SqlHelper.Param("@CustomerEmail", q.CustomerEmail),
                SqlHelper.Param("@Country", q.Country),
                SqlHelper.Param("@Question", q.Question),
                SqlHelper.Param("@Answer", q.Answer),
                SqlHelper.Param("@Status", q.Status)));
        }

        /// <summary>商家回答并发布/更新状态</summary>
        public void Answer(int id, string answer, int status)
        {
            SqlHelper.ExecuteNonQuery(
                "UPDATE dbo.ProductQuestions SET Answer = @Answer, Status = @Status, AnsweredOn = GETDATE() WHERE Id = @Id",
                SqlHelper.Param("@Id", id), SqlHelper.Param("@Answer", answer), SqlHelper.Param("@Status", status));
        }

        public void SetStatus(int id, int status)
        {
            SqlHelper.ExecuteNonQuery("UPDATE dbo.ProductQuestions SET Status = @Status WHERE Id = @Id",
                SqlHelper.Param("@Id", id), SqlHelper.Param("@Status", status));
        }

        public void Delete(int id)
        {
            SqlHelper.ExecuteNonQuery("DELETE FROM dbo.ProductQuestions WHERE Id = @Id", SqlHelper.Param("@Id", id));
        }
    }
}
