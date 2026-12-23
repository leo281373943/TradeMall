using System;
using System.Collections.Generic;
using System.Web.Mvc;
using TradeMall.BLL;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.Web.Controllers
{
    /// <summary>
    /// 后台管理员与角色权限管理（RBAC）
    /// 与 AdminController 共享登录 Session，仅具备 admins 权限的超级管理员可访问。
    /// </summary>
    public partial class AdminController : Controller
    {
        private readonly AdminRoleBLL _roleBll = new AdminRoleBLL();

        /*-------------------- 管理员账号 --------------------*/

        public ActionResult Admins()
        {
            Admin current = Session[AdminSessionKey] as Admin;
            ViewData["Admins"] = _adminBll.GetAll();
            ViewData["Roles"] = _roleBll.GetAll();
            ViewData["CurrentAdminId"] = current == null ? 0 : current.Id;
            ViewData["MetaTitle"] = "管理员账号 - 管理后台";
            return View();
        }

        public ActionResult EditAdmin(int id = 0)
        {
            Admin target = id > 0 ? _adminBll.GetByIdIncludeInactive(id) : null;
            if (id > 0 && target == null) return HttpNotFound();
            if (target == null) target = new Admin { IsActive = true, RoleId = 0 };
            ViewData["Target"] = target;
            ViewData["Roles"] = _roleBll.GetAll();
            ViewData["RuleSummary"] = PasswordPolicy.RuleSummary;
            ViewData["MetaTitle"] = (id > 0 ? "编辑管理员 - " : "新增管理员 - ") + "管理后台";
            return View(target);
        }

        [HttpPost]
        public ActionResult EditAdmin(int id, string username, string displayName, int roleId, bool isActive,
            string password, string confirmPassword)
        {
            Admin current = Session[AdminSessionKey] as Admin;
            int currentId = current == null ? 0 : current.Id;
            string error;
            if (_adminBll.SaveAdmin(id, username, displayName, roleId, isActive, password, confirmPassword,
                currentId, out error))
            {
                ViewData["AuditDetail"] = (id > 0 ? "编辑管理员 " : "新增管理员 ") + username + "，角色ID=" + roleId;
                TempData["Message"] = id > 0 ? "管理员账号已更新" : "管理员账号已创建";
                return RedirectToAction("Admins");
            }
            Admin target = id > 0 ? _adminBll.GetByIdIncludeInactive(id) : new Admin();
            if (target == null) target = new Admin();
            target.Username = username;
            target.DisplayName = displayName;
            target.RoleId = roleId;
            target.IsActive = isActive;
            ViewData["Target"] = target;
            ViewData["Roles"] = _roleBll.GetAll();
            ViewData["RuleSummary"] = PasswordPolicy.RuleSummary;
            ViewData["Error"] = error;
            ViewData["AuditResult"] = "失败";
            ViewData["AuditDetail"] = "保存管理员失败：" + error;
            return View(target);
        }

        [HttpPost]
        public ActionResult ToggleAdmin(int id, bool isActive)
        {
            Admin current = Session[AdminSessionKey] as Admin;
            string error;
            if (_adminBll.ToggleAdmin(id, isActive, current == null ? 0 : current.Id, out error))
            {
                ViewData["AuditDetail"] = (isActive ? "启用" : "停用") + "管理员 ID=" + id;
                TempData["Message"] = isActive ? "管理员账号已启用" : "管理员账号已停用";
            }
            else
            {
                TempData["Error"] = error;
                ViewData["AuditResult"] = "失败";
                ViewData["AuditDetail"] = "启停管理员失败：" + error;
            }
            return RedirectToAction("Admins");
        }

        [HttpPost]
        public ActionResult ResetAdminPassword(int id, string newPassword, string confirmPassword)
        {
            string error;
            if (_adminBll.ResetPassword(id, newPassword, confirmPassword, out error))
            {
                ViewData["AuditDetail"] = "重置管理员密码 ID=" + id;
                TempData["Message"] = "管理员登录密码已重置";
            }
            else
            {
                TempData["Error"] = error;
                ViewData["AuditResult"] = "失败";
                ViewData["AuditDetail"] = "重置管理员密码失败：" + error;
            }
            return RedirectToAction("Admins");
        }

        [HttpPost]
        public ActionResult DeleteAdmin(int id)
        {
            Admin current = Session[AdminSessionKey] as Admin;
            string error;
            if (_adminBll.DeleteAdmin(id, current == null ? 0 : current.Id, out error))
            {
                ViewData["AuditDetail"] = "删除管理员 ID=" + id;
                TempData["Message"] = "管理员账号已删除";
            }
            else
            {
                TempData["Error"] = error;
                ViewData["AuditResult"] = "失败";
                ViewData["AuditDetail"] = "删除管理员失败：" + error;
            }
            return RedirectToAction("Admins");
        }

        /*-------------------- 角色与权限 --------------------*/

        public ActionResult Roles()
        {
            ViewData["Roles"] = _roleBll.GetAll();
            ViewData["MetaTitle"] = "角色与权限 - 管理后台";
            return View();
        }

        public ActionResult EditRole(int id = 0)
        {
            AdminRole role = id > 0 ? _roleBll.GetById(id) : null;
            if (id > 0 && role == null) return HttpNotFound();
            if (role == null) role = new AdminRole { IsActive = true, Permissions = "" };
            ViewData["Role"] = role;
            ViewData["Groups"] = AdminPermissions.Groups;
            ViewData["MetaTitle"] = (id > 0 ? "编辑角色权限 - " : "新增角色 - ") + "管理后台";
            return View(role);
        }

        [HttpPost]
        public ActionResult EditRole(int id, string name, string code, string description, bool isActive, FormCollection form)
        {
            string permissions = form["permissions"] ?? "";
            string error;
            if (_roleBll.Save(id, name, code, description, permissions, isActive, out error))
            {
                ViewData["AuditDetail"] = (id > 0 ? "编辑角色 " : "新增角色 ") + name + "（" + code + "）";
                TempData["Message"] = id > 0 ? "角色权限已保存" : "角色已创建";
                return RedirectToAction("Roles");
            }
            AdminRole role = id > 0 ? _roleBll.GetById(id) : new AdminRole();
            if (role == null) role = new AdminRole();
            role.Name = name;
            role.Code = code;
            role.Description = description;
            role.IsActive = isActive;
            role.Permissions = AdminPermissions.Normalize(permissions);
            ViewData["Role"] = role;
            ViewData["Groups"] = AdminPermissions.Groups;
            ViewData["Error"] = error;
            ViewData["AuditResult"] = "失败";
            ViewData["AuditDetail"] = "保存角色失败：" + error;
            return View(role);
        }

        [HttpPost]
        public ActionResult ToggleRole(int id, bool isActive)
        {
            string error;
            if (_roleBll.SetActive(id, isActive, out error))
            {
                ViewData["AuditDetail"] = (isActive ? "启用" : "停用") + "角色 ID=" + id;
                TempData["Message"] = isActive ? "角色已启用" : "角色已停用";
            }
            else
            {
                TempData["Error"] = error;
                ViewData["AuditResult"] = "失败";
                ViewData["AuditDetail"] = "启停角色失败：" + error;
            }
            return RedirectToAction("Roles");
        }

        [HttpPost]
        public ActionResult DeleteRole(int id)
        {
            string error;
            if (_roleBll.Delete(id, out error))
            {
                ViewData["AuditDetail"] = "删除角色 ID=" + id;
                TempData["Message"] = "角色已删除";
            }
            else
            {
                TempData["Error"] = error;
                ViewData["AuditResult"] = "失败";
                ViewData["AuditDetail"] = "删除角色失败：" + error;
            }
            return RedirectToAction("Roles");
        }
    }
}
