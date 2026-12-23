using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>后台管理员角色数据访问层</summary>
    public class AdminRoleDAL
    {
        private const string SelectWithCount =
            "SELECT r.Id, r.Name, r.Code, r.Description, r.Permissions, r.IsSystem, r.IsActive, r.CreatedOn, " +
            "ISNULL(c.Cnt, 0) AS AdminCount FROM dbo.AdminRoles r " +
            "LEFT JOIN (SELECT RoleId, COUNT(*) AS Cnt FROM dbo.Admins GROUP BY RoleId) c ON r.Id = c.RoleId ";

        public List<AdminRole> GetAll()
        {
            List<AdminRole> list = new List<AdminRole>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(SelectWithCount + "ORDER BY r.IsSystem DESC, r.Id"))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<AdminRole>(reader));
            }
            return list;
        }

        public List<AdminRole> GetActive()
        {
            List<AdminRole> list = new List<AdminRole>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(SelectWithCount + "WHERE r.IsActive = 1 ORDER BY r.Id"))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<AdminRole>(reader));
            }
            return list;
        }

        public AdminRole GetById(int id)
        {
            string sql = SelectWithCount + "WHERE r.Id = @Id";
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, SqlHelper.Param("@Id", id)))
            {
                if (reader.Read()) return SqlHelper.ToEntity<AdminRole>(reader);
            }
            return null;
        }

        public AdminRole GetByCode(string code)
        {
            string sql = SelectWithCount + "WHERE r.Code = @Code";
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, SqlHelper.Param("@Code", code)))
            {
                if (reader.Read()) return SqlHelper.ToEntity<AdminRole>(reader);
            }
            return null;
        }

        public bool ExistsName(string name, int excludeId)
        {
            string sql = "SELECT COUNT(*) FROM dbo.AdminRoles WHERE Name = @Name AND Id <> @ExcludeId";
            int count = Convert.ToInt32(SqlHelper.ExecuteScalar(sql,
                SqlHelper.Param("@Name", name), SqlHelper.Param("@ExcludeId", excludeId)));
            return count > 0;
        }

        public bool ExistsCode(string code, int excludeId)
        {
            string sql = "SELECT COUNT(*) FROM dbo.AdminRoles WHERE Code = @Code AND Id <> @ExcludeId";
            int count = Convert.ToInt32(SqlHelper.ExecuteScalar(sql,
                SqlHelper.Param("@Code", code), SqlHelper.Param("@ExcludeId", excludeId)));
            return count > 0;
        }

        public int Insert(string name, string code, string description, string permissions, bool isActive)
        {
            string sql = "INSERT INTO dbo.AdminRoles (Name, Code, Description, Permissions, IsSystem, IsActive) " +
                         "VALUES (@Name, @Code, @Description, @Permissions, 0, @IsActive); SELECT SCOPE_IDENTITY();";
            object id = SqlHelper.ExecuteScalar(sql,
                SqlHelper.Param("@Name", name),
                SqlHelper.Param("@Code", code),
                SqlHelper.Param("@Description", description),
                SqlHelper.Param("@Permissions", permissions),
                SqlHelper.Param("@IsActive", isActive));
            return Convert.ToInt32(id);
        }

        public void Update(int id, string name, string description, string permissions, bool isActive)
        {
            SqlHelper.ExecuteNonQuery(
                "UPDATE dbo.AdminRoles SET Name = @Name, Description = @Description, Permissions = @Permissions, IsActive = @IsActive WHERE Id = @Id",
                SqlHelper.Param("@Name", name),
                SqlHelper.Param("@Description", description),
                SqlHelper.Param("@Permissions", permissions),
                SqlHelper.Param("@IsActive", isActive),
                SqlHelper.Param("@Id", id));
        }

        public void SetActive(int id, bool isActive)
        {
            SqlHelper.ExecuteNonQuery("UPDATE dbo.AdminRoles SET IsActive = @IsActive WHERE Id = @Id",
                SqlHelper.Param("@IsActive", isActive), SqlHelper.Param("@Id", id));
        }

        public void Delete(int id)
        {
            SqlHelper.ExecuteNonQuery("DELETE FROM dbo.AdminRoles WHERE Id = @Id", SqlHelper.Param("@Id", id));
        }

        public int CountActiveSuperAdmins()
        {
            string sql = "SELECT COUNT(*) FROM dbo.Admins a INNER JOIN dbo.AdminRoles r ON a.RoleId = r.Id " +
                         "WHERE a.IsActive = 1 AND r.IsActive = 1 AND r.Code = N'superadmin'";
            return Convert.ToInt32(SqlHelper.ExecuteScalar(sql));
        }
    }
}
