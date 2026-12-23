using System;
using TradeMall.Common;
using TradeMall.DAL;
using TradeMall.Model;

namespace TradeMall.BLL
{
    /// <summary>
    /// 客户业务逻辑层
    /// </summary>
    public class CustomerBLL
    {
        private readonly CustomerDAL _dal = new CustomerDAL();

        public Customer GetById(int id) { return id > 0 ? _dal.GetById(id) : null; }
        public Customer GetByEmail(string email) { return string.IsNullOrEmpty(email) ? null : _dal.GetByEmail(email); }

        /// <summary>
        /// 使用邮箱注册客户。
        /// 若邮箱已设置密码则拒绝（防止未验密登录已有账号）；
        /// 若仅为游客下单自动建档（空密码），则允许补设密码完成激活并接管历史订单。
        /// </summary>
        public Customer Register(string email, string name, string phone, string country, string password)
        {
            if (!StringHelper.IsValidEmail(email)) throw new ArgumentException("请填写有效的邮箱");
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("请填写姓名");
            if (string.IsNullOrEmpty(password) || password.Length < 6)
                throw new ArgumentException("密码至少 6 位");

            string hash = PasswordHasher.Hash(password);
            Customer existing = _dal.GetByEmail(email);
            if (existing != null)
            {
                if (!string.IsNullOrEmpty(existing.PasswordHash))
                    throw new InvalidOperationException("This email is already registered. Please sign in.");
                _dal.UpdatePassword(existing.Id, hash);
                _dal.UpdateProfile(existing.Id, name, phone ?? string.Empty, country ?? string.Empty);
                return _dal.GetById(existing.Id);
            }

            int id = _dal.GetOrCreate(email, name, phone, country, hash);
            Customer created = _dal.GetById(id);
            if (created != null && string.IsNullOrEmpty(created.PasswordHash))
            {
                // 并发建档竞争：由另一请求先以空密码建档，本请求补设密码
                _dal.UpdatePassword(created.Id, hash);
                created = _dal.GetById(created.Id);
            }
            else if (created != null && created.PasswordHash != hash)
            {
                throw new InvalidOperationException("This email is already registered. Please sign in.");
            }
            return created;
        }

        /// <summary>
        /// 下单时按邮箱归集客户：已存在则复用，不存在则自动建立客户档案（游客订单）。
        /// 这样推荐关系才能稳定绑定到具体客户，佣金统计不会出现空客户。
        /// </summary>
        public Customer EnsureForOrder(string email, string name, string phone, string country)
        {
            if (!StringHelper.IsValidEmail(email)) return null;
            Customer existing = _dal.GetByEmail(email);
            if (existing != null) return existing;
            int id = _dal.GetOrCreate(email, name ?? string.Empty, phone ?? string.Empty,
                country ?? string.Empty, string.Empty);
            return _dal.GetById(id);
        }

        public void UpdateLastOrder(int customerId)
        {
            _dal.UpdateLastOrder(customerId);
        }

        /// <summary>更新客户资料；邮箱保持唯一不变</summary>
        public void UpdateProfile(int customerId, string name, string phone, string country)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("请填写姓名");
            _dal.UpdateProfile(customerId, name, phone ?? string.Empty, country ?? string.Empty);
        }

        /// <summary>修改客户密码</summary>
        public void ChangePassword(int customerId, string oldPassword, string newPassword)
        {
            Customer customer = _dal.GetById(customerId);
            if (customer == null) throw new ArgumentException("客户不存在");
            if (!VerifyPassword(customer, oldPassword)) throw new ArgumentException("原密码不正确");
            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
                throw new ArgumentException("新密码至少 6 位");
            _dal.UpdatePassword(customerId, PasswordHasher.Hash(newPassword));
        }

        /// <summary>校验客户密码；历史明文账号在校验通过后透明升级为 PBKDF2</summary>
        public bool VerifyPassword(Customer customer, string password)
        {
            if (customer == null || string.IsNullOrEmpty(customer.PasswordHash)) return false;
            if (password == null) return false;
            if (!PasswordHasher.Verify(password, customer.PasswordHash)) return false;
            if (PasswordHasher.NeedsUpgrade(customer.PasswordHash))
                _dal.UpdatePassword(customer.Id, PasswordHasher.Hash(password));
            return true;
        }
    }
}
