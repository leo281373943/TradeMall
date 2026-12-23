using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>
    /// 系统参数数据访问层：佣金比例、提现门槛等后台可配置项
    /// </summary>
    public class SettingDAL
    {
        public List<Setting> GetAll()
        {
            List<Setting> list = new List<Setting>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader("SELECT * FROM dbo.Settings ORDER BY Id"))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Setting>(reader));
            }
            return list;
        }

        public string GetValue(string key, string defaultValue)
        {
            object value = SqlHelper.ExecuteScalar(
                "SELECT SettingValue FROM dbo.Settings WHERE SettingKey = @Key",
                SqlHelper.Param("@Key", key));
            return value == null || value == DBNull.Value ? defaultValue : value.ToString();
        }

        public decimal GetDecimal(string key, decimal defaultValue)
        {
            decimal result;
            if (decimal.TryParse(GetValue(key, string.Empty), out result)) return result;
            return defaultValue;
        }

        public int GetInt(string key, int defaultValue)
        {
            int result;
            if (int.TryParse(GetValue(key, string.Empty), out result)) return result;
            return defaultValue;
        }

        public void SetValue(string key, string value, string description)
        {
            string sql = @"IF EXISTS (SELECT 1 FROM dbo.Settings WHERE SettingKey = @Key)
                           UPDATE dbo.Settings SET SettingValue = @Value, Description = @Desc, UpdatedOn = GETDATE() WHERE SettingKey = @Key
                           ELSE INSERT INTO dbo.Settings (SettingKey, SettingValue, Description) VALUES (@Key, @Value, @Desc)";
            SqlHelper.ExecuteNonQuery(sql,
                SqlHelper.Param("@Key", key),
                SqlHelper.Param("@Value", value),
                SqlHelper.Param("@Desc", description));
        }
    }
}
