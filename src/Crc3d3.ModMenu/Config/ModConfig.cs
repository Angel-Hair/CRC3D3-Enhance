using BepInEx.Configuration;
using UnityEngine;

namespace Crc3d3.ModMenu
{
    internal sealed class ModConfig
    {
        internal readonly ConfigFile File;

        internal readonly ConfigEntry<bool> Enabled;
        internal readonly ConfigEntry<string> MenuKey;
        internal readonly ConfigEntry<float> UiScale;
        internal readonly ConfigEntry<float> FontScale;
        internal readonly ConfigEntry<int> ScaleMigration;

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
        internal readonly ConfigEntry<bool> Recenter;
        internal readonly ConfigEntry<float> RecenterDelay;
        internal readonly ConfigEntry<float> RecenterSpeed;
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
        internal Hotkey FreeLookHotkey => _freeLookHotkey.Get(FreeLookKey.Value, UnityEngine.KeyCode.Mouse0);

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
            File = file;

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
            FreeLookKey = file.Bind("FirstPerson", "FreeLookKey", "Mouse0",
                new ConfigDescription("按住自由转向的按键，默认鼠标左键。"));
            FullFreeLook = file.Bind("FirstPerson", "FullFreeLook", false,
                new ConfigDescription("完全自由转向：取消左右角度限制（俯仰仍限制 ±85°）。"));
            YawLimit = file.Bind("FirstPerson", "YawLimit", 105f,
                new ConfigDescription("自由转向和站定不动时，镜头相对身体的最大左右角度；移动时身体跟随镜头不受限。", new AcceptableValueRange<float>(0f, 180f)));
            PitchUpLimit = file.Bind("FirstPerson", "PitchUpLimit", 60f,
                new ConfigDescription("自由转向时向上最大角度。", new AcceptableValueRange<float>(0f, 85f)));
            PitchDownLimit = file.Bind("FirstPerson", "PitchDownLimit", 60f,
                new ConfigDescription("自由转向时向下最大角度。", new AcceptableValueRange<float>(0f, 85f)));
            Recenter = file.Bind("FirstPerson", "Recenter", false,
                new ConfigDescription("松开自由转向键后，等待一段时间让镜头缓慢回中。"));
            RecenterDelay = file.Bind("FirstPerson", "RecenterDelay", 1.5f,
                new ConfigDescription("回中前等待秒数。", new AcceptableValueRange<float>(0f, 5f)));
            RecenterSpeed = file.Bind("FirstPerson", "RecenterSpeed", 180f,
                new ConfigDescription("回中速度（度/秒）。", new AcceptableValueRange<float>(10f, 720f)));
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
                new ConfigDescription("夜战中允许按住自由转向键环视；关闭则只做固定眼位视角。"));
            Debug = file.Bind("General", "Debug", false,
                new ConfigDescription("输出详细状态日志。"));

            if (ScaleMigration.Value < 1)
            {
                if (Mathf.Approximately(UiScale.Value, 1f)) UiScale.Value = 1.25f;
                if (Mathf.Approximately(FontScale.Value, 1f)) FontScale.Value = 1.25f;
                ScaleMigration.Value = 1;
                try { file.Save(); } catch { }
            }
        }

        internal void SaveIfNeeded()
        {
            try { File.Save(); } catch { }
        }
    }
}




