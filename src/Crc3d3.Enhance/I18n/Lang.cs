using System;
using UnityEngine;

namespace Crc3d3.Enhance
{
    /// <summary>
    /// 界面语言。目前只维护简体中文与英文两种：
    /// 表里其它语言列一律留空，解析时回退到 <see cref="Lang.En"/>。
    /// 以后要加语言：加一个枚举值、在 <see cref="StringTable"/> 的每行后面补一列、
    /// 在 <see cref="Lang.Resolve"/> 里加一条检测映射即可，调用点不用改。
    /// </summary>
    internal enum Lang
    {
        ZhCn = 0,
        En = 1
    }

    internal static class Langs
    {
        /// <summary>回退语言：任何语言列留空时用它。</summary>
        internal const Lang Fallback = Lang.En;

        /// <summary>配置文件里 <c>Auto</c> 的取值。</summary>
        internal const string Auto = "Auto";

        internal const string ZhCn = "zh-CN";
        internal const string En = "en";

        /// <summary>配置项可接受的取值（菜单在这几个之间循环）。</summary>
        internal static readonly string[] ConfigValues = { Auto, ZhCn, En };

        internal static string Code(Lang lang) => lang == Lang.ZhCn ? ZhCn : En;

        /// <summary>
        /// 解析配置取值。空值或 <c>Auto</c> 按系统语言判断，
        /// 其余按字符串匹配（容忍 <c>zh</c>、<c>cn</c>、<c>Chinese</c> 这类手写值）。
        /// </summary>
        internal static Lang Resolve(string value, out string source)
        {
            if (TryParse(value, out Lang configured))
            {
                source = "config:" + value;
                return configured;
            }

            Lang detected = DetectSystem();
            source = "system:" + SystemLanguageName() + " -> " + Code(detected);
            return detected;
        }

        private static bool TryParse(string value, out Lang lang)
        {
            lang = Fallback;
            if (string.IsNullOrWhiteSpace(value)) return false;

            string text = value.Trim();
            if (text.Equals(Auto, StringComparison.OrdinalIgnoreCase)) return false;

            if (text.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ||
                text.StartsWith("chinese", StringComparison.OrdinalIgnoreCase) ||
                text.Equals("cn", StringComparison.OrdinalIgnoreCase))
            {
                lang = Lang.ZhCn;
                return true;
            }

            if (text.StartsWith("en", StringComparison.OrdinalIgnoreCase))
            {
                lang = Lang.En;
                return true;
            }

            return false;
        }

        /// <summary>
        /// 系统语言判断。用 ToString() 而不是 <see cref="SystemLanguage"/> 的具体枚举成员，
        /// 这样不依赖 Unity 版本里是否声明了 ChineseSimplified/ChineseTraditional。
        /// </summary>
        internal static Lang DetectSystem()
        {
            try
            {
                string name = SystemLanguageName();
                if (name.StartsWith("Chinese", StringComparison.Ordinal)) return Lang.ZhCn;
            }
            catch
            {
                // 读不到系统语言时按英文处理。
            }
            return Fallback;
        }

        private static string SystemLanguageName()
        {
            try { return Application.systemLanguage.ToString(); }
            catch { return "unknown"; }
        }

        /// <summary>界面语言名（菜单里显示"简体中文"/"English"时用）。</summary>
        internal static string DisplayName(Lang lang) =>
            S.T(lang == Lang.ZhCn ? "lang.name.zh-CN" : "lang.name.en");
    }
}
