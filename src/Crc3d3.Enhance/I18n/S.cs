using System;
using System.Collections.Generic;

namespace Crc3d3.Enhance
{
    /// <summary>
    /// 文案访问入口。所有界面文本都从这里取，不要直接写字面量。
    ///
    /// 日志不走这里：日志一律英文常量，见 <see cref="En"/>（只给日志与断言用）。
    /// </summary>
    internal static class S
    {
        private static readonly Dictionary<string, string> Cache =
            new Dictionary<string, string>(StringComparer.Ordinal);

        private static readonly HashSet<string> Warned = new HashSet<string>(StringComparer.Ordinal);

        private static Lang _current = Langs.Fallback;
        private static string _source = "default";

        internal static Lang Current => _current;

        /// <summary>语言来源，形如 <c>system:ChineseSimplified -&gt; zh-CN</c> 或 <c>config:en</c>。</summary>
        internal static string Source => _source;

        internal static string CurrentName => Langs.DisplayName(_current);

        internal static void SetLang(Lang lang, string source = null)
        {
            if (lang != _current) Cache.Clear();
            _current = lang;
            if (source != null) _source = source;
        }

        internal static void Reload()
        {
            Cache.Clear();
        }

        /// <summary>当前语言的文本。key 不存在时原样返回 key，并只告警一次。</summary>
        internal static string T(string key) => Format(key, null, _current);

        internal static string T(string key, params object[] args) => Format(key, args, _current);

        /// <summary>英文文本。只给日志用，不参与界面。</summary>
        internal static string En(string key) => Format(key, null, Langs.Fallback);

        internal static string En(string key, params object[] args) => Format(key, args, Langs.Fallback);

        internal static string Format(string key, object[] args, Lang lang)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            string template = Lookup(key, lang);
            if (args == null || args.Length == 0) return template;

            var mapped = new object[args.Length];
            for (int i = 0; i < args.Length; i++)
            {
                object arg = args[i];
                mapped[i] = arg is Reason reason ? reason.TextIn(lang) : arg;
            }

            try { return string.Format(template, mapped); }
            catch (FormatException)
            {
                // 占位符写错时宁可露出原文，也不要让界面抛异常。
                return template;
            }
        }

        private static string Lookup(string key, Lang lang)
        {
            // 缓存只服务当前语言：切语言时整表清空，所以这里查到的必然是当前语言的文本。
            if (lang == _current && Cache.TryGetValue(key, out string cached)) return cached;

            string text = StringTable.Get(key, lang);
            if (text == null)
            {
                WarnMissing(key);
                text = key;
            }

            if (lang == _current) Cache[key] = text;
            return text;
        }

        private static void WarnMissing(string key)
        {
            if (!Warned.Add(key)) return;
            try { Plugin.Log?.LogWarning("[I18N] missing string key: " + key); }
            catch { }
        }
    }
}
