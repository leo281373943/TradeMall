using System;

namespace TradeMall.Common
{
    /// <summary>
    /// 后台密码复杂性策略：长度 8-32 位，须同时包含大写字母、小写字母、数字与特殊字符，
    /// 不含空白字符，且不得与用户名相同。默认账号密码亦须满足此策略。
    /// </summary>
    public static class PasswordPolicy
    {
        public const int MinLength = 8;
        public const int MaxLength = 32;

        public static string RuleSummary
        {
            get { return "密码长度 8-32 位，须同时包含大写字母、小写字母、数字和特殊字符（如 !@#$%^&*），不含空格且不得与用户名相同。"; }
        }

        /// <summary>前台英文站密码规则摘要</summary>
        public static string RuleSummaryEn
        {
            get { return "8-32 characters, including uppercase and lowercase letters, a number and a special character (e.g. !@#$%^&*), no spaces."; }
        }

        /// <summary>校验密码复杂性，返回是否满足及具体原因</summary>
        public static bool Validate(string password, string username, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(password))
            {
                error = "请输入密码";
                return false;
            }
            if (password.Length < MinLength || password.Length > MaxLength)
            {
                error = "密码长度须为 " + MinLength + " 至 " + MaxLength + " 位";
                return false;
            }
            if (password.IndexOf(' ') >= 0 || password.IndexOf('\t') >= 0)
            {
                error = "密码不能包含空格";
                return false;
            }

            bool upper = false, lower = false, digit = false, special = false;
            foreach (char c in password)
            {
                if (c >= 'A' && c <= 'Z') upper = true;
                else if (c >= 'a' && c <= 'z') lower = true;
                else if (c >= '0' && c <= '9') digit = true;
                else if (!char.IsWhiteSpace(c)) special = true;
            }
            if (!upper) { error = "密码须包含至少一个大写字母（A-Z）"; return false; }
            if (!lower) { error = "密码须包含至少一个小写字母（a-z）"; return false; }
            if (!digit) { error = "密码须包含至少一个数字（0-9）"; return false; }
            if (!special) { error = "密码须包含至少一个特殊字符（如 !@#$%^&*）"; return false; }

            if (!string.IsNullOrEmpty(username) &&
                string.Equals(password, username, StringComparison.OrdinalIgnoreCase))
            {
                error = "密码不能与用户名相同";
                return false;
            }

            // 拒绝连续 3 个及以上相同字符（如 aaa、111）
            int repeat = 1;
            for (int i = 1; i < password.Length; i++)
            {
                if (password[i] == password[i - 1])
                {
                    repeat++;
                    if (repeat >= 3) { error = "密码不能包含连续 3 个及以上相同字符"; return false; }
                }
                else repeat = 1;
            }
            return true;
        }

        /// <summary>前台英文站密码复杂性校验，规则与 Validate 完全一致，返回英文原因</summary>
        public static bool ValidateEn(string password, string identifier, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(password))
            {
                error = "Please enter a password";
                return false;
            }
            if (password.Length < MinLength || password.Length > MaxLength)
            {
                error = "Password must be " + MinLength + " to " + MaxLength + " characters";
                return false;
            }
            if (password.IndexOf(' ') >= 0 || password.IndexOf('\t') >= 0)
            {
                error = "Password cannot contain spaces";
                return false;
            }

            bool upper = false, lower = false, digit = false, special = false;
            foreach (char c in password)
            {
                if (c >= 'A' && c <= 'Z') upper = true;
                else if (c >= 'a' && c <= 'z') lower = true;
                else if (c >= '0' && c <= '9') digit = true;
                else if (!char.IsWhiteSpace(c)) special = true;
            }
            if (!upper) { error = "Password must contain at least one uppercase letter (A-Z)"; return false; }
            if (!lower) { error = "Password must contain at least one lowercase letter (a-z)"; return false; }
            if (!digit) { error = "Password must contain at least one number (0-9)"; return false; }
            if (!special) { error = "Password must contain at least one special character (e.g. !@#$%^&*)"; return false; }

            if (!string.IsNullOrEmpty(identifier) &&
                string.Equals(password, identifier, StringComparison.OrdinalIgnoreCase))
            {
                error = "Password cannot be the same as your email";
                return false;
            }

            int repeat = 1;
            for (int i = 1; i < password.Length; i++)
            {
                if (password[i] == password[i - 1])
                {
                    repeat++;
                    if (repeat >= 3) { error = "Password cannot contain 3 or more identical characters in a row"; return false; }
                }
                else repeat = 1;
            }
            return true;
        }

        /// <summary>强度评分 0-4，用于前端实时提示</summary>
        public static int Score(string password)
        {
            if (string.IsNullOrEmpty(password)) return 0;
            int score = 0;
            bool upper = false, lower = false, digit = false, special = false;
            foreach (char c in password)
            {
                if (c >= 'A' && c <= 'Z') upper = true;
                else if (c >= 'a' && c <= 'z') lower = true;
                else if (c >= '0' && c <= '9') digit = true;
                else if (!char.IsWhiteSpace(c)) special = true;
            }
            if (password.Length >= MinLength) score++;
            if (upper && lower) score++;
            if (digit) score++;
            if (special) score++;
            return score;
        }
    }
}
