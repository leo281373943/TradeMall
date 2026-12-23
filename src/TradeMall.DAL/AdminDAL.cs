using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>
    /// 管理员数据访问层
    /// </summary>
    public class AdminDAL
    {
        private const string SelectWithRole =
            "SELECT a.Id, a.Username, a.PasswordHash, a.DisplayName, a.RoleId, a.LastLoginOn, a.LastLoginIp, " +
            "a.IsActive, a.CreatedOn, r.Code AS RoleCode, r.Name AS RoleName, r.Permissions AS Permissions " +
            "FROM dbo.Admins a LEFT JOIN dbo.AdminRoles r ON a.RoleId = r.Id ";

        public Admin GetByUsername(string username)
        {
            string sql = SelectWithRole + "WHERE a.Username = @Username AND a.IsActive = 1";
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, SqlHelper.Param("@Username", username)))
            {
                if (reader.Read()) return SqlHelper.ToEntity<Admin>(reader);
            }
            return null;
        }

        public Admin GetById(int id)
        {
            string sql = SelectWithRole + "WHERE a.Id = @Id AND a.IsActive = 1";
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, SqlHelper.Param("@Id", id)))
            {
                if (reader.Read()) return SqlHelper.ToEntity<Admin>(reader);
            }
            return null;
        }

        /// <summary>包含已停用账号，用于后台管理员管理</summary>
        public Admin GetByIdIncludeInactive(int id)
        {
            string sql = SelectWithRole + "WHERE a.Id = @Id";
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, SqlHelper.Param("@Id", id)))
            {
                if (reader.Read()) return SqlHelper.ToEntity<Admin>(reader);
            }
            return null;
        }

        public List<Admin> GetAll()
        {
            List<Admin> list = new List<Admin>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(SelectWithRole + "ORDER BY a.Id"))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Admin>(reader));
            }
            return list;
        }

        public List<Admin> GetByRoleId(int roleId)
        {
            List<Admin> list = new List<Admin>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(SelectWithRole + "WHERE a.RoleId = @RoleId ORDER BY a.Id",
                SqlHelper.Param("@RoleId", roleId)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Admin>(reader));
            }
            return list;
        }

        public bool ExistsUsername(string username, int excludeId)
        {
            string sql = "SELECT COUNT(*) FROM dbo.Admins WHERE Username = @Username AND Id <> @ExcludeId";
            int count = Convert.ToInt32(SqlHelper.ExecuteScalar(sql,
                SqlHelper.Param("@Username", username), SqlHelper.Param("@ExcludeId", excludeId)));
            return count > 0;
        }

        public int Insert(string username, string passwordHash, string displayName, int roleId, bool isActive)
        {
            string sql = "INSERT INTO dbo.Admins (Username, PasswordHash, DisplayName, RoleId, IsActive) " +
                         "VALUES (@Username, @PasswordHash, @DisplayName, @RoleId, @IsActive); SELECT SCOPE_IDENTITY();";
            object id = SqlHelper.ExecuteScalar(sql,
                SqlHelper.Param("@Username", username),
                SqlHelper.Param("@PasswordHash", passwordHash),
                SqlHelper.Param("@DisplayName", displayName),
                SqlHelper.Param("@RoleId", roleId),
                SqlHelper.Param("@IsActive", isActive));
            return Convert.ToInt32(id);
        }

        public void Update(int id, string displayName, int roleId, bool isActive)
        {
            SqlHelper.ExecuteNonQuery(
                "UPDATE dbo.Admins SET DisplayName = @DisplayName, RoleId = @RoleId, IsActive = @IsActive WHERE Id = @Id",
                SqlHelper.Param("@DisplayName", displayName),
                SqlHelper.Param("@RoleId", roleId),
                SqlHelper.Param("@IsActive", isActive),
                SqlHelper.Param("@Id", id));
        }

        public void SetActive(int id, bool isActive)
        {
            SqlHelper.ExecuteNonQuery("UPDATE dbo.Admins SET IsActive = @IsActive WHERE Id = @Id",
                SqlHelper.Param("@IsActive", isActive), SqlHelper.Param("@Id", id));
        }

        public void Delete(int id)
        {
            SqlHelper.ExecuteNonQuery("DELETE FROM dbo.Admins WHERE Id = @Id", SqlHelper.Param("@Id", id));
        }

        public bool ValidateLogin(string username, string passwordHash)
        {
            string sql = "SELECT COUNT(*) FROM dbo.Admins WHERE Username = @Username AND PasswordHash = @PasswordHash AND IsActive = 1";
            int count = System.Convert.ToInt32(SqlHelper.ExecuteScalar(sql,
                SqlHelper.Param("@Username", username), SqlHelper.Param("@PasswordHash", passwordHash)));
            return count > 0;
        }

        /// <summary>旧密码透明升级为 PBKDF2 哈希</summary>
        public void UpdatePasswordHash(int adminId, string newHash)
        {
            SqlHelper.ExecuteNonQuery(
                "UPDATE dbo.Admins SET PasswordHash = @Hash WHERE Id = @Id",
                SqlHelper.Param("@Hash", newHash), SqlHelper.Param("@Id", adminId));
        }

        /// <summary>记录最近登录时间与 IP</summary>
        public void UpdateLastLogin(int adminId, string ip)
        {
            SqlHelper.ExecuteNonQuery(
                "UPDATE dbo.Admins SET LastLoginOn = GETDATE(), LastLoginIp = @Ip WHERE Id = @Id",
                SqlHelper.Param("@Ip", ip), SqlHelper.Param("@Id", adminId));
        }
    }
}
