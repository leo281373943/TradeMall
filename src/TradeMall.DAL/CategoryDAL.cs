using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>
    /// 分类数据访问层
    /// </summary>
    public class CategoryDAL
    {
        public List<Category> GetAll(bool onlyActive)
        {
            string sql = "SELECT * FROM dbo.Categories ";
            if (onlyActive) sql += "WHERE IsActive = 1 ";
            sql += "ORDER BY SortOrder, Id";

            List<Category> list = new List<Category>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Category>(reader));
            }
            return list;
        }

        public Category GetById(int id)
        {
            string sql = "SELECT * FROM dbo.Categories WHERE Id = @Id";
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, SqlHelper.Param("@Id", id)))
            {
                if (reader.Read()) return SqlHelper.ToEntity<Category>(reader);
            }
            return null;
        }

        public Category GetBySlug(string slug)
        {
            string sql = "SELECT * FROM dbo.Categories WHERE Slug = @Slug AND IsActive = 1";
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, SqlHelper.Param("@Slug", slug)))
            {
                if (reader.Read()) return SqlHelper.ToEntity<Category>(reader);
            }
            return null;
        }

        public int Insert(Category c)
        {
            string sql = @"INSERT INTO dbo.Categories (ParentId, Name, Slug, Description, SortOrder, IsActive, MetaTitle, MetaDescription, MetaKeywords, CreatedOn)
                           VALUES (@ParentId, @Name, @Slug, @Description, @SortOrder, @IsActive, @MetaTitle, @MetaDescription, @MetaKeywords, GETDATE());
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return System.Convert.ToInt32(SqlHelper.ExecuteScalar(sql,
                SqlHelper.Param("@ParentId", c.ParentId), SqlHelper.Param("@Name", c.Name),
                SqlHelper.Param("@Slug", c.Slug), SqlHelper.Param("@Description", c.Description),
                SqlHelper.Param("@SortOrder", c.SortOrder), SqlHelper.Param("@IsActive", c.IsActive),
                SqlHelper.Param("@MetaTitle", c.Name), SqlHelper.Param("@MetaDescription", c.Description),
                SqlHelper.Param("@MetaKeywords", c.Name)));
        }

        public void Update(Category c)
        {
            string sql = @"UPDATE dbo.Categories SET ParentId=@ParentId, Name=@Name, Slug=@Slug,
                           Description=@Description, IsActive=@IsActive WHERE Id=@Id";
            SqlHelper.ExecuteNonQuery(sql,
                SqlHelper.Param("@Id", c.Id), SqlHelper.Param("@ParentId", c.ParentId),
                SqlHelper.Param("@Name", c.Name), SqlHelper.Param("@Slug", c.Slug),
                SqlHelper.Param("@Description", c.Description), SqlHelper.Param("@IsActive", c.IsActive));
        }

        public void Delete(int id)
        {
            SqlHelper.ExecuteNonQuery("DELETE FROM dbo.Categories WHERE Id = @Id", SqlHelper.Param("@Id", id));
        }
    }
}
