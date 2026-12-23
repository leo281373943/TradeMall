using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TradeMall.Common;
using TradeMall.DAL;
using TradeMall.Model;

namespace TradeMall.BLL
{
    /// <summary>
    /// 管理员业务逻辑层
    /// </summary>
    public class AdminBLL
    {
        private readonly AdminDAL _dal = new AdminDAL();
        private readonly AdminRoleDAL _roleDal = new AdminRoleDAL();

        public bool Login(string username, string password, out Admin admin)
        {
            admin = null;
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password)) return false;
            Admin found = _dal.GetByUsername(username);
            if (found == null || !PasswordHasher.Verify(password, found.PasswordHash)) return false;
            // 角色被停用则禁止登录
            if (string.IsNullOrEmpty(found.Permissions)) return false;
            if (PasswordHasher.NeedsUpgrade(found.PasswordHash))
            {
                _dal.UpdatePasswordHash(found.Id, PasswordHasher.Hash(password));
                found.PasswordHash = _dal.GetByUsername(username).PasswordHash;
            }
            admin = found;
            return true;
        }

        public Admin GetById(int id)
        {
            return _dal.GetById(id);
        }

        public Admin GetByIdIncludeInactive(int id)
        {
            return _dal.GetByIdIncludeInactive(id);
        }

        public List<Admin> GetAll()
        {
            return _dal.GetAll();
        }

        public void UpdateLastLogin(int adminId, string ip)
        {
            _dal.UpdateLastLogin(adminId, ip);
        }

        /// <summary>修改后台管理员密码：校验原密码、新密码复杂性及不可与原密码相同，成功后以 PBKDF2 存储</summary>
        public bool ChangePassword(int adminId, string oldPassword, string newPassword, string confirmPassword, out string error)
        {
            error = null;
            Admin admin = _dal.GetById(adminId);
            if (admin == null) { error = "管理员账号不存在或已停用"; return false; }
            if (string.IsNullOrEmpty(oldPassword) || !PasswordHasher.Verify(oldPassword, admin.PasswordHash))
            {
                error = "原密码不正确";
                return false;
            }
            if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
            {
                error = "两次输入的新密码不一致";
                return false;
            }
            string policyError;
            if (!PasswordPolicy.Validate(newPassword, admin.Username, out policyError))
            {
                error = policyError;
                return false;
            }
            if (PasswordHasher.Verify(newPassword, admin.PasswordHash))
            {
                error = "新密码不能与原密码相同";
                return false;
            }
            _dal.UpdatePasswordHash(adminId, PasswordHasher.Hash(newPassword));
            return true;
        }

        /// <summary>新增或编辑管理员账号；密码新增必填、编辑可不填；含超级管理员安全底座校验</summary>
        public bool SaveAdmin(int id, string username, string displayName, int roleId, bool isActive,
            string password, string confirmPassword, int currentAdminId, out string error)
        {
            error = null;
            username = (username ?? "").Trim();
            displayName = (displayName ?? "").Trim();
            if (string.IsNullOrEmpty(displayName)) displayName = username;

            Admin target = id > 0 ? _dal.GetByIdIncludeInactive(id) : null;
            if (id > 0 && target == null) { error = "管理员账号不存在"; return false; }

            if (id == 0)
            {
                if (username.Length < 3 || username.Length > 50 || !Regex.IsMatch(username, @"^[A-Za-z0-9_.\-]+$"))
                {
                    error = "登录用户名须为 3-50 位字母、数字、下划线、点或连字符";
                    return false;
                }
                if (_dal.ExistsUsername(username, 0)) { error = "登录用户名已存在"; return false; }
            }
            if (displayName.Length > 100) { error = "显示名称不能超过 100 个字符"; return false; }

            AdminRole role = _roleDal.GetById(roleId);
            if (role == null || !role.IsActive) { error = "请选择有效的管理员角色"; return false; }

            bool hasPassword = !string.IsNullOrEmpty(password);
            if (id == 0 || hasPassword)
            {
                if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
                {
                    error = "两次输入的密码不一致";
                    return false;
                }
                string policyError;
                if (!PasswordPolicy.Validate(password, username, out policyError))
                {
                    error = policyError;
                    return false;
                }
            }

            if (id > 0 && id == currentAdminId && !isActive)
            {
                error = "不能停用当前登录的账号";
                return false;
            }

            string guardError;
            if (!CheckSuperAdminGuard(target, isActive, role, out guardError))
            {
                error = guardError;
                return false;
            }

            if (id > 0)
            {
                _dal.Update(id, displayName, roleId, isActive);
                if (hasPassword) _dal.UpdatePasswordHash(id, PasswordHasher.Hash(password));
            }
            else
            {
                _dal.Insert(username, PasswordHasher.Hash(password), displayName, roleId, isActive);
            }
            return true;
        }

        public bool ToggleAdmin(int id, bool isActive, int currentAdminId, out string error)
        {
            error = null;
            Admin target = _dal.GetByIdIncludeInactive(id);
            if (target == null) { error = "管理员账号不存在"; return false; }
            if (id == currentAdminId && !isActive) { error = "不能停用当前登录的账号"; return false; }
            AdminRole role = _roleDal.GetById(target.RoleId ?? 0);
            string guardError;
            if (isActive && (role == null || !role.IsActive))
            {
                error = "该账号所属角色已停用，请先为其分配有效角色";
                return false;
            }
            if (!CheckSuperAdminGuard(target, isActive, role, out guardError))
            {
                error = guardError;
                return false;
            }
            _dal.SetActive(id, isActive);
            return true;
        }

        public bool ResetPassword(int id, string newPassword, string confirmPassword, out string error)
        {
            error = null;
            Admin target = _dal.GetByIdIncludeInactive(id);
            if (target == null) { error = "管理员账号不存在"; return false; }
            if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
            {
                error = "两次输入的密码不一致";
                return false;
            }
            string policyError;
            if (!PasswordPolicy.Validate(newPassword, target.Username, out policyError))
            {
                error = policyError;
                return false;
            }
            _dal.UpdatePasswordHash(id, PasswordHasher.Hash(newPassword));
            return true;
        }

        public bool DeleteAdmin(int id, int currentAdminId, out string error)
        {
            error = null;
            Admin target = _dal.GetByIdIncludeInactive(id);
            if (target == null) { error = "管理员账号不存在"; return false; }
            if (id == currentAdminId) { error = "不能删除当前登录的账号"; return false; }
            AdminRole role = _roleDal.GetById(target.RoleId ?? 0);
            string guardError;
            if (!CheckSuperAdminGuard(target, false, role, out guardError))
            {
                error = guardError;
                return false;
            }
            _dal.Delete(id);
            return true;
        }

        /// <summary>保证系统始终至少保留一个启用中的超级管理员</summary>
        private bool CheckSuperAdminGuard(Admin target, bool targetWillBeActive, AdminRole targetRole, out string error)
        {
            error = null;
            if (target == null || !target.IsActive) return true;
            AdminRole currentRole = _roleDal.GetById(target.RoleId ?? 0);
            bool wasSuper = currentRole != null && currentRole.Code == "superadmin";
            bool willBeSuper = targetWillBeActive && targetRole != null && targetRole.Code == "superadmin";
            if (wasSuper && !willBeSuper && _roleDal.CountActiveSuperAdmins() <= 1)
            {
                error = "系统至少须保留一个启用中的超级管理员，无法停用或降级当前账号";
                return false;
            }
            return true;
        }
    }
}
