using System;
using System.Collections.Generic;
using TradeMall.Common;
using TradeMall.DAL;
using TradeMall.Model;

namespace TradeMall.BLL
{
    /// <summary>商品评价业务逻辑</summary>
    public class ProductReviewBLL
    {
        private readonly ProductReviewDAL _dal = new ProductReviewDAL();

        public List<ProductReview> GetByProduct(int productId)
        {
            return _dal.GetByProduct(productId, (int)ReviewStatus.Approved);
        }

        public List<ProductReview> GetPaged(int pageIndex, int pageSize, out int totalCount, int statusFilter)
        {
            return _dal.GetPaged(pageIndex, pageSize, out totalCount, statusFilter);
        }

        public ReviewSummary GetSummary(int productId)
        {
            return _dal.GetSummary(productId);
        }

        /// <summary>提交评价（默认待审核，可配置自动通过）</summary>
        public int Submit(int productId, string name, string email, int rating, string title, string content, bool verified)
        {
            return Submit(productId, name, email, rating, title, content, verified, null);
        }

        /// <summary>提交评价（含 1~5 张评价图片 URL）</summary>
        public int Submit(int productId, string name, string email, int rating, string title, string content, bool verified, string images)
        {
            if (productId <= 0) throw new ArgumentException("产品无效");
            if (string.IsNullOrEmpty(name) || name.Trim().Length < 2) throw new ArgumentException("请填写姓名（至少 2 个字符）");
            if (rating < 1 || rating > 5) throw new ArgumentException("请选择 1-5 星评分");
            if (string.IsNullOrEmpty(content) || content.Trim().Length < 5) throw new ArgumentException("评价内容至少 5 个字符");
            if (!string.IsNullOrEmpty(email) && !StringHelper.IsValidEmail(email))
                throw new ArgumentException("邮箱格式不正确");
            if (_dal.HasReviewed(productId, email))
                throw new ArgumentException("该邮箱已对此产品提交过评价");

            ProductReview review = new ProductReview();
            review.ProductId = productId;
            review.CustomerName = name.Trim();
            review.CustomerEmail = string.IsNullOrEmpty(email) ? null : email.Trim();
            review.Rating = rating;
            review.Title = title == null ? string.Empty : title.Trim();
            review.Content = content.Trim();
            review.Images = NormalizeImages(images);
            review.IsVerifiedPurchase = verified;
            review.Status = (int)ReviewStatus.Pending;
            return _dal.Add(review);
        }

        /// <summary>后台发布虚拟会员评价（直接通过审核，前台与真实评价一致展示）</summary>
        public int PublishVirtual(int productId, int customerId, int rating, string title, string content, bool verified)
        {
            return PublishVirtual(productId, customerId, rating, title, content, verified, null);
        }

        /// <summary>后台发布虚拟会员评价（含 1~5 张评价图片 URL）</summary>
        public int PublishVirtual(int productId, int customerId, int rating, string title, string content, bool verified, string images)
        {
            if (productId <= 0) throw new ArgumentException("请选择商品");
            Customer customer = new CustomerDAL().GetById(customerId);
            if (customer == null || !customer.IsVirtual) throw new ArgumentException("请选择有效的虚拟会员");
            if (rating < 1 || rating > 5) throw new ArgumentException("请选择 1-5 星评分");
            if (string.IsNullOrEmpty(content) || content.Trim().Length < 5) throw new ArgumentException("评价内容至少 5 个字符");

            ProductReview review = new ProductReview();
            review.ProductId = productId;
            review.CustomerId = customer.Id;
            review.CustomerName = customer.Name;
            review.CustomerEmail = customer.Email;
            review.Rating = rating;
            review.Title = title == null ? string.Empty : title.Trim();
            review.Content = HtmlSanitizer.PlainText(content.Trim());
            review.Images = NormalizeImages(images);
            review.IsVerifiedPurchase = verified;
            review.Status = (int)ReviewStatus.Approved;
            return _dal.Add(review);
        }

        /// <summary>规范化评价图片 URL：仅允许站内评价上传路径，最多 5 张，总长度不超过 1000 字符</summary>
        private static string NormalizeImages(string images)
        {
            if (string.IsNullOrEmpty(images)) return null;
            string[] parts = images.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            List<string> urls = new List<string>();
            for (int i = 0; i < parts.Length; i++)
            {
                string url = parts[i].Trim();
                if (string.IsNullOrEmpty(url)) continue;
                if (!url.StartsWith("/Content/uploads/reviews/", StringComparison.OrdinalIgnoreCase) ||
                    url.IndexOf("..", StringComparison.Ordinal) >= 0 ||
                    url.IndexOf('\\') >= 0 || url.IndexOf(':') >= 0 ||
                    url.IndexOf('<') >= 0 || url.IndexOf('"') >= 0)
                {
                    throw new ArgumentException("评价图片地址无效");
                }
                urls.Add(url);
            }
            if (urls.Count > 5) throw new ArgumentException("评价图片最多上传 5 张");
            string joined = string.Join(",", urls.ToArray());
            if (joined.Length > 1000) throw new ArgumentException("评价图片过多");
            return urls.Count > 0 ? joined : null;
        }

