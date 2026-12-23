using System.Collections.Generic;
using TradeMall.DAL;
using TradeMall.Model;

namespace TradeMall.BLL
{
    /// <summary>
    /// 分类业务逻辑层
    /// </summary>
    public class CategoryBLL
    {
        private readonly CategoryDAL _dal = new CategoryDAL();

        public List<Category> GetAll(bool onlyActive)
        {
            return _dal.GetAll(onlyActive);
        }

        public List<Category> GetRootCategories()
        {
            List<Category> all = _dal.GetAll(true);
            List<Category> roots = new List<Category>();
            foreach (Category c in all)
            {
                if (c.ParentId == 0) roots.Add(c);
            }
            return roots;
        }

        public Category GetById(int id)
        {
            return id > 0 ? _dal.GetById(id) : null;
        }

        public Category GetBySlug(string slug)
        {
            return string.IsNullOrEmpty(slug) ? null : _dal.GetBySlug(slug);
        }
    }
}
