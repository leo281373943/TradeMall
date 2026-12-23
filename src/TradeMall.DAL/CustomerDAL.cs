using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>
    /// 客户数据访问层
    /// </summary>
    public class CustomerDAL
    {
        public Customer GetById(int id)
        {
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                "SELECT * FROM dbo.Customers WHERE Id = @Id", SqlHelper.Param("@Id", id)))
            {
                if (reader.Read()) return SqlHelper.ToEntity<Customer>(reader);
            }
            return null;
        }

        public Customer GetByEmail(string email)
        {
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                "SELECT * FROM dbo.Customers WHERE Email = @Email", SqlHelper.Param("@Email", email)))
            {
                if (reader.Read()) return SqlHelper.ToEntity<Customer>(reader);
            }
            return null;
        }

        /// <summary>
        /// 按邮箱获取客户，不存在时创建；返回客户 Id
        /// </summary>
        public int GetOrCreate(string email, string name, string phone, string country, string passwordHash)
        {
            Customer customer = GetByEmail(email);
            if (customer != null) return customer.Id;

            string sql = @"INSERT INTO dbo.Customers (Email, Name, Phone, Country, PasswordHash, IsActive)
                           VALUES (@Email, @Name, @Phone, @Country, @Hash, 1);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";
            try
            {
                return System.Convert.ToInt32(SqlHelper.ExecuteScalar(sql,
                    SqlHelper.Param("@Email", email),
                    SqlHelper.Param("@Name", name),
                    SqlHelper.Param("@Phone", phone),
                    SqlHelper.Param("@Country", country),
                    SqlHelper.Param("@Hash", passwordHash)));
            }
            catch (SqlException ex)
            {
                // 并发注册同一邮箱时命中唯一索引，回退为查询已有客户，避免直接报错
                if (ex.Number != 2601 && ex.Number != 2627) throw;
                customer = GetByEmail(email);
                if (customer == null) throw;
                return customer.Id;
            }
        }

        /// <summary>新增运营虚拟会员（PasswordHash 为 NULL，不可登录前台）</summary>
        public int AddVirtual(string email, string name, string country)
        {
            string sql = @"INSERT INTO dbo.Customers
                (Email, Name, Phone, Country, PasswordHash, IsActive, IsVirtual, CreatedOn, LevelId, PointsBalance, TotalSpent)
                VALUES (@Email, @Name, NULL, @Country, NULL, 1, 1, GETDATE(), 1, 0, 0);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return System.Convert.ToInt32(SqlHelper.ExecuteScalar(sql,
                SqlHelper.Param("@Email", email),
                SqlHelper.Param("@Name", name),
                SqlHelper.Param("@Country", country)));
        }

        /// <summary>获取全部虚拟会员（按 Id 倒序）</summary>
        public List<Customer> GetVirtuals()
        {
            List<Customer> list = new List<Customer>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                "SELECT * FROM dbo.Customers WHERE IsVirtual = 1 ORDER BY Id DESC"))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Customer>(reader));
            }
            return list;
        }

        /// <summary>删除虚拟会员：保留其已发布的评价与问答，仅解除发布者关联</summary>
        public void DeleteVirtual(int id)
        {
            SqlHelper.ExecuteNonQuery(
                "UPDATE dbo.ProductReviews SET CustomerId = NULL WHERE CustomerId = @Id;" +
                "UPDATE dbo.ProductQuestions SET CustomerId = NULL WHERE CustomerId = @Id;" +
                "DELETE FROM dbo.Customers WHERE Id = @Id AND IsVirtual = 1",
                SqlHelper.Param("@Id", id));
        }

        public void UpdateLastOrder(int customerId)
        {
            SqlHelper.ExecuteNonQuery(
                "UPDATE dbo.Customers SET LastOrderOn = GETDATE() WHERE Id = @Id",
                SqlHelper.Param("@Id", customerId));
        }

        /// <summary>更新客户资料（姓名、电话、国家）</summary>
        public void UpdateProfile(int id, string name, string phone, string country)
        {
            SqlHelper.ExecuteNonQuery(
                "UPDATE dbo.Customers SET Name = @Name, Phone = @Phone, Country = @Country WHERE Id = @Id",
                SqlHelper.Param("@Id", id),
                SqlHelper.Param("@Name", name),
                SqlHelper.Param("@Phone", phone),
                SqlHelper.Param("@Country", country));
        }

        /// <summary>修改密码（按 Base64 哈希存储）</summary>
        public void UpdatePassword(int id, string passwordHash)
        {
            SqlHelper.ExecuteNonQuery(
                "UPDATE dbo.Customers SET PasswordHash = @Hash WHERE Id = @Id",
                SqlHelper.Param("@Id", id),
                SqlHelper.Param("@Hash", passwordHash));
        }
    }
}
