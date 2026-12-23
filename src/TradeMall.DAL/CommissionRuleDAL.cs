using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>
    /// 佣金规则数据访问层
    /// </summary>
    public class CommissionRuleDAL
    {
        public List<CommissionRule> GetAll()
        {
            List<CommissionRule> list = new List<CommissionRule>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                "SELECT * FROM dbo.CommissionRules ORDER BY Priority DESC, Id DESC"))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<CommissionRule>(reader));
            }
            return list;
        }

        /// <summary>
        /// 在当前生效的规则中按固定作用域层级匹配：分销商专属 > 产品 > 分类 > 全局，
        /// 同层再按 Priority DESC、Id DESC 取最高优先级。
        /// 专属规则必须 Scope == Distributor 且 DistributorId 命中才生效。
        /// </summary>
        public CommissionRule Match(int distributorId, int categoryId, int productId)
        {
            List<CommissionRule> rules = new List<CommissionRule>();
            string sql = @"SELECT * FROM dbo.CommissionRules
                           WHERE IsActive = 1
                             AND (EffectiveFrom IS NULL OR EffectiveFrom <= GETDATE())
                             AND (EffectiveTo IS NULL OR EffectiveTo >= GETDATE())
                           ORDER BY Priority DESC, Id DESC";
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql))
            {
                while (reader.Read()) rules.Add(SqlHelper.ToEntity<CommissionRule>(reader));
            }

            // 1) 分销商专属
            foreach (CommissionRule rule in rules)
            {
                if (rule.Scope == (int)CommissionScope.Distributor &&
                    rule.DistributorId.HasValue && rule.DistributorId.Value == distributorId)
                    return rule;
            }
            // 2) 产品专属
            foreach (CommissionRule rule in rules)
            {
                if (rule.Scope == (int)CommissionScope.Product && rule.TargetId == productId)
                    return rule;
            }
            // 3) 分类专属
            foreach (CommissionRule rule in rules)
            {
                if (rule.Scope == (int)CommissionScope.Category && rule.TargetId == categoryId)
                    return rule;
            }
            // 4) 全局
            foreach (CommissionRule rule in rules)
            {
                if (rule.Scope == (int)CommissionScope.Global) return rule;
            }
            return null;
        }

        public CommissionRule GetById(int id)
        {
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                "SELECT * FROM dbo.CommissionRules WHERE Id = @Id", SqlHelper.Param("@Id", id)))
            {
                if (reader.Read()) return SqlHelper.ToEntity<CommissionRule>(reader);
            }
            return null;
        }

        public void Save(CommissionRule rule)
        {
            if (rule.Id > 0)
            {
                SqlHelper.ExecuteNonQuery(@"UPDATE dbo.CommissionRules SET
                    Name=@Name, Scope=@Scope, TargetId=@TargetId, DistributorId=@DistributorId,
                    CommissionType=@Type, CommissionValue=@Value, MaxCommission=@Max,
                    Priority=@Priority, IsActive=@Active, EffectiveFrom=@From, EffectiveTo=@To
                    WHERE Id=@Id",
                    SqlHelper.Param("@Id", rule.Id),
                    SqlHelper.Param("@Name", rule.Name),
                    SqlHelper.Param("@Scope", rule.Scope),
                    SqlHelper.Param("@TargetId", rule.TargetId),
                    SqlHelper.Param("@DistributorId", rule.DistributorId),
                    SqlHelper.Param("@Type", rule.CommissionType),
                    SqlHelper.Param("@Value", rule.CommissionValue),
                    SqlHelper.Param("@Max", rule.MaxCommission),
                    SqlHelper.Param("@Priority", rule.Priority),
                    SqlHelper.Param("@Active", rule.IsActive),
                    SqlHelper.Param("@From", rule.EffectiveFrom),
                    SqlHelper.Param("@To", rule.EffectiveTo));
            }
            else
            {
                SqlHelper.ExecuteNonQuery(@"INSERT INTO dbo.CommissionRules
                    (Name, Scope, TargetId, DistributorId, CommissionType, CommissionValue,
                     MaxCommission, Priority, IsActive, EffectiveFrom, EffectiveTo, CreatedOn)
                    VALUES (@Name, @Scope, @TargetId, @DistributorId, @Type, @Value,
                            @Max, @Priority, @Active, @From, @To, GETDATE())",
                    SqlHelper.Param("@Name", rule.Name),
                    SqlHelper.Param("@Scope", rule.Scope),
                    SqlHelper.Param("@TargetId", rule.TargetId),
                    SqlHelper.Param("@DistributorId", rule.DistributorId),
                    SqlHelper.Param("@Type", rule.CommissionType),
                    SqlHelper.Param("@Value", rule.CommissionValue),
                    SqlHelper.Param("@Max", rule.MaxCommission),
                    SqlHelper.Param("@Priority", rule.Priority),
                    SqlHelper.Param("@Active", rule.IsActive),
                    SqlHelper.Param("@From", rule.EffectiveFrom),
                    SqlHelper.Param("@To", rule.EffectiveTo));
            }
        }

        public void Delete(int id)
        {
            SqlHelper.ExecuteNonQuery("DELETE FROM dbo.CommissionRules WHERE Id = @Id",
                SqlHelper.Param("@Id", id));
        }
    }
}