        public void SetStatus(int id, int status)
        {
            _dal.SetStatus(id, status);
        }

        public void Delete(int id)
        {
            _dal.Delete(id);
        }
    }

    /// <summary>收藏夹业务逻辑</summary>
    public class WishlistBLL
    {
        private readonly WishlistDAL _dal = new WishlistDAL();

        public List<WishlistItem> GetForCustomer(int? customerId, string sessionId)
        {
            return _dal.GetForCustomer(customerId, sessionId);
        }

        public int Count(int? customerId, string sessionId)
        {
            return GetForCustomer(customerId, sessionId).Count;
        }

        public bool IsInWishlist(int? customerId, string sessionId, int productId)
        {
            return _dal.Exists(customerId, sessionId, productId);
        }

        public void Add(int? customerId, string sessionId, int productId)
        {
            if (productId <= 0) return;
            if (!_dal.Exists(customerId, sessionId, productId))
                _dal.Add(customerId, sessionId, productId);
        }

        public void Remove(int? customerId, string sessionId, int productId)
        {
            _dal.Remove(customerId, sessionId, productId);
        }

        public void MergeSessionToCustomer(string sessionId, int customerId)
        {
            _dal.MergeSessionToCustomer(sessionId, customerId);
        }
    }

    /// <summary>优惠券业务逻辑</summary>
    public class CouponBLL
    {
        private readonly CouponDAL _dal = new CouponDAL();

        public List<Coupon> GetAll()
        {
            return _dal.GetAll();
        }

        /// <summary>校验并返回可用优惠券；不可用时抛异常</summary>
        public Coupon Validate(string code, decimal orderAmount)
        {
            if (string.IsNullOrEmpty(code)) throw new ArgumentException("请输入优惠码");
            Coupon coupon = _dal.GetByCode(code.Trim().ToUpperInvariant());
            if (coupon == null) throw new ArgumentException("优惠码不存在");
            if (!coupon.IsActive) throw new ArgumentException("该优惠码已停用");
            if (coupon.ValidFrom.HasValue && DateTime.Now < coupon.ValidFrom.Value)
                throw new ArgumentException("该优惠码尚未生效");
            if (coupon.ValidTo.HasValue && DateTime.Now > coupon.ValidTo.Value)
                throw new ArgumentException("该优惠码已过期");
            if (coupon.MaxUses > 0 && coupon.UsedCount >= coupon.MaxUses)
                throw new ArgumentException("该优惠码已达到使用上限");
            if (orderAmount < coupon.MinOrderAmount)
                throw new ArgumentException("订单满 $" + coupon.MinOrderAmount.ToString("0.00") + " 才可使用该优惠码");
            return coupon;
        }

        public void Save(Coupon coupon)
        {
            if (coupon == null || string.IsNullOrEmpty(coupon.Code)) throw new ArgumentException("请填写优惠码");
            coupon.Code = coupon.Code.Trim().ToUpperInvariant();
            if (coupon.Value <= 0) throw new ArgumentException("优惠值必须大于 0");
            if (coupon.DiscountType == (int)CouponDiscountType.Percentage && coupon.Value > 1)
                throw new ArgumentException("百分比折扣不能超过 100%（如 10% 请填 0.10）");
            _dal.Save(coupon);
        }

        public void Use(int couponId)
        {
            _dal.IncrementUsed(couponId);
        }

        public void Delete(int id)
        {
            _dal.Delete(id);
        }
    }

    /// <summary>站点内容（Banner / 配送 / 询价 / 订阅）业务逻辑</summary>
    public class SiteContentBLL
    {
        private readonly SiteContentDAL _dal = new SiteContentDAL();

        public List<Banner> GetBanners(bool onlyActive) { return _dal.GetBanners(onlyActive); }
        public void SaveBanner(Banner b)
        {
            if (b == null || string.IsNullOrEmpty(b.Title)) throw new ArgumentException("请填写 Banner 标题");
            _dal.SaveBanner(b);
        }
        public void DeleteBanner(int id) { _dal.DeleteBanner(id); }

        public List<ShippingMethod> GetShippingMethods() { return _dal.GetShippingMethods(); }
        public ShippingMethod GetShippingMethod(string code) { return _dal.GetShippingMethod(code); }

