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
        private const int CurrentRevision = 4;

        /// <summary>旧插件标识，仅用于一次性迁移配置。</summary>
        private const string LegacyGuid = "crc3d3.modmenu";

        internal readonly ConfigFile Source;

        internal readonly ConfigEntry<bool> Enabled;
        internal readonly ConfigEntry<string> Language;
        internal readonly ConfigEntry<string> MenuKey;
        internal readonly ConfigEntry<string> CursorKey;
        internal readonly ConfigEntry<string> StealthKey;
        internal readonly ConfigEntry<float> UiScale;
        internal readonly ConfigEntry<float> FontScale;
        internal readonly ConfigEntry<int> ScaleMigration;
        internal readonly ConfigEntry<int> ConfigRevision;

        internal readonly ConfigEntry<bool> UnlockFps;
        internal readonly ConfigEntry<int> MaxFps;
        internal readonly ConfigEntry<float> FpsTextScale;
        internal readonly ConfigEntry<bool> ShowFps;
        internal readonly ConfigEntry<int> TpsFovOffset;
        internal readonly ConfigEntry<int> FpFovOffset;

        internal readonly ConfigEntry<bool> FirstPersonEnabled;
        internal readonly ConfigEntry<bool> AutoFreeLookInHolding;
        internal readonly ConfigEntry<bool> WheelFov;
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
        internal readonly ConfigEntry<float> Sensitivity;
        internal readonly ConfigEntry<float> NearClip;
        internal readonly ConfigEntry<bool> Debug;

        internal Hotkey MenuHotkey => _menuHotkey.Get(MenuKey.Value, UnityEngine.KeyCode.F12);
        internal Hotkey CursorHotkey => _cursorHotkey.Get(CursorKey.Value, UnityEngine.KeyCode.LeftAlt);
        internal Hotkey StealthHotkey => _stealthHotkey.Get(StealthKey.Value, UnityEngine.KeyCode.H);
        internal Hotkey ToggleHotkey => _toggleHotkey.Get(ToggleKey.Value, UnityEngine.KeyCode.V);
        internal Hotkey FreeLookHotkey => _freeLookHotkey.Get(FreeLookKey.Value, UnityEngine.KeyCode.B);

        private readonly HotkeyCache _menuHotkey = new HotkeyCache();
        private readonly HotkeyCache _cursorHotkey = new HotkeyCache();
        private readonly HotkeyCache _stealthHotkey = new HotkeyCache();
        private readonly HotkeyCache _toggleHotkey = new HotkeyCache();
        private readonly HotkeyCache _freeLookHotkey = new HotkeyCache();

        // 旧版 FirstPerson/Fov 是绝对值，换算成相对系统 FOV 的偏移需要等游戏配置就绪。
        private ConfigEntry<float> _legacyFovEntry;
        private float _pendingLegacyFov = -1f;

        /// <summary>还有等待换算成偏移的旧版第一人称绝对 FOV。</summary>
        internal bool PendingFovMigration => _pendingLegacyFov > 0f;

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

            // 语言必须是第一项：下面所有配置项的说明文字都要按语言生成。
            // 它自己的说明固定中英双语 + 取值提示，否则用户看不懂怎么改回来。
            string languageHelp =
                S.Format("cfg.general.language", null, Lang.En) + " / " +
                S.Format("cfg.general.language", null, Lang.ZhCn) + "\nAuto | zh-CN | en";
            Language = file.Bind("General", "Language", Langs.Auto,
                new ConfigDescription(languageHelp, null,
                    new AcceptableValueList<string>(Langs.ConfigValues)));
            ApplyLanguage(Language.Value, false);

            Enabled = file.Bind("General", "Enabled", true,
                new ConfigDescription(T("cfg.general.enabled")));
            MenuKey = file.Bind("General", "MenuKey", "F12",
                new ConfigDescription(T("cfg.general.menuKey")));
            CursorKey = file.Bind("General", "CursorKey", "LeftAlt",
                new ConfigDescription(T("cfg.general.cursorKey")));
            StealthKey = file.Bind("General", "StealthKey", "H",
                new ConfigDescription(T("cfg.general.stealthKey")));
            UiScale = file.Bind("General", "UiScale", 1.25f,
                new ConfigDescription(T("cfg.general.uiScale"), new AcceptableValueRange<float>(0.8f, 1.5f)));
            FontScale = file.Bind("General", "FontScale", 1.25f,
                new ConfigDescription(T("cfg.general.fontScale"), new AcceptableValueRange<float>(0.8f, 1.5f)));
            ScaleMigration = file.Bind("General", "ScaleMigration", 0,
                new ConfigDescription(T("cfg.general.scaleMigration")));
            ConfigRevision = file.Bind("General", "ConfigRevision", 0,
                new ConfigDescription(T("cfg.general.configRevision")));

            UnlockFps = file.Bind("System", "UnlockFps", false,
                new ConfigDescription(T("cfg.system.unlockFps")));
            MaxFps = file.Bind("System", "MaxFps", 0,
                new ConfigDescription(T("cfg.system.maxFps"), new AcceptableValueRange<int>(0, 360)));
            FpsTextScale = file.Bind("System", "FpsTextScale", 1f,
                new ConfigDescription(T("cfg.system.fpsTextScale"),
                    new AcceptableValueRange<float>(FpsCounterTweak.MinScale, FpsCounterTweak.MaxScale)));
            ShowFps = file.Bind("System", "ShowFps", true,
                new ConfigDescription(T("cfg.system.showFps")));
            TpsFovOffset = file.Bind("System", "TpsFovOffset", 0,
                new ConfigDescription(T("cfg.system.tpsFovOffset"),
                    new AcceptableValueRange<int>(FovController.MinOffset, FovController.MaxOffset)));
            FpFovOffset = file.Bind("System", "FpFovOffset", 0,
                new ConfigDescription(T("cfg.system.fpFovOffset"),
                    new AcceptableValueRange<int>(FovController.MinOffset, FovController.MaxOffset)));

            FirstPersonEnabled = file.Bind("FirstPerson", "Enabled", true,
                new ConfigDescription(T("cfg.fp.enabled")));
            AutoFreeLookInHolding = file.Bind("FirstPerson", "AutoFreeLookInHolding", true,
                new ConfigDescription(T("cfg.fp.autoFreeLookInHolding")));
            WheelFov = file.Bind("FirstPerson", "WheelFov", true,
                new ConfigDescription(T("cfg.fp.wheelFov")));
            ToggleKey = file.Bind("FirstPerson", "ToggleKey", "V",
                new ConfigDescription(T("cfg.fp.toggleKey")));
            FreeLookKey = file.Bind("FirstPerson", "FreeLookKey", "B",
                new ConfigDescription(T("cfg.fp.freeLookKey")));
            FullFreeLook = file.Bind("FirstPerson", "FullFreeLook", false,
                new ConfigDescription(T("cfg.fp.fullFreeLook")));
            YawLimit = file.Bind("FirstPerson", "YawLimit", 105f,
                new ConfigDescription(T("cfg.fp.yawLimit"), new AcceptableValueRange<float>(0f, 180f)));
            PitchUpLimit = file.Bind("FirstPerson", "PitchUpLimit", 60f,
                new ConfigDescription(T("cfg.fp.pitchUpLimit"), new AcceptableValueRange<float>(0f, 85f)));
            PitchDownLimit = file.Bind("FirstPerson", "PitchDownLimit", 60f,
                new ConfigDescription(T("cfg.fp.pitchDownLimit"), new AcceptableValueRange<float>(0f, 85f)));
            TurnSpeed = file.Bind("FirstPerson", "TurnSpeed", 360f,
                new ConfigDescription(T("cfg.fp.turnSpeed"), new AcceptableValueRange<float>(60f, 900f)));
            BackwardSpeedScale = file.Bind("FirstPerson", "BackwardSpeedScale", 0.8f,
                new ConfigDescription(T("cfg.fp.backwardSpeedScale"), new AcceptableValueRange<float>(0.1f, 1f)));
            Recenter = file.Bind("FirstPerson", "Recenter", false,
                new ConfigDescription(T("cfg.fp.recenter")));
            RecenterDelay = file.Bind("FirstPerson", "RecenterDelay", 1.5f,
                new ConfigDescription(T("cfg.fp.recenterDelay"), new AcceptableValueRange<float>(0f, 5f)));
            RecenterSpeed = file.Bind("FirstPerson", "RecenterSpeed", 180f,
                new ConfigDescription(T("cfg.fp.recenterSpeed"), new AcceptableValueRange<float>(10f, 720f)));
            RecenterPitch = file.Bind("FirstPerson", "RecenterPitch", true,
                new ConfigDescription(T("cfg.fp.recenterPitch")));
            OffsetX = file.Bind("FirstPerson", "OffsetX", 0f,
                new ConfigDescription(T("cfg.fp.offsetX"), new AcceptableValueRange<float>(-1f, 1f)));
            OffsetY = file.Bind("FirstPerson", "OffsetY", 0f,
                new ConfigDescription(T("cfg.fp.offsetY"), new AcceptableValueRange<float>(-1f, 1f)));
            OffsetZ = file.Bind("FirstPerson", "OffsetZ", 0f,
                new ConfigDescription(T("cfg.fp.offsetZ"), new AcceptableValueRange<float>(-1f, 1f)));
            HideMode = file.Bind("FirstPerson", "HideMode", 0,
                new ConfigDescription(T("cfg.fp.hideMode"), new AcceptableValueRange<int>(0, 2)));
            BodySkinHidePercent = file.Bind("FirstPerson", "BodySkinHidePercent", 50f,
                new ConfigDescription(T("cfg.fp.bodySkinHidePercent"), new AcceptableValueRange<float>(0f, 100f)));
            Sensitivity = file.Bind("FirstPerson", "Sensitivity", 1f,
                new ConfigDescription(T("cfg.fp.sensitivity"), new AcceptableValueRange<float>(0.1f, 5f)));
            NearClip = file.Bind("FirstPerson", "NearClip", 0.05f,
                new ConfigDescription(T("cfg.fp.nearClip"), new AcceptableValueRange<float>(0.01f, 0.2f)));
            Debug = file.Bind("General", "Debug", false,
                new ConfigDescription(T("cfg.general.debug")));

            if (ScaleMigration.Value < 1)
            {
                if (Mathf.Approximately(UiScale.Value, 1f)) UiScale.Value = 1.25f;
                if (Mathf.Approximately(FontScale.Value, 1f)) FontScale.Value = 1.25f;
                ScaleMigration.Value = 1;
                try { file.Save(); } catch { }
            }

            if (freshConfig) ImportLegacyConfig();

            LoadLegacyFov(file);

            Migrate();

            Plugin.Log?.LogInfo("[I18N] language=" + Langs.Code(S.Current) + " (" + S.Source + ")");
        }

        // ------------------------------------------------------------------ 语言

        /// <summary>把配置里的语言取值应用到文案层。返回解析后的语言。</summary>
        internal Lang ApplyLanguage(string value, bool save)
        {
            Lang lang = Langs.Resolve(value, out string source);
            S.SetLang(lang, source);
            if (save) SaveIfNeeded();
            return lang;
        }

        /// <summary>菜单里切换语言：写回配置并立即生效。</summary>
        internal void SetLanguage(string value)
        {
            if (Language != null && value != null) Language.Value = value;
            ApplyLanguage(Language?.Value, true);
        }

        private static string T(string key) => S.T(key);

        /// <summary>
        /// 读取旧版 FirstPerson/Fov（绝对角度）。只有在配置里确实存在时才读取，避免无端创建该键。
        /// </summary>
        private void LoadLegacyFov(ConfigFile file)
        {
            var definition = new ConfigDefinition("FirstPerson", "Fov");
            if (!file.ContainsKey(definition)) return;
            try
            {
                _legacyFovEntry = file.Bind("FirstPerson", "Fov", 0f,
                    new ConfigDescription(T("cfg.fp.fov"), new AcceptableValueRange<float>(0f, 120f)));
            }
            catch
            {
                _legacyFovEntry = null;
            }
        }

        /// <summary>
        /// 一次性迁移。只改仍是旧默认值的项，用户自己改过的配置不动。
        /// rev 1：自由视角键从鼠标左键改为 B（左键归还游戏，夜战推进对话不再被吞）。
        /// rev 2：删掉「夜战自动进入第一人称」，配置里残留的键一并清掉。
        /// rev 3：夜战第一人称默认自由视角，删除废弃的「夜战允许自由视角」开关，并清理残留的
        /// 「夜战自动进入第一人称」旧键。
        /// rev 4：FOV 改为系统基线 + 偏移。旧 FirstPerson/Fov 是绝对值，需要 game.cameraFOV
        /// 才能换算成 System/FpFovOffset，因此先记下待迁移值，等游戏配置就绪后由
        /// <see cref="CompleteFovMigration"/> 完成（见 Plugin.UpdateFrame）。
        /// </summary>
        private void Migrate()
        {
            if (ConfigRevision.Value >= CurrentRevision)
            {
                RemoveLegacyKey("FirstPerson", "Fov");
                return;
            }

            int revision = ConfigRevision.Value;
            if (revision < 1 && IsLegacyFreeLookKey(FreeLookKey.Value)) FreeLookKey.Value = "B";
            if (revision < 2) RemoveLegacyKey("FirstPerson", "RomanceAutoEnter");
            if (revision < 3)
            {
                RemoveLegacyKey("FirstPerson", "RomanceAutoEnter");
                RemoveLegacyKey("FirstPerson", "RomanceFreeLook");
            }
            if (revision < 4)
            {
                float legacy = _legacyFovEntry != null ? _legacyFovEntry.Value : 0f;
                if (legacy > 0.01f)
                {
                    _pendingLegacyFov = legacy;
                    // 先把已完成的旧迁移记下来；rev 4 等换算完成后再写。
                    ConfigRevision.Value = 3;
                    try { Source.Save(); } catch { }
                    return;
                }
                RemoveLegacyKey("FirstPerson", "Fov");
            }

            ConfigRevision.Value = CurrentRevision;
            try { Source.Save(); } catch { }
        }

        /// <summary>
        /// 用游戏的 cameraFOV 把旧版绝对 FOV 换算成相对偏移并完成 rev 4 迁移。
        /// 游戏配置尚不可读时返回 false，由调用方下一帧重试。
        /// </summary>
        internal bool CompleteFovMigration(float gameFov)
        {
            if (_pendingLegacyFov <= 0f) return false;
            if (!float.IsFinite(gameFov) || gameFov <= 0f) return false;

            float legacy = _pendingLegacyFov;
            int offset = Mathf.Clamp(Mathf.RoundToInt(legacy - gameFov),
                FovController.MinOffset, FovController.MaxOffset);
            FpFovOffset.Value = offset;
            _pendingLegacyFov = -1f;
            RemoveLegacyKey("FirstPerson", "Fov");
            ConfigRevision.Value = CurrentRevision;
            try { Source.Save(); } catch { }
            Plugin.Log?.LogInfo("[Config] migrated FirstPerson/Fov=" + legacy.ToString("0.##") +
                               " to System/FpFovOffset=" + offset + " (game FOV=" + gameFov.ToString("0.##") + ")");
            return true;
        }

        private void RemoveLegacyKey(string section, string key)
        {
            try { Source.Remove(new ConfigDefinition(section, key)); }
            catch { }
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
                Plugin.Log?.LogInfo("[Config] imported " + imported + " setting(s) from legacy " + LegacyGuid + ".cfg");
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning("[Config] legacy import failed: " + exception.Message);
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
