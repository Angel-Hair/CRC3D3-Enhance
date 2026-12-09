using System;
using System.Reflection;
using TMPro;
using UnityEngine;

namespace Crc3d3.Enhance
{
    /// <summary>
    /// 游戏内帧数显示（SystemUI/FpsCounter）的适配。
    ///
    /// 原版 SystemFpsCounter 每秒把帧数写进一个 TMP 文本，那个文本开着自动换行、
    /// 矩形宽度只够两位数：解锁帧率后 240 会被折成 "24" / "0" 两行。
    /// 这里关掉换行、把溢出改成照常绘制，并按配置缩放字号。
    ///
    /// 文本组件在游戏侧是私有序列化字段，先反射取，取不到再退回子物体查找。
    /// 所有写入都按"首次捕获的原始值"为基准，退出或关闭 MOD 时还原。
    /// </summary>
    internal static class FpsCounterTweak
    {
        internal const float MinScale = 0.25f;
        internal const float MaxScale = 2f;

        private static readonly FieldInfo DrawTextField = typeof(SystemFpsCounter).GetField(
            "fpsDrawText", BindingFlags.Instance | BindingFlags.NonPublic);

        private static TMP_Text _text;
        private static int _textId;
        private static bool _captured;
        private static float _baseSize = 1f;
        private static float _baseSizeMin = 1f;
        private static float _baseSizeMax = 1f;
        private static bool _baseAutoSizing;

        // 原始状态快照，Restore 用。
        private static bool _savedWordWrap;
        private static TextOverflowModes _savedOverflow;
        private static bool _savedAutoSizing;
        private static float _savedFontSize;
        private static float _savedFontSizeMin;
        private static float _savedFontSizeMax;

        private static bool _applied;
        private static float _appliedScale = float.NaN;
        private static float _nextTick;
        private static bool _missingLogged;
        private static bool _failedLogged;

        /// <summary>捕获到的原始字号；还没接管到时返回 0。</summary>
        internal static float BaseSize => _captured ? _baseSize : 0f;

        /// <summary>按当前配置应用一次；组件没就绪时静默跳过。</summary>
        internal static void Apply(ModConfig config)
        {
            if (config == null) return;
            try
            {
                if (!config.Enabled.Value)
                {
                    Restore();
                    return;
                }
                if (!Resolve())
                {
                    if (!_missingLogged)
                    {
                        _missingLogged = true;
                        Plugin.Log?.LogInfo("[FPS] in-game fps counter not available yet");
                    }
                    return;
                }

                TMP_Text text = _text;
                if (text == null) return;
                Capture(text);

                if (text.enableWordWrapping) text.enableWordWrapping = false;
                if (text.overflowMode != TextOverflowModes.Overflow)
                    text.overflowMode = TextOverflowModes.Overflow;

                float scale = Mathf.Clamp(config.FpsTextScale.Value, MinScale, MaxScale);
                if (!_applied || !Mathf.Approximately(scale, _appliedScale)) ApplyScale(text, scale);
                _applied = true;
            }
            catch (Exception exception)
            {
                if (_failedLogged) return;
                _failedLogged = true;
                Plugin.Log?.LogWarning("[FPS] fps counter tweak failed: " + exception.Message);
            }
        }

        /// <summary>1 Hz 安全网：组件被重建、钩子漏触发时补一次。</summary>
        internal static void Tick(ModConfig config)
        {
            if (config == null) return;
            float now = Time.unscaledTime;
            if (now < _nextTick) return;
            _nextTick = now + 1f;
            Apply(config);
        }

        /// <summary>还原到接管前的状态；插件卸载或关闭 MOD 时调用。</summary>
        internal static void Restore()
        {
            TMP_Text text = _text;
            if (_applied && text != null)
            {
                try
                {
                    text.enableWordWrapping = _savedWordWrap;
                    text.overflowMode = _savedOverflow;
                    text.enableAutoSizing = _savedAutoSizing;
                    text.fontSize = _savedFontSize;
                    text.fontSizeMin = _savedFontSizeMin;
                    text.fontSizeMax = _savedFontSizeMax;
                }
                catch { }
            }
            _text = null;
            _textId = 0;
            _captured = false;
            _applied = false;
            _appliedScale = float.NaN;
        }

        private static bool Resolve()
        {
            if (_text != null) return true;

            SystemFpsCounter counter = null;
            try { counter = GameMain.FpsCounter; } catch { }
            if (counter == null) return false;

            TMP_Text text = null;
            try { text = DrawTextField?.GetValue(counter) as TMP_Text; } catch { }
            if (text == null)
            {
                try { text = counter.GetComponentInChildren<TMP_Text>(true); } catch { }
            }
            if (text == null) return false;

            _text = text;
            _captured = false;
            _applied = false;
            _appliedScale = float.NaN;
            _missingLogged = false;
            return true;
        }

        /// <summary>第一次看到这个文本组件时记下原始值，之后都以此为基准。</summary>
        private static void Capture(TMP_Text text)
        {
            int id = text.GetInstanceID();
            if (_captured && _textId == id) return;

            _textId = id;
            _savedWordWrap = text.enableWordWrapping;
            _savedOverflow = text.overflowMode;
            _savedAutoSizing = text.enableAutoSizing;
            _savedFontSize = text.fontSize;
            _savedFontSizeMin = text.fontSizeMin;
            _savedFontSizeMax = text.fontSizeMax;

            _baseAutoSizing = _savedAutoSizing;
            _baseSize = Mathf.Max(1f, _baseAutoSizing ? _savedFontSizeMax : _savedFontSize);
            _baseSizeMin = Mathf.Max(1f, _savedFontSizeMin);
            _baseSizeMax = Mathf.Max(1f, _savedFontSizeMax);
            _captured = true;
        }

        private static void ApplyScale(TMP_Text text, float scale)
        {
            if (_baseAutoSizing)
            {
                // 自适应字号时改上下限，否则设置 fontSize 不生效。
                float min = Mathf.Max(1f, _baseSizeMin * scale);
                text.fontSizeMin = min;
                text.fontSizeMax = Mathf.Max(min + 1f, _baseSizeMax * scale);
            }
            else
            {
                text.fontSize = Mathf.Max(1f, _baseSize * scale);
            }
            _appliedScale = scale;
        }
    }
}
