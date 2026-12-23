using System;
using System.Security.Cryptography;
using System.Text;

namespace TradeMall.Common
{
    /// <summary>
    /// 密码哈希工具：PBKDF2 (Rfc2898DeriveBytes) + 随机盐，避免明文/可逆加密存储密码。
    /// 哈希格式：$PBKDF2$&lt;iterations&gt;$&lt;saltBase64&gt;$&lt;hashBase64&gt;
    /// 兼容历史数据：旧版为明文 Base64，Verify 时按旧格式校验成功后可透明升级。
    /// </summary>
    public static class PasswordHasher
    {
        private const int Iterations = 10000;
        private const int SaltSize = 16;
        private const int KeySize = 32;
        private const string Prefix = "$PBKDF2$";

        /// <summary>生成带随机盐的 PBKDF2 哈希</summary>
        public static string Hash(string password)
        {
            if (password == null) throw new ArgumentNullException("password");
            byte[] salt = new byte[SaltSize];
            RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider();
            rng.GetBytes(salt);
            byte[] key = Derive(password, salt, Iterations);
            return Prefix + Iterations + "$" + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(key);
        }

        /// <summary>校验密码；兼容旧版 Base64 明文格式</summary>
        public static bool Verify(string password, string storedHash)
        {
            if (password == null || string.IsNullOrEmpty(storedHash)) return false;

            if (storedHash.StartsWith(Prefix, StringComparison.Ordinal))
            {
                string[] parts = storedHash.Split('$');
                // parts: ["", "PBKDF2", iterations, salt, hash]
                if (parts.Length != 5) return false;
                int iterations;
                if (!int.TryParse(parts[2], out iterations) || iterations < 1000 || iterations > 1000000) return false;
                try
                {
                    byte[] salt = Convert.FromBase64String(parts[3]);
                    byte[] expected = Convert.FromBase64String(parts[4]);
                    byte[] actual = Derive(password, salt, iterations);
                    return FixedTimeEquals(expected, actual);
                }
                catch (FormatException) { return false; }
            }

            // 兼容历史明文 Base64 密码
            string legacy = Convert.ToBase64String(Encoding.UTF8.GetBytes(password));
            return FixedTimeEquals(Encoding.UTF8.GetBytes(legacy), Encoding.UTF8.GetBytes(storedHash));
        }

        /// <summary>判断存储的哈希是否需要升级为 PBKDF2</summary>
        public static bool NeedsUpgrade(string storedHash)
        {
            return string.IsNullOrEmpty(storedHash) || !storedHash.StartsWith(Prefix, StringComparison.Ordinal);
        }

        /// <summary>生成随机 salts/令牌（用于会话、重置码等）</summary>
        public static string GenerateToken(int byteLength)
        {
            byte[] buffer = new byte[byteLength];
            RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider();
            rng.GetBytes(buffer);
            return Convert.ToBase64String(buffer);
        }

        private static byte[] Derive(string password, byte[] salt, int iterations)
        {
            Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations);
            return pbkdf2.GetBytes(KeySize);
        }

        /// <summary>恒定时间字节比较，降低时序侧信道风险</summary>
        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }
}
