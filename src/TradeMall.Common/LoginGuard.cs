using System;
using System.Collections.Generic;
using System.Web;

namespace TradeMall.Common
{
    /// <summary>
    /// 登录失败限流：同一 IP + 账号在窗口期内连续失败超过阈值则临时锁定，
    /// 缓解暴力破解。基于 Application 级缓存，单机部署有效；多机部署可替换为分布式缓存。
    /// </summary>
    public static class LoginGuard
    {
        private const int MaxFailures = 5;
        private const int WindowMinutes = 15;
        private const string CacheKey = "TradeMall_LoginGuard";

        private class Attempt
        {
            public int Failures;
            public DateTime FirstFailure;
            public DateTime LockedUntil;
        }

        private static Dictionary<string, Attempt> Store
        {
            get
            {
                HttpContext ctx = HttpContext.Current;
                if (ctx == null) return null;
                Dictionary<string, Attempt> store = ctx.Application[CacheKey] as Dictionary<string, Attempt>;
                if (store == null)
                {
                    store = new Dictionary<string, Attempt>();
                    ctx.Application[CacheKey] = store;
                }
                return store;
            }
        }

        /// <summary>返回剩余锁定秒数；0 表示允许尝试</summary>
        public static int LockedSecondsRemaining(string scope, string account, string ip)
        {
            Dictionary<string, Attempt> store = Store;
            if (store == null) return 0;
            string key = BuildKey(scope, account, ip);
            lock (store)
            {
                Attempt a;
                if (!store.TryGetValue(key, out a)) return 0;
                if (a.LockedUntil > DateTime.UtcNow)
                    return (int)Math.Ceiling((a.LockedUntil - DateTime.UtcNow).TotalSeconds);
                if (a.LockedUntil > DateTime.MinValue) store.Remove(key);
                return 0;
            }
        }

        /// <summary>记录一次失败；达到阈值时锁定</summary>
        public static void RecordFailure(string scope, string account, string ip)
        {
            Dictionary<string, Attempt> store = Store;
            if (store == null) return;
            string key = BuildKey(scope, account, ip);
            DateTime now = DateTime.UtcNow;
            lock (store)
            {
                Attempt a;
                if (!store.TryGetValue(key, out a))
                {
                    a = new Attempt { FirstFailure = now };
                    store[key] = a;
                }
                if (now - a.FirstFailure > TimeSpan.FromMinutes(WindowMinutes))
                {
                    a.Failures = 0;
                    a.FirstFailure = now;
                    a.LockedUntil = DateTime.MinValue;
                }
                a.Failures++;
                if (a.Failures >= MaxFailures)
                    a.LockedUntil = now.AddMinutes(WindowMinutes);
                PurgeExpired(store, now);
            }
        }

        /// <summary>登录成功后清除失败记录</summary>
        public static void Reset(string scope, string account, string ip)
        {
            Dictionary<string, Attempt> store = Store;
            if (store == null) return;
            lock (store) { store.Remove(BuildKey(scope, account, ip)); }
        }

        private static string BuildKey(string scope, string account, string ip)
        {
            return (scope ?? "") + "|" + (account ?? "").ToLowerInvariant() + "|" + (ip ?? "");
        }

        private static void PurgeExpired(Dictionary<string, Attempt> store, DateTime now)
        {
            if (store.Count < 200) return;
            List<string> stale = new List<string>();
            foreach (KeyValuePair<string, Attempt> kv in store)
            {
                if (kv.Value.LockedUntil <= now && now - kv.Value.FirstFailure > TimeSpan.FromMinutes(WindowMinutes))
                    stale.Add(kv.Key);
            }
            foreach (string k in stale) store.Remove(k);
        }
    }
}
