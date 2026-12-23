using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Text;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>后台审计日志数据访问层</summary>
    public class AdminAuditDAL
    {
        public void Insert(AdminAuditLog log)
        {
            if (log == null) return;
            string sql = @"INSERT INTO dbo.AdminAuditLogs
                (AdminId, AdminUsername, Module, Action, Method, Target, Detail, IpAddress, UserAgent, Result, CreatedOn)
                VALUES (@AdminId, @AdminUsername, @Module, @Action, @Method, @Target, @Detail, @IpAddress, @UserAgent, @Result, @CreatedOn)";
            SqlHelper.ExecuteNonQuery(sql,
                SqlHelper.Param("@AdminId", log.AdminId),
                SqlHelper.Param("@AdminUsername", log.AdminUsername),
                SqlHelper.Param("@Module", log.Module),
                SqlHelper.Param("@Action", log.Action),
                SqlHelper.Param("@Method", log.Method),
                SqlHelper.Param("@Target", log.Target),
                SqlHelper.Param("@Detail", log.Detail),
                SqlHelper.Param("@IpAddress", log.IpAddress),
                SqlHelper.Param("@UserAgent", log.UserAgent),
                SqlHelper.Param("@Result", log.Result),
                SqlHelper.Param("@CreatedOn", log.CreatedOn == DateTime.MinValue ? DateTime.Now : log.CreatedOn));
        }

        public List<AdminAuditLog> GetPaged(int pageIndex, int pageSize, out int totalCount,
            string module, string result, string keyword, DateTime? from, DateTime? to)
        {
            if (pageIndex < 1) pageIndex = 1;
            if (pageSize < 1) pageSize = 20;

            StringBuilder where = new StringBuilder(" WHERE 1=1 ");
            if (!string.IsNullOrEmpty(module))
            {
                where.Append(" AND Module = @Module ");
            }
            if (!string.IsNullOrEmpty(result))
            {
                where.Append(" AND Result = @Result ");
            }
            if (!string.IsNullOrEmpty(keyword))
            {
                where.Append(" AND (AdminUsername LIKE @Kw OR Action LIKE @Kw OR Detail LIKE @Kw OR Target LIKE @Kw) ");
            }
            if (from.HasValue)
            {
                where.Append(" AND CreatedOn >= @From ");
            }
            if (to.HasValue)
            {
                where.Append(" AND CreatedOn < @To ");
            }

            string w = where.ToString();
            // 每次查询使用独立的 SqlParameter 实例，避免同一参数被重复加入不同 SqlParameterCollection
            totalCount = System.Convert.ToInt32(SqlHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.AdminAuditLogs " + w, BuildParams(module, result, keyword, from, to)));

            string sql = @"SELECT * FROM (
                SELECT ROW_NUMBER() OVER (ORDER BY Id DESC) AS rn, * FROM dbo.AdminAuditLogs " + w + @"
            ) AS t WHERE t.rn > @Start AND t.rn <= @End ORDER BY t.rn";
            List<SqlParameter> pageParams = new List<SqlParameter>(BuildParams(module, result, keyword, from, to));
            pageParams.Add(SqlHelper.Param("@Start", (pageIndex - 1) * pageSize));
            pageParams.Add(SqlHelper.Param("@End", pageIndex * pageSize));

            List<AdminAuditLog> list = new List<AdminAuditLog>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, pageParams.ToArray()))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<AdminAuditLog>(reader));
            }
            return list;
        }

        private static SqlParameter[] BuildParams(string module, string result, string keyword,
            DateTime? from, DateTime? to)
        {
            List<SqlParameter> ps = new List<SqlParameter>();
            if (!string.IsNullOrEmpty(module)) ps.Add(SqlHelper.Param("@Module", module));
            if (!string.IsNullOrEmpty(result)) ps.Add(SqlHelper.Param("@Result", result));
            if (!string.IsNullOrEmpty(keyword)) ps.Add(SqlHelper.Param("@Kw", "%" + keyword.Trim() + "%"));
            if (from.HasValue) ps.Add(SqlHelper.Param("@From", from.Value.Date));
            if (to.HasValue) ps.Add(SqlHelper.Param("@To", to.Value.Date.AddDays(1)));
            return ps.ToArray();
        }

        public List<string> GetModules()
        {
            List<string> list = new List<string>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                "SELECT DISTINCT Module FROM dbo.AdminAuditLogs ORDER BY Module"))
            {
                while (reader.Read()) list.Add(reader.GetString(0));
            }
            return list;
        }
    }
}
