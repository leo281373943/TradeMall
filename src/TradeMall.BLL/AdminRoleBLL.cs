using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TradeMall.Common;
using TradeMall.DAL;
using TradeMall.Model;

namespace TradeMall.BLL
{
    /// <summary>后台管理员角色业务逻辑层</summary>
    public class AdminRoleBLL
    {
        private readonly AdminRoleDAL _dal = new AdminRoleDAL();
        private readonly AdminDAL _adminDal = new AdminDAL();

        public List<AdminRole> GetAll() { return _dal.GetAll(); }
        public List<AdminRole> GetActive() { return _dal.GetActive(); }
        public AdminRole GetById(int id) { return _dal.GetById(id); }
        public int CountActiveSuperAdmins() { return _dal.CountActiveSuperAdmins(); }

        /// <summary>新增或保存角色；超级管理员角色权限固定为全部且不可停用</summary>
        public bool Save(int id, string name, string code, string description, string permissions, bool isActive, out string error)
        {
            error = null;
            name = (name ?? "").Trim();
            code = (code ?? "").Trim().ToLowerInvariant();
            description = (description ?? "").Trim();

            if (name.Length == 0 || name.Length > 50) { error = "角色名称须为 1-50 个字符"; return false; }
            if (description.Length > 200) { error = "角色说明不能超过 200 个字符"; return false; }

            AdminRole existing = id > 0 ? _dal.GetById(id) : null;
            if (id > 0 && existing == null) { error = "角色不存在"; return false; }

            bool isSuper = existing != null && existing.Code == "superadmin";
            if (isSuper)
            {
                // 超级管理员角色为系统安全底座，权限、代码与启用状态锁定
                if (_dal.ExistsName(name, id)) { error = "角色名称已存在"; return false; }
                _dal.Update(id, name, description, AdminPermissions.All, true);
                return true;
            }

            if (code.Length == 0 || code.Length > 50 || !Regex.IsMatch(code, @"^[a-z0-9_\-]+$"))
            {
                error = "角色代码须为 1-50 位小写字母、数字、下划线或连字符";
                return false;
            }
            if (existing != null && existing.IsSystem && code != existing.Code)
            {
                error = "系统内置角色的代码不可修改";
                return false;
            }
            if (_dal.ExistsName(name, id)) { error = "角色名称已存在"; return false; }
            if (_dal.ExistsCode(code, id)) { error = "角色代码已存在"; return false; }

            string normalized = AdminPermissions.Normalize(permissions);
            if (string.IsNullOrEmpty(normalized)) { error = "请至少选择一项权限"; return false; }
            if (normalized == AdminPermissions.All)
            {
                error = "“全部权限”仅保留给超级管理员角色，请按需勾选具体权限";
                return false;
            }

            if (id > 0)
            {
                if (isActive && !existing.IsActive)
                {
                    // 停用后重新启用无需额外校验
                }
                _dal.Update(id, name, description, normalized, isActive);
            }
            else
            {
                _dal.Insert(name, code, description, normalized, isActive);
            }
            return true;
        }

        public bool SetActive(int id, bool isActive, out string error)
        {
            error = null;
            AdminRole role = _dal.GetById(id);
            if (role == null) { error = "角色不存在"; return false; }
            if (role.Code == "superadmin") { error = "超级管理员角色不可停用"; return false; }
            if (!isActive)
            {
                List<Admin> admins = _adminDal.GetByRoleId(id);
                foreach (Admin admin in admins)
                {
                    if (admin.IsActive) { error = "该角色下仍有启用中的管理员，请先调整其角色"; return false; }
                }
            }
            _dal.SetActive(id, isActive);
            return true;
        }

        public bool Delete(int id, out string error)
        {
            error = null;
            AdminRole role = _dal.GetById(id);
            if (role == null) { error = "角色不存在"; return false; }
            if (role.IsSystem) { error = "系统内置角色不可删除"; return false; }
            List<Admin> admins = _adminDal.GetByRoleId(id);
            if (admins.Count > 0) { error = "该角色下存在管理员账号，不可删除"; return false; }
            _dal.Delete(id);
            return true;
        }
    }
}
