using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Reflection;

namespace TradeMall.Common
{
    /// <summary>
    /// ADO.NET 数据访问辅助类（兼容 .NET Framework 3.5）
    /// </summary>
    public static class SqlHelper
    {
        public static string ConnectionString { get { return AppConfig.ConnectionString; } }

        public static SqlParameter Param(string name, object value)
        {
            return new SqlParameter(name, value ?? DBNull.Value);
        }

        public static SqlParameter Param(string name, SqlDbType type, object value)
        {
            SqlParameter p = new SqlParameter(name, type);
            p.Value = value ?? DBNull.Value;
            return p;
        }

        /// <summary>向命令添加参数，自动忽略 null 元素（兼容条件传参写法）</summary>
        private static void AddParameters(SqlParameterCollection collection, SqlParameter[] parameters)
        {
            if (parameters == null) return;
            foreach (SqlParameter parameter in parameters)
            {
                if (parameter != null) collection.Add(parameter);
            }
        }

        public static int ExecuteNonQuery(string sql, params SqlParameter[] parameters)
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                AddParameters(cmd.Parameters, parameters);
                conn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        public static object ExecuteScalar(string sql, params SqlParameter[] parameters)
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                AddParameters(cmd.Parameters, parameters);
                conn.Open();
                return cmd.ExecuteScalar();
            }
        }

        public static SqlDataReader ExecuteReader(string sql, params SqlParameter[] parameters)
        {
            SqlConnection conn = new SqlConnection(ConnectionString);
            SqlCommand cmd = new SqlCommand(sql, conn);
            AddParameters(cmd.Parameters, parameters);
            conn.Open();
            return cmd.ExecuteReader(CommandBehavior.CloseConnection);
        }

        public static DataTable ExecuteDataTable(string sql, params SqlParameter[] parameters)
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            using (SqlDataAdapter adapter = new SqlDataAdapter(sql, conn))
            {
                AddParameters(adapter.SelectCommand.Parameters, parameters);
                DataTable table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        /// <summary>
        /// 执行事务：多个 SQL 语句（每条语句可带参数）作为一个原子操作
        /// </summary>
        public static void ExecuteTransaction(List<SqlCommand> commands)
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                SqlTransaction tran = conn.BeginTransaction();
                try
                {
                    foreach (SqlCommand cmd in commands)
                    {
                        cmd.Connection = conn;
                        cmd.Transaction = tran;
                        cmd.ExecuteNonQuery();
                    }
                    tran.Commit();
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            }
        }

        /// <summary>
        /// 将 SqlDataReader 当前行映射为实体对象（列名与属性名一致）
        /// 支持 int / decimal / bool / DateTime / Nullable&lt;T&gt; / string
        /// </summary>
        public static T ToEntity<T>(SqlDataReader reader) where T : new()
        {
            T entity = new T();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                string column = reader.GetName(i);
                PropertyInfo property = typeof(T).GetProperty(column);
                if (property == null || !property.CanWrite) continue;
                if (reader.IsDBNull(i)) continue;

                Type target = property.PropertyType;
                Type underlying = Nullable.GetUnderlyingType(target);
                if (underlying != null) target = underlying;

                object value = reader.GetValue(i);
                if (target == typeof(string)) value = value.ToString();
                else if (target == typeof(int)) value = Convert.ToInt32(value);
                else if (target == typeof(decimal)) value = Convert.ToDecimal(value);
                else if (target == typeof(bool)) value = Convert.ToBoolean(value);
                else if (target == typeof(DateTime)) value = Convert.ToDateTime(value);
                else if (target == typeof(long)) value = Convert.ToInt64(value);

                property.SetValue(entity, value, null);
            }
            return entity;
        }
    }
}
