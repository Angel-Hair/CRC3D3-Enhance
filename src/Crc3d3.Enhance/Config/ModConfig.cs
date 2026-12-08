using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace Crc3d3.Enhance
{
    internal sealed class ModConfig
    {
        /// <summary>当前配置结构版本，用于一次性迁移。改结构时 +1。</summary>
        private const int CurrentRevision = 1;

        /// <summary>旧插件标识，仅用于一次性迁移配置。</summary>
        private const string LegacyGuid = "crc3d3.modmenu";

        internal readonly ConfigFile Source;

        internal readonly ConfigEntry<bool> Enabled;
        internal readonly ConfigEntry<string> MenuKey;
        internal readonly ConfigEntry<float> UiScale;
        internal readonly ConfigEntry<float> FontScale;
        internal readonly ConfigEntry<int> ScaleMigration;
        internal readonly ConfigEntry<int> ConfigRevision;

        internal readonly ConfigEntry<bool> UnlockFps;
        internal readonly ConfigEntry<int> MaxFps;
        internal readonly ConfigEntry<bool> ShowFps;

        internal readonly ConfigEntry<bool> FirstPersonEnabled;
        internal readonly ConfigEntry<string> ToggleKey;
        internal readonly ConfigEntry<string> FreeLookKey;
        internal readonly ConfigEntry<bool> FullFreeLook;
        internal readonly ConfigEntry<float> YawLimit;
        internal readonly ConfigEntry<float> PitchUpLimit;
        internal readonly ConfigEntry<float> PitchDownLimit;
        internal readonly ConfigEntry<float> TurnSpeed;
        internal readonly ConfigEntry<float> BackwardSpeedScale;
        internal readonly ConfigEntry<bool> Recenter;
        internal readonly ConfigEntry<float> RecenterDelay;
        internal readonly ConfigEntry<float> RecenterSpeed;
        internal readonly ConfigEntry<bool> RecenterPitch;
        internal readonly ConfigEntry<float> OffsetX;
        internal readonly ConfigEntry<float> OffsetY;
        internal readonly ConfigEntry<float> OffsetZ;
        internal readonly ConfigEntry<int> HideMode;
        internal readonly ConfigEntry<float> BodySkinHidePercent;
        internal readonly ConfigEntry<float> Fov;
        internal readonly ConfigEntry<float> Sensitivity;
        internal readonly ConfigEntry<float> NearClip;
        internal readonly ConfigEntry<bool> RomanceAutoEnter;
        internal readonly ConfigEntry<bool> RomanceFreeLook;
        internal readonly ConfigEntry<bool> Debug;

        internal Hotkey MenuHotkey => _menuHotkey.Get(MenuKey.Value, UnityEngine.KeyCode.F12);
        internal Hotkey ToggleHotkey => _toggleHotkey.Get(ToggleKey.Value, UnityEngine.KeyCode.V);
        internal Hotkey FreeLookHotkey => _freeLookHotkey.Get(FreeLookKey.Value, UnityEngine.KeyCode.B);

        private readonly HotkeyCache _menuHotkey = new HotkeyCache();
        private readonly HotkeyCache _toggleHotkey = new HotkeyCache();
        private readonly HotkeyCache _freeLookHotkey = new HotkeyCache();

        private sealed class HotkeyCache
        {
            private string _raw;
            private bool _ready;
            private Hotkey _value;

            internal Hotkey Get(string text, UnityEngine.KeyCode fallback)
            {
                if (!_ready || !ReferenceEquals(_raw, text))
                {
                    _raw = text;
                    _ready = true;
                    _value = Hotkey.Parse(text, new Hotkey(fallback));
                }
                return _value;
            }
        }

        internal ModConfig(ConfigFile file)
        {
            Source = file;
            bool freshConfig = IsFreshConfig();

            Enabled = file.Bind("General", "Enabled", true,
                new ConfigDescription("MOD 总开关。关闭后不再接管相机，但菜单仍可打开。"));
            MenuKey = file.Bind("General", "MenuKey", "F12",
                new ConfigDescription("设置菜单开关，例如 F12、Ctrl+F11、Mouse3。"));
            UiScale = file.Bind("General", "UiScale", 1.25f,
                new ConfigDescription("IMGUI 界面缩放。", new AcceptableValueRange<float>(0.8f, 1.5f)));
            FontScale = file.Bind("General", "FontScale", 1.25f,
                new ConfigDescription("IMGUI 字体缩放。", new AcceptableValueRange<float>(0.8f, 1.5f)));
            ScaleMigration = file.Bind("General", "ScaleMigration", 0,
                new ConfigDescription("内部缩放迁移标记，不需要手动修改。"));
            ConfigRevision = file.Bind("General", "ConfigRevision", 0,
                new ConfigDescription("内部配置迁移标记，不需要手动修改。"));

            UnlockFps = file.Bind("System", "UnlockFps", false,
                new ConfigDescription("关闭垂直同步并解锁帧率。"));
            MaxFps = file.Bind("System", "MaxFps", 0,
                new ConfigDescription("最大帧率；0 表示不限制。", new AcceptableValueRange<int>(0, 360)));
            ShowFps = file.Bind("System", "ShowFps", true,
                new ConfigDescription("在菜单状态栏显示当前 FPS。"));

            FirstPersonEnabled = file.Bind("FirstPerson", "Enabled", true,
                new ConfigDescription("第一人称总开关。"));
            ToggleKey = file.Bind("FirstPerson", "ToggleKey", "V",
                new ConfigDescription("城市/夜战第一人称切换键。"));
            FreeLookKey = file.Bind("FirstPerson", "FreeLookKey", "B",
                new ConfigDescription("按下切换自由视角的键（城市与夜战通用）。"));
            FullFreeLook = file.Bind("FirstPerson", "FullFreeLook", false,
                new ConfigDescription("完全自由转向：取消镜头相对身体的左右角度限制（俯仰仍限制 ±85°）。"));
            YawLimit = file.Bind("FirstPerson", "YawLimit", 105f,
                new ConfigDescription("镜头相对身体的最大左右角度；自由视角下超出即被夹住，移动时不受限。", new AcceptableValueRange<float>(0f, 180f)));
            PitchUpLimit = file.Bind("FirstPerson", "PitchUpLimit", 60f,
                new ConfigDescription("自由视角时向上最大角度。", new AcceptableValueRange<float>(0f, 85f)));
            PitchDownLimit = file.Bind("FirstPerson", "PitchDownLimit", 60f,
                new ConfigDescription("自由视角时向下最大角度。", new AcceptableValueRange<float>(0f, 85f)));
            TurnSpeed = file.Bind("FirstPerson", "TurnSpeed", 360f,
                new ConfigDescription("自由视角下 A/D 的转身速度（度/秒）。", new AcceptableValueRange<float>(60f, 900f)));
            BackwardSpeedScale = file.Bind("FirstPerson", "BackwardSpeedScale", 0.8f,
                new ConfigDescription("自由视角下 S 后退的速度倍率。", new AcceptableValueRange<float>(0.1f, 1f)));
            Recenter = file.Bind("FirstPerson", "Recenter", false,
                new ConfigDescription("自由视角或夜战中，停止转动视角一段时间后让镜头缓慢回中。"));
            RecenterDelay = file.Bind("FirstPerson", "RecenterDelay", 1.5f,
                new ConfigDescription("回中前等待秒数（从最后一次视角输入算起）。", new AcceptableValueRange<float>(0f, 5f)));
            RecenterSpeed = file.Bind("FirstPerson", "RecenterSpeed", 180f,
                new ConfigDescription("回中速度（度/秒）。", new AcceptableValueRange<float>(10f, 720f)));
            RecenterPitch = file.Bind("FirstPerson", "RecenterPitch", true,
                new ConfigDescription("回中时是否同时把俯仰拉回水平。"));
            OffsetX = file.Bind("FirstPerson", "OffsetX", 0f,
                new ConfigDescription("镜头左右偏移（米，正数向右）。", new AcceptableValueRange<float>(-1f, 1f)));
            OffsetY = file.Bind("FirstPerson", "OffsetY", 0f,
                new ConfigDescription("镜头上下偏移（米，正数向上）。", new AcceptableValueRange<float>(-1f, 1f)));
            OffsetZ = file.Bind("FirstPerson", "OffsetZ", 0f,
                new ConfigDescription("镜头前后偏移（米，正数向前）。", new AcceptableValueRange<float>(-1f, 1f)));
            HideMode = file.Bind("FirstPerson", "HideMode", 0,
                new ConfigDescription("隐藏模式：0=隐藏头部并裁身体皮肤，1=隐藏整个角色，2=不隐藏。", new AcceptableValueRange<int>(0, 2)));
            BodySkinHidePercent = file.Bind("FirstPerson", "BodySkinHidePercent", 50f,
                new ConfigDescription("身体皮肤裁剪高度：0%=裁到胸口，50%=裁到颈部，100%=不裁。", new AcceptableValueRange<float>(0f, 100f)));
            Fov = file.Bind("FirstPerson", "Fov", 0f,
                new ConfigDescription("第一人称视野角；0 表示沿用游戏镜头。", new AcceptableValueRange<float>(0f, 120f)));
            Sensitivity = file.Bind("FirstPerson", "Sensitivity", 1f,
                new ConfigDescription("鼠标灵敏度倍率，叠加在游戏相机灵敏度上。", new AcceptableValueRange<float>(0.1f, 5f)));
            NearClip = file.Bind("FirstPerson", "NearClip", 0.05f,
                new ConfigDescription("第一人称近裁剪面；会临时关闭游戏的动态近裁剪。", new AcceptableValueRange<float>(0.01f, 0.2f)));
            RomanceAutoEnter = file.Bind("FirstPerson", "RomanceAutoEnter", true,
                new ConfigDescription("进入夜战主阶段时自动切到第一人称（男主可见时）。"));
            RomanceFreeLook = file.Bind("FirstPerson", "RomanceFreeLook", true,
                new ConfigDescription("夜战中允许切换自由视角；关闭则只做固定眼位视角。"));
            Debug = file.Bind("General", "Debug", false,
                new ConfigDescription("输出详细状态日志。"));

            if (ScaleMigration.Value < 1)
            {
                if (Mathf.Approximately(UiScale.Value, 1f)) UiScale.Value = 1.25f;
                if (Mathf.Approximately(FontScale.Value, 1f)) FontScale.Value = 1.25f;
                ScaleMigration.Value = 1;
                try { file.Save(); } catch { }
            }

            if (freshConfig) ImportLegacyConfig();

            Migrate();
        }

        /// <summary>
        /// 一次性迁移。只改仍是旧默认值的项，用户自己改过的配置不动。
        /// rev 1：自由视角键从鼠标左键改为 B（左键归还游戏，夜战推进对话不再被吞）。
        /// </summary>
        private void Migrate()
        {
            if (ConfigRevision.Value >= CurrentRevision) return;

            if (IsLegacyFreeLookKey(FreeLookKey.Value)) FreeLookKey.Value = "B";

            ConfigRevision.Value = CurrentRevision;
            try { Source.Save(); } catch { }
        }

        /// <summary>配置文件还不存在，或只是个空壳（BepInEx 可能先建空文件），才算首次生成。</summary>
        private bool IsFreshConfig()
        {
            try
            {
                string path = Source.ConfigFilePath;
                if (!File.Exists(path)) return true;
                return new FileInfo(path).Length == 0;
            }
            catch { return false; }
        }

        private static bool IsLegacyFreeLookKey(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            string text = value.Trim();
            return string.Equals(text, "Mouse0", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(text, "LeftMouse", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(text, "LMB", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 插件标识从 crc3d3.modmenu 改成 crc3d3.enhance 后新配置是空的：
        /// 首次启动时把旧配置里的同名项搬过来，避免用户的设置与改键全部失效。
        /// 只在旧文件存在、新文件还没生成时发生一次。
        /// </summary>
        private void ImportLegacyConfig()
        {
            try
            {
                string legacyPath = Path.Combine(Paths.ConfigPath, LegacyGuid + ".cfg");
                if (!File.Exists(legacyPath)) return;

                int imported = 0;
                foreach (KeyValuePair<ConfigDefinition, string> pair in ReadIni(legacyPath))
                {
                    if (!Source.ContainsKey(pair.Key)) continue;
                    try
                    {
                        Source[pair.Key].SetSerializedValue(pair.Value);
                        imported++;
                    }
                    catch { }
                }

                if (imported == 0) return;
                Source.Save();
                Plugin.Log?.LogInfo("已从旧配置 " + LegacyGuid + ".cfg 导入 " + imported + " 项设置。");
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning("旧配置导入失败：" + exception.Message);
            }
        }

        private static IEnumerable<KeyValuePair<ConfigDefinition, string>> ReadIni(string path)
        {
            var result = new List<KeyValuePair<ConfigDefinition, string>>();
            string section = string.Empty;
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                if (line[0] == '[' && line[line.Length - 1] == ']')
                {
                    section = line.Substring(1, line.Length - 2);
                    continue;
                }
                int equals = line.IndexOf('=');
                if (equals <= 0) continue;
                string key = line.Substring(0, equals).Trim();
                if (key.Length == 0) continue;
                string value = line.Substring(equals + 1).Trim();
                result.Add(new KeyValuePair<ConfigDefinition, string>(new ConfigDefinition(section, key), value));
            }
            return result;
        }

        internal void SaveIfNeeded()
        {
            try { Source.Save(); } catch { }
        }
    }
}
