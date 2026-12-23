using System;

namespace TradeMall.Model
{
    /// <summary>
    /// 系统参数（佣金比例、提现门槛等后台可配置项）
    /// </summary>
    public class Setting
    {
        public int Id { get; set; }
        public string SettingKey { get; set; }
        public string SettingValue { get; set; }
        public string Description { get; set; }
        public DateTime UpdatedOn { get; set; }
    }
}
