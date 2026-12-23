using System;
using System.Collections.Generic;
using System.Web;

namespace TradeMall.Common
{
    /// <summary>
    /// 公开表单 IP 级频率限制：同一 IP 在窗口期内提交超过阈值则临时拒绝，
    /// 缓解询价、订阅、评价等匿名接口被灌水。基于 Application 缓存，单机部署有效。
    /// </summary>
    public static class FormGuard
    {
        private const string CacheKey = "TradeMall_FormGuard";
        private const int WindowMinutes = 10;
        private const int MaxSubmissions = 8;

        private class Bucket
        {
            public List<DateTime> Times = new List<DateTime>();
        }

        private static Dictionary<string, Bucket> Store
        {
            get
            {
                HttpContext ctx = HttpContext.Current;
                if (ctx == null) return null;
                Dictionary<string, Bucket> store = ctx.Application[CacheKey] as Dictionary<string, Bucket>;
                if (store == null)
                {
                    store = new Dictionary<string, Bucket>();
                    ctx.Application[CacheKey] = store;
                }
                return store;
            }
        }

        /// <summary>返回 true 表示允许本次提交，false 表示触发限流</summary>
        public static bool Allow(string scope, string ip)
        {
            Dictionary<string, Bucket> store = Store;
            if (store == null) return true;
            string key = (scope ?? "form") + "|" + (ip ?? "unknown");
            DateTime now = DateTime.UtcNow;
            lock (store)
            {
                Bucket bucket;
                if (!store.TryGetValue(key, out bucket))
                {
                    bucket = new Bucket();
                    store[key] = bucket;
                }
                bucket.Times.RemoveAll(delegate(DateTime t) { return now - t > TimeSpan.FromMinutes(WindowMinutes); });
                if (bucket.Times.Count >= MaxSubmissions) return false;
                bucket.Times.Add(now);
                if (store.Count > 500) Purge(store, now);
                return true;
            }
        }

        private static void Purge(Dictionary<string, Bucket> store, DateTime now)
        {
            List<string> stale = new List<string>();
            foreach (KeyValuePair<string, Bucket> kv in store)
            {
                kv.Value.Times.RemoveAll(delegate(DateTime t) { return now - t > TimeSpan.FromMinutes(WindowMinutes); });
                if (kv.Value.Times.Count == 0) stale.Add(kv.Key);
            }
            foreach (string k in stale) store.Remove(k);
        }
    }
}
