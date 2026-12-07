using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.EventSystems;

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
        private const float DesignWidth = 1060f;
        private const float DesignHeight = 700f;

        private struct NumberCache
        {
            internal float Value;
            internal string Format;
            internal string Text;
        }

        private readonly ModConfig _config;
        private readonly FirstPersonController _firstPerson;
        private readonly List<ModPage> _pages = new List<ModPage>();
        private readonly List<HotkeyBinding> _hotkeys = new List<HotkeyBinding>();
        private readonly Dictionary<object, float> _drafts = new Dictionary<object, float>();
        private readonly Dictionary<object, NumberCache> _numbers = new Dictionary<object, NumberCache>();

        private ModStyle _style;
        private Rect _rect = new Rect(30f, 40f, 0f, 0f);
        private Vector2 _scroll;
        private int _page;
        private bool _ownsCursor;
        private CursorLockMode _savedLock;
        private bool _savedVisible;
        private HotkeyBinding _capture;
        private int _captureFrame;
        private string _status;
        private bool _statusError;
        private EventSystem _blockedEventSystem;
        private bool _blockedEventSystemWasEnabled;

        internal static bool IsOpen { get; private set; }
        internal ModConfig Config => _config;
        internal ModStyle Style => _style;
        internal IReadOnlyList<HotkeyBinding> Hotkeys => _hotkeys;
        internal FirstPersonController FirstPerson => _firstPerson;
        internal float BodyWidth { get; private set; }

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

        private void RegisterHotkey(string id, string label, string description, ConfigEntry<string> entry,
            Hotkey fallback)
        {
            _hotkeys.Add(new HotkeyBinding(id, label, description, entry, fallback));
        }

        // ------------------------------------------------------------------ 生命周期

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

            if (IsOpen) SuppressGameUi();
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
            SuppressGameUi();
            try { Opened?.Invoke(); } catch (Exception ex) { Plugin.Log?.LogError(ex); }
        }

        internal void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            CommitDrafts(true);
            RestoreGameUi();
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

        /// <summary>
        /// 菜单是 IMGUI，挡不住游戏自己的 uGUI：必须临时停掉游戏的 EventSystem，
        /// 否则点在菜单上的鼠标会穿透到下面的游戏按钮。
        /// </summary>
        private void SuppressGameUi()
        {
            try
            {
                EventSystem system = EventSystem.current;
                if (system == null) return;
                if (_blockedEventSystem != system)
                {
                    RestoreGameUi();
                    _blockedEventSystem = system;
                    _blockedEventSystemWasEnabled = system.enabled;
                }
                if (system.enabled) system.enabled = false;
            }
            catch { }
        }

        private void RestoreGameUi()
        {
            try
            {
                if (_blockedEventSystem != null && _blockedEventSystemWasEnabled) _blockedEventSystem.enabled = true;
            }
            catch { }
            _blockedEventSystem = null;
        }

        internal void SetStatus(string text, bool error = false)
        {
            _status = text;
            _statusError = error;
        }

        // ------------------------------------------------------------------ 配置草案

        internal float GetDraft(object key, float fallback)
        {
            float value;
            return key != null && _drafts.TryGetValue(key, out value) ? value : fallback;
        }

        internal void SetDraft(object key, float value)
        {
            if (key == null) return;
            _drafts[key] = value;
        }

        internal void CommitDrafts(bool force)
        {
            if (_drafts.Count == 0) return;
            if (!force && Input.GetMouseButton(0)) return;
            foreach (KeyValuePair<object, float> pair in _drafts)
            {
                ConfigEntry<float> entry = pair.Key as ConfigEntry<float>;
                if (entry == null) continue;
                entry.Value = pair.Value;
            }
            _drafts.Clear();
            _config.SaveIfNeeded();
        }

        internal void ConfigTouched()
        {
            _config.SaveIfNeeded();
        }

        internal string FormatNumber(object key, float value, string format)
        {
            if (string.IsNullOrEmpty(format)) format = "0.##";
            NumberCache cache;
            if (key != null && _numbers.TryGetValue(key, out cache) && Mathf.Approximately(cache.Value, value) &&
                cache.Format == format)
            {
                return cache.Text;
            }
            cache = new NumberCache { Value = value, Format = format, Text = value.ToString(format) };
            if (key != null) _numbers[key] = cache;
            return cache.Text;
        }

        // ------------------------------------------------------------------ 改键

        internal void BeginCapture(HotkeyBinding binding)
        {
            _capture = binding;
            _captureFrame = Time.frameCount;
            SetStatus("请按下新的按键；Esc 取消。");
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
            string gameAction;
            if (GameKeys.TryGetValue(candidate.Key, out gameAction))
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

        private bool HandleCapture()
        {
            Event current = Event.current;
            if (current == null) return false;

            if (current.type == EventType.KeyDown)
            {
                KeyCode key = current.keyCode;
                if (key == KeyCode.Escape)
                {
                    _capture = null;
                    SetStatus("已取消改键。");
                    current.Use();
                    return true;
                }
                if (key == KeyCode.None || IsModifierOnly(key)) return false;
                ApplyCapture(new Hotkey(key, current.control, current.alt, current.shift));
                current.Use();
                return true;
            }
            if (current.type == EventType.MouseDown && current.button >= 0 && current.button <= 2)
            {
                ApplyCapture(new Hotkey(KeyCode.Mouse0 + current.button, current.control, current.alt, current.shift));
                current.Use();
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
            ConfigTouched();
            SetStatus("已设置为 " + hotkey.DisplayName() + "。");
        }

        private static bool IsModifierOnly(KeyCode key)
        {
            return key == KeyCode.LeftControl || key == KeyCode.RightControl ||
                   key == KeyCode.LeftShift || key == KeyCode.RightShift ||
                   key == KeyCode.LeftAlt || key == KeyCode.RightAlt;
        }

        // ------------------------------------------------------------------ 绘制

        internal void Draw()
        {
            if (!IsOpen) return;
            if (Screen.width < 520 || Screen.height < 400) return;

            if (_style == null) _style = new ModStyle();
            _style.ApplyScale(_config.UiScale.Value, _config.FontScale.Value);
            CommitDrafts(false);

            float scale = Mathf.Clamp(_config.UiScale.Value, 0.8f, 1.5f);
            float width = Mathf.Min(DesignWidth * scale, Screen.width - 24f);
            float height = Mathf.Min(DesignHeight * scale, Screen.height - 24f);
            _rect.width = width;
            _rect.height = height;
            _rect.x = Mathf.Clamp(_rect.x, 8f, Mathf.Max(8f, Screen.width - width - 8f));
            _rect.y = Mathf.Clamp(_rect.y, 8f, Mathf.Max(8f, Screen.height - height - 8f));

            GUISkin previousSkin = GUI.skin;
            bool previousEnabled = GUI.enabled;
            try
            {
                GUI.skin = _style.Skin;
                _rect = GUI.Window(WindowId, _rect, DrawWindow, GUIContent.none, GUIStyle.none);
            }
            finally
            {
                GUI.skin = previousSkin;
                GUI.enabled = previousEnabled;
            }

            DrawTooltip();
        }

        private void DrawWindow(int id)
        {
            if (_capture != null && Time.frameCount != _captureFrame && HandleCapture()) return;

            ModStyle style = _style;
            float width = _rect.width;
            float height = _rect.height;
            float headerHeight = style.Unit(Theme.HeaderHeight);
            float footerHeight = style.Unit(Theme.FooterHeight);
            float sidebarWidth = Mathf.Min(style.Unit(Theme.SidebarWidth), width * 0.3f);

            style.WindowBg.Draw(new Rect(0f, 0f, width, height), false, false, false, false);
            style.HeaderBg.Draw(new Rect(1f, 1f, width - 2f, headerHeight), false, false, false, false);
            style.FooterBg.Draw(new Rect(1f, height - footerHeight - 1f, width - 2f, footerHeight), false, false,
                false, false);
            style.Paint(new Rect(1f, headerHeight, sidebarWidth, height - headerHeight - footerHeight),
                Theme.SidebarFill);
            style.Paint(new Rect(sidebarWidth + 1f, headerHeight, 1f, height - headerHeight - footerHeight),
                Theme.Divider);

            DrawHeader(width, headerHeight);
            DrawSidebar(sidebarWidth, headerHeight, height - footerHeight);

            float contentX = sidebarWidth + style.Unit(22f);
            float contentWidth = width - contentX - style.Unit(22f);
            float bodyTop = headerHeight + style.Unit(10f);
            float pageTitleHeight = style.Unit(Theme.PageTitleHeight);

            GUI.Label(new Rect(contentX, bodyTop, contentWidth, pageTitleHeight), _pages[_page].Title,
                style.PageTitle);

            Rect scrollRect = new Rect(contentX, bodyTop + pageTitleHeight, contentWidth,
                Mathf.Max(style.Unit(80f), height - footerHeight - bodyTop - pageTitleHeight - style.Unit(10f)));
            BodyWidth = contentWidth;
            DrawPage(scrollRect);

            DrawFooter(width, height - footerHeight, footerHeight, contentX);

            if (_capture != null) DrawCaptureOverlay(width, height);

            style.WindowOutline.Draw(new Rect(0f, 0f, width, height), false, false, false, false);
            GUI.DragWindow(new Rect(0f, 0f, width - style.Unit(60f), headerHeight));
        }

        private void DrawHeader(float width, float headerHeight)
        {
            ModStyle style = _style;
            GUI.Label(new Rect(style.Unit(18f), 1f, width * 0.6f, headerHeight), PluginInfo.Name, style.Title);

            if (_config.ShowFps.Value)
            {
                Rect chip = new Rect(width - style.Unit(116f), 1f + (headerHeight - style.Unit(22f)) * 0.5f,
                    style.Unit(64f), style.Unit(22f));
                style.ChipBg.Draw(chip, false, false, false, false);
                GUI.Label(chip, FpsMeter.Value + " FPS", style.ChipLabel);
            }

            Rect close = new Rect(width - style.Unit(44f), style.Unit(15f), style.Unit(26f), style.Unit(26f));
            if (GUI.Button(close, "×", style.Button)) Close();
        }

        private void DrawSidebar(float sidebarWidth, float top, float bottom)
        {
            ModStyle style = _style;
            float y = top + style.Unit(12f);
            float itemHeight = style.Unit(34f);
            float step = style.Unit(40f);
            for (int i = 0; i < _pages.Count; i++)
            {
                Rect rect = new Rect(style.Unit(10f), y + i * step, sidebarWidth - style.Unit(20f), itemHeight);
                if (DrawNavItem(rect, _pages[i].Title, i == _page))
                {
                    _page = i;
                    _scroll = Vector2.zero;
                    _status = null;
                    _statusError = false;
                }
            }
        }

        private bool DrawNavItem(Rect rect, string title, bool selected)
        {
            ModStyle style = _style;
            bool hover = rect.Contains(Event.current.mousePosition);
            if (selected) style.NavSelected.Draw(rect, false, false, false, false);
            else if (hover) style.NavHover.Draw(rect, false, false, false, false);
            if (selected)
                style.Paint(new Rect(rect.x, rect.y + style.Unit(8f), style.Unit(3f), rect.height - style.Unit(16f)),
                    Theme.Accent);
            GUI.Label(new Rect(rect.x + style.Unit(16f), rect.y, rect.width - style.Unit(16f), rect.height), title,
                selected ? style.NavLabelOn : style.NavLabel);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private void DrawPage(Rect scrollRect)
        {
            ModStyle style = _style;
            GUILayout.BeginArea(scrollRect);
            try
            {
                using (var scope = new GUILayout.ScrollViewScope(_scroll, false, true))
                {
                    _scroll = scope.scrollPosition;
                    PageBuilder builder = new PageBuilder(this);
                    try
                    {
                        _pages[_page].Draw(builder);
                    }
                    catch (Exception exception)
                    {
                        GUILayout.Label("页面绘制失败：" + exception.Message, style.Error);
                        Plugin.Log?.LogError(exception);
                    }
                    builder.Finish();
                }
            }
            finally
            {
                GUILayout.EndArea();
            }
        }

        private void DrawFooter(float width, float top, float footerHeight, float contentX)
        {
            ModStyle style = _style;
            string status = _status;
            if (string.IsNullOrEmpty(status))
            {
                status = _config.ShowFps.Value
                    ? "FPS " + FpsMeter.Value + "   ·   菜单已打开"
                    : "菜单已打开";
            }
            float textWidth = width - contentX * 2f;
            GUI.Label(new Rect(contentX, top, textWidth, footerHeight), status,
                _statusError ? style.Error : style.Status);
            GUI.Label(new Rect(width - contentX - style.Unit(240f), top, style.Unit(240f), footerHeight),
                "F12 关闭菜单 · Esc 退出", style.StatusRight);
        }

        private void DrawCaptureOverlay(float width, float height)
        {
            ModStyle style = _style;
            style.Paint(new Rect(0f, 0f, width, height), Theme.Overlay);

            float boxWidth = Mathf.Min(style.Unit(430f), width - style.Unit(40f));
            float boxHeight = style.Unit(122f);
            Rect box = new Rect((width - boxWidth) * 0.5f, (height - boxHeight) * 0.5f, boxWidth, boxHeight);
            style.Card.Draw(box, false, false, false, false);
            GUI.Label(new Rect(box.x + style.Unit(18f), box.y + style.Unit(16f), boxWidth - style.Unit(36f),
                style.Unit(26f)), "改键：" + _capture.Label, style.PageTitle);
            GUI.Label(new Rect(box.x + style.Unit(18f), box.y + style.Unit(52f), boxWidth - style.Unit(36f),
                style.Unit(56f)), "按下新的按键，Esc 取消。支持鼠标左/右/中键，可与 Ctrl/Alt/Shift 组合。",
                style.Hint);
        }

        private void DrawTooltip()
        {
            string text = GUI.tooltip;
            if (string.IsNullOrEmpty(text) || _style == null || _style.Skin == null) return;

            GUIContent content = PageBuilder.Content(text, null);
            float maxWidth = _style.Unit(320f);
            float textWidth = Mathf.Min(maxWidth, _style.TooltipLabel.CalcSize(content).x);
            float textHeight = _style.TooltipLabel.CalcHeight(content, textWidth);
            float width = textWidth + _style.Unit(20f);
            float height = textHeight + _style.Unit(12f);

            Vector2 mouse = Event.current != null ? Event.current.mousePosition : Vector2.zero;
            float x = Mathf.Min(mouse.x + _style.Unit(18f), Screen.width - width - 8f);
            float y = Mathf.Min(mouse.y + _style.Unit(20f), Screen.height - height - 8f);

            GUISkin previous = GUI.skin;
            try
            {
                GUI.skin = _style.Skin;
                _style.TooltipBg.Draw(new Rect(x, y, width, height), false, false, false, false);
                GUI.Label(new Rect(x + _style.Unit(10f), y + _style.Unit(6f), textWidth, textHeight), content,
                    _style.TooltipLabel);
            }
            finally
            {
                GUI.skin = previous;
            }
        }

        public void Dispose()
        {
            if (IsOpen) Close();
            RestoreGameUi();
            _style?.Dispose();
            _style = null;
            _drafts.Clear();
            _numbers.Clear();
        }
    }
}