        public int SubmitInquiry(string name, string email, string country, string subject, string message)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("请填写姓名");
            if (!StringHelper.IsValidEmail(email)) throw new ArgumentException("请填写有效的邮箱");
            if (string.IsNullOrEmpty(message) || message.Trim().Length < 5)
                throw new ArgumentException("请填写咨询内容（至少 5 个字符）");
            Inquiry inquiry = new Inquiry();
            inquiry.Name = name.Trim();
            inquiry.Email = email.Trim();
            inquiry.Country = country ?? string.Empty;
            inquiry.Subject = subject ?? string.Empty;
            inquiry.Message = message.Trim();
            return _dal.AddInquiry(inquiry);
        }

        public List<Inquiry> GetInquiries(int statusFilter) { return _dal.GetInquiries(statusFilter); }
        public void SetInquiryStatus(int id, int status) { _dal.SetInquiryStatus(id, status); }
        public void DeleteInquiry(int id) { _dal.DeleteInquiry(id); }
        public int GetNewInquiryCount() { return _dal.GetInquiryCount(0); }

        public bool Subscribe(string email)
        {
            if (!StringHelper.IsValidEmail(email)) throw new ArgumentException("请填写有效的邮箱");
            return _dal.Subscribe(email.Trim().ToLowerInvariant());
        }

        public List<NewsletterSubscriber> GetSubscribers() { return _dal.GetSubscribers(); }
    }

    /// <summary>产品问答业务逻辑</summary>
    public class ProductQuestionBLL
    {
        private readonly ProductQuestionDAL _dal = new ProductQuestionDAL();

        public List<ProductQuestion> GetByProduct(int productId)
        {
            return _dal.GetByProduct(productId, (int)QuestionStatus.Approved);
        }

        public List<ProductQuestion> GetPaged(int pageIndex, int pageSize, out int totalCount, int statusFilter)
        {
            return _dal.GetPaged(pageIndex, pageSize, out totalCount, statusFilter);
        }

        /// <summary>前台买家提问（进入待审核，后台回答并审核通过后前台展示）</summary>
        public int Submit(int productId, string name, string email, string country, string question)
        {
            if (productId <= 0) throw new ArgumentException("产品无效");
            if (string.IsNullOrEmpty(name) || name.Trim().Length < 2) throw new ArgumentException("Please enter your name");
            if (string.IsNullOrEmpty(question) || question.Trim().Length < 5) throw new ArgumentException("Please enter your question (at least 5 characters)");
            if (question.Trim().Length > 2000) throw new ArgumentException("Question is too long");
            if (!string.IsNullOrEmpty(email) && !StringHelper.IsValidEmail(email))
                throw new ArgumentException("Please enter a valid email address");

            ProductQuestion q = new ProductQuestion();
            q.ProductId = productId;
            q.CustomerName = HtmlSanitizer.PlainText(name.Trim());
            q.CustomerEmail = string.IsNullOrEmpty(email) ? null : email.Trim();
            q.Country = country == null ? "" : HtmlSanitizer.PlainText(country.Trim());
            q.Question = HtmlSanitizer.PlainText(question.Trim());
            q.Status = (int)QuestionStatus.Pending;
            return _dal.Add(q);
        }

        /// <summary>后台发布虚拟会员问答（含商家回答，直接通过审核）</summary>
        public int PublishVirtual(int productId, int customerId, string question, string answer)
        {
            if (productId <= 0) throw new ArgumentException("请选择商品");
            Customer customer = new CustomerDAL().GetById(customerId);
            if (customer == null || !customer.IsVirtual) throw new ArgumentException("请选择有效的虚拟会员");
            if (string.IsNullOrEmpty(question) || question.Trim().Length < 5) throw new ArgumentException("问题内容至少 5 个字符");
            if (string.IsNullOrEmpty(answer) || answer.Trim().Length < 5) throw new ArgumentException("请填写商家回答（至少 5 个字符）");

            ProductQuestion q = new ProductQuestion();
            q.ProductId = productId;
            q.CustomerId = customer.Id;
            q.CustomerName = customer.Name;
            q.CustomerEmail = customer.Email;
            q.Country = customer.Country;
            q.Question = HtmlSanitizer.PlainText(question.Trim());
            q.Answer = HtmlSanitizer.PlainText(answer.Trim());
            q.Status = (int)QuestionStatus.Approved;
            return _dal.Add(q);
        }

        public void Answer(int id, string answer, int status)
        {
            if (string.IsNullOrEmpty(answer) || answer.Trim().Length < 2) throw new ArgumentException("请填写回答内容");
            _dal.Answer(id, HtmlSanitizer.PlainText(answer.Trim()), status);
        }

        public void SetStatus(int id, int status) { _dal.SetStatus(id, status); }
        public void Delete(int id) { _dal.Delete(id); }
    }
}
