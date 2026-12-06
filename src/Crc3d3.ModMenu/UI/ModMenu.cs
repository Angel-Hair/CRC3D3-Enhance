using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace Crc3d3.ModMenu
{
    internal sealed class HotkeyBinding
    {
        internal readonly string Id;
        internal readonly string Label;
        internal readonly string Description;
        internal readonly ConfigEntry<string> Entry;
        internal readonly Hotkey Default;

        internal Hotkey Value => Hotkey.Parse(Entry.Value, Default);

        internal HotkeyBinding(string id, string label, string description, ConfigEntry<string> entry, Hotkey fallback)
        {
            Id = id;
            Label = label;
            Description = description;
            Entry = entry;
            Default = fallback;
        }

        internal void Set(Hotkey hotkey)
        {
            Entry.Value = hotkey.ToConfigString();
        }
    }

    internal sealed class ModMenu : IDisposable
    {
        private const int WindowId = 0x4352434D;
        private readonly ModConfig _config;
        private readonly FirstPersonController _firstPerson;
        private readonly List<ModPage> _pages = new List<ModPage>();
        private readonly List<HotkeyBinding> _hotkeys = new List<HotkeyBinding>();
        private ModStyle _style;
        private Rect _rect = new Rect(30f, 40f, 0f, 0f);
        private Vector2 _scroll;
        private Vector2 _navScroll;
        private int _page;
        private float _labelWidth;
        private bool _ownsCursor;
        private CursorLockMode _savedLock;
        private bool _savedVisible;
        private HotkeyBinding _capture;
        private int _captureFrame;
        private string _status;
        private bool _statusError;

        internal static bool IsOpen { get; private set; }
        internal ModConfig Config => _config;
        internal ModStyle Style => _style;
        internal float LabelWidth => _labelWidth;
        internal IReadOnlyList<HotkeyBinding> Hotkeys => _hotkeys;
        internal string Status => _status;
        internal bool StatusError => _statusError;
        internal FirstPersonController FirstPerson => _firstPerson;

        internal event Action Opened;
        internal event Action Closed;

        internal ModMenu(ModConfig config, FirstPersonController firstPerson)
        {
            _config = config;
            _firstPerson = firstPerson;
            _pages.Add(new SystemPage());
            _pages.Add(new HotkeyPage());
            _pages.Add(new FirstPersonPage());

            RegisterHotkey("menu", "设置菜单", "打开/关闭本菜单", config.MenuKey, new Hotkey(KeyCode.F12));
            RegisterHotkey("firstperson", "第一人称切换", "城市/夜战第一人称开关", config.ToggleKey, new Hotkey(KeyCode.V));
            RegisterHotkey("freelook", "自由转向", "按住时自由转向；默认鼠标左键", config.FreeLookKey, new Hotkey(KeyCode.Mouse0));
        }

        private void RegisterHotkey(string id, string label, string description, ConfigEntry<string> entry, Hotkey fallback)
        {
            _hotkeys.Add(new HotkeyBinding(id, label, description, entry, fallback));
        }

        internal void Tick()
        {
            FpsMeter.Tick();

            if (!GameProbe.IsReady) return;

            if (_capture == null)
            {
                if (_config.MenuHotkey.IsDown())
                {
                    Toggle();
                    return;
                }
                if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
                {
                    Close();
                    return;
                }
            }

            if (!IsOpen) return;
        }

        internal void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        internal void Open()
        {
            if (IsOpen) return;
            if (!GameProbe.IsReady) return;
            _ownsCursor = Cursor.lockState != CursorLockMode.None || !Cursor.visible;
            _savedLock = Cursor.lockState;
            _savedVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            IsOpen = true;
            try { Opened?.Invoke(); } catch (Exception ex) { Plugin.Log?.LogError(ex); }
        }

        internal void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (_ownsCursor && Cursor.lockState == CursorLockMode.None && Cursor.visible)
            {
                Cursor.lockState = _savedLock;
                Cursor.visible = _savedVisible;
            }
            _ownsCursor = false;
            _capture = null;
            _config.SaveIfNeeded();
            try { Closed?.Invoke(); } catch (Exception ex) { Plugin.Log?.LogError(ex); }
        }

        internal void SetStatus(string text, bool error = false)
        {
            _status = text;
            _statusError = error;
        }

        internal void BeginCapture(HotkeyBinding binding)
        {
            _capture = binding;
            _captureFrame = Time.frameCount;
            SetStatus("请按下新的按键；Esc 取消。", false);
        }

        internal string FindConflict(HotkeyBinding binding, Hotkey candidate)
        {
            if (candidate.IsNone) return null;
            foreach (HotkeyBinding other in _hotkeys)
            {
                if (other == binding) continue;
                if (other.Value.Key == candidate.Key)
                    return "与“" + other.Label + "”使用同一个主键。";
            }
            if (GameKeys.TryGetValue(candidate.Key, out string gameAction))
                return "与游戏原生按键冲突：" + gameAction + "。";
            if (candidate.Key == KeyCode.F1)
                return "F1 是游戏原生光标锁定切换键。";
            return null;
        }

        private static readonly Dictionary<KeyCode, string> GameKeys = new Dictionary<KeyCode, string>
        {
            { KeyCode.E, "交互" },
            { KeyCode.Escape, "取消/菜单" },
            { KeyCode.M, "地图" },
            { KeyCode.Q, "随行切换" },
            { KeyCode.R, "牵手动作" },
            { KeyCode.P, "状态" },
            { KeyCode.T, "待办/推进时间" },
            { KeyCode.F1, "光标锁定切换" }
        };

        internal void Draw()
        {
            if (!IsOpen || Screen.width < 320 || Screen.height < 240) return;
            if (_style == null) _style = new ModStyle();
            float ui = _config.UiScale.Value;
            float font = _config.FontScale.Value;
            _style.ApplyScale(ui, font);
            float scale = Mathf.Clamp(ui, 0.8f, 1.5f);
            float width = Mathf.Min(1040f * scale, Screen.width - 16f);
            float height = Mathf.Min(660f * scale, Screen.height - 16f);
            if (Mathf.Abs(_rect.width - width) > 0.5f || Mathf.Abs(_rect.height - height) > 0.5f)
            {
                _rect.width = width;
                _rect.height = height;
            }
            _rect.x = Mathf.Clamp(_rect.x, 8f, Mathf.Max(8f, Screen.width - _rect.width - 8f));
            _rect.y = Mathf.Clamp(_rect.y, 8f, Mathf.Max(8f, Screen.height - _rect.height - 8f));
            _labelWidth = Mathf.Min(310f * scale, _rect.width * 0.45f);

            GUISkin oldSkin = GUI.skin;
            bool oldEnabled = GUI.enabled;
            try
            {
                GUI.skin = _style.Skin;
                _rect = GUI.Window(WindowId, _rect, DrawWindow, string.Empty, GUIStyle.none);
            }
            finally
            {
                GUI.skin = oldSkin;
                GUI.enabled = oldEnabled;
            }
        }

        private void DrawWindow(int id)
        {
            if (_capture != null && Time.frameCount != _captureFrame && HandleCapture())
                return;

            float width = _rect.width;
            float height = _rect.height;
            float header = _style.Unit(42f);
            float navWidth = Mathf.Min(width * 0.24f, _style.Unit(235f));
            ModStyle.Paint(new Rect(0, 0, width, height), ModStyle.Panel);
            ModStyle.Paint(new Rect(0, 0, width, header), ModStyle.Header);
            ModStyle.Paint(new Rect(0, header, navWidth, height - header), ModStyle.Sidebar);
            ModStyle.Paint(new Rect(navWidth, header, 1f, height - header), ModStyle.Line);

            GUI.Label(new Rect(_style.Unit(16f), 0, width - _style.Unit(70f), header),
                "CRC3D3体验增强插件", _style.Title);
            if (GUI.Button(new Rect(width - _style.Unit(44f), _style.Unit(8f), _style.Unit(30f), _style.Unit(26f)),
                    "×", _style.Button))
                Close();

            float navY = header + _style.Unit(12f);
            _navScroll = GUI.BeginScrollView(new Rect(0, navY, navWidth, height - navY - _style.Unit(8f)),
                _navScroll, new Rect(0, 0, navWidth - _style.Unit(8f), _pages.Count * _style.Unit(42f)));
            for (int i = 0; i < _pages.Count; i++)
            {
                GUIStyle style = i == _page ? _style.NavSelected : _style.Nav;
                if (GUI.Button(new Rect(_style.Unit(10f), i * _style.Unit(42f), navWidth - _style.Unit(20f),
                        _style.Unit(34f)), _pages[i].Title, style))
                {
                    _page = i;
                    _scroll = Vector2.zero;
                    _status = null;
                }
            }
            GUI.EndScrollView();

            float contentX = navWidth + _style.Unit(16f);
            float contentWidth = width - contentX - _style.Unit(16f);
            GUI.Label(new Rect(contentX, header + _style.Unit(8f), contentWidth, _style.Unit(28f)),
                _pages[_page].Title, _style.PageTitle);

            float bodyTop = header + _style.Unit(44f);
            float bodyHeight = height - bodyTop - _style.Unit(58f);
            _scroll = GUI.BeginScrollView(new Rect(contentX, bodyTop, contentWidth, bodyHeight),
                _scroll, new Rect(0, 0, contentWidth - _style.Unit(18f), 1400f * _style.Unit(1f)));
            GUILayout.BeginVertical(GUILayout.Width(contentWidth - _style.Unit(22f)));
            try
            {
                _pages[_page].Draw(this);
            }
            catch (Exception ex)
            {
                GUILayout.Label("页面绘制失败：" + ex.Message, _style.Error);
                Plugin.Log?.LogError(ex);
            }
            finally
            {
                GUILayout.EndVertical();
                GUI.EndScrollView();
            }

            float footerY = height - _style.Unit(48f);
            ModStyle.Paint(new Rect(0, footerY, width, _style.Unit(48f)), ModStyle.Header);
            string status = _status;
            if (string.IsNullOrEmpty(status))
            {
                status = _config.ShowFps.Value
                    ? "FPS " + FpsMeter.Value + "   ·   " + (IsOpen ? "菜单已打开" : string.Empty)
                    : "菜单已打开";
            }
            GUI.Label(new Rect(contentX, footerY + _style.Unit(4f), contentWidth, _style.Unit(38f)),
                status, _statusError ? _style.Error : _style.Status);

            if (_capture != null)
            {
                Rect box = new Rect(width * 0.5f - _style.Unit(210f), height * 0.5f - _style.Unit(55f),
                    _style.Unit(420f), _style.Unit(110f));
                ModStyle.Paint(box, new Color(0.05f, 0.07f, 0.10f, 0.98f));
                GUI.Label(new Rect(box.x + _style.Unit(16f), box.y + _style.Unit(14f),
                        box.width - _style.Unit(32f), _style.Unit(30f)),
                    "改键：" + _capture.Label, _style.Heading);
                GUI.Label(new Rect(box.x + _style.Unit(16f), box.y + _style.Unit(48f),
                        box.width - _style.Unit(32f), _style.Unit(50f)),
                    "按下新按键，Esc 取消。支持鼠标左/右/中键。", _style.Body);
            }

            GUI.DragWindow(new Rect(0, 0, width - _style.Unit(56f), header));
        }

        private bool HandleCapture()
        {
            Event e = Event.current;
            if (e == null) return false;

            if (e.type == EventType.KeyDown)
            {
                KeyCode key = e.keyCode;
                if (key == KeyCode.Escape)
                {
                    _capture = null;
                    SetStatus("已取消改键。");
                    e.Use();
                    return true;
                }
                if (key == KeyCode.None || IsModifierOnly(key)) return false;
                ApplyCapture(new Hotkey(key, e.control, e.alt, e.shift));
                e.Use();
                return true;
            }
            if (e.type == EventType.MouseDown && e.button >= 0 && e.button <= 2)
            {
                ApplyCapture(new Hotkey(KeyCode.Mouse0 + e.button, e.control, e.alt, e.shift));
                e.Use();
                return true;
            }
            return false;
        }

        private void ApplyCapture(Hotkey hotkey)
        {
            HotkeyBinding binding = _capture;
            _capture = null;
            if (binding == null) return;
            string conflict = FindConflict(binding, hotkey);
            if (conflict != null)
            {
                SetStatus("未保存：" + conflict + " 请换一个键，或先在游戏里改掉原生键。", true);
                return;
            }
            binding.Set(hotkey);
            _config.SaveIfNeeded();
            SetStatus("已设置为 " + hotkey.DisplayName() + "。");
        }

        private static bool IsModifierOnly(KeyCode key)
        {
            return key == KeyCode.LeftControl || key == KeyCode.RightControl ||
                   key == KeyCode.LeftShift || key == KeyCode.RightShift ||
                   key == KeyCode.LeftAlt || key == KeyCode.RightAlt;
        }

        public void Dispose()
        {
            if (IsOpen) Close();
            _style?.Dispose();
            _style = null;
        }
    }
}

