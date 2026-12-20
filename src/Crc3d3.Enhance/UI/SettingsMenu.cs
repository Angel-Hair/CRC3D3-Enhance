using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace Crc3d3.Enhance
{
    internal sealed class HotkeyBinding
    {
        internal readonly string Id;
        internal readonly ConfigEntry<string> Entry;
        internal readonly Hotkey Default;

        private readonly string _labelKey;
        private readonly string _descriptionKey;

        internal Hotkey Value => Hotkey.Parse(Entry.Value, Default);

        /// <summary>界面显示名。存 key 而不是成品文本，切换语言后能立刻跟着变。</summary>
        internal string Label => S.T(_labelKey);

        internal string DescriptionText => S.T(_descriptionKey);

        internal HotkeyBinding(string id, string labelKey, string descriptionKey, ConfigEntry<string> entry,
            Hotkey fallback)
        {
            Id = id;
            _labelKey = labelKey;
            _descriptionKey = descriptionKey;
            Entry = entry;
            Default = fallback;
        }

        internal void Set(Hotkey hotkey)
        {
            Entry.Value = hotkey.ToConfigString();
        }
    }

    internal sealed class SettingsMenu : IDisposable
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
        private readonly GlobalStealthController _stealth;
        private readonly FovController _fov;
        private readonly List<ModPage> _pages = new List<ModPage>();
        private readonly AboutPage _aboutPage = new AboutPage();
        private readonly List<HotkeyBinding> _hotkeys = new List<HotkeyBinding>();
        private readonly Dictionary<object, float> _drafts = new Dictionary<object, float>();
        private readonly Dictionary<object, NumberCache> _numbers = new Dictionary<object, NumberCache>();

        private ModStyle _style;
        private Rect _rect = new Rect(30f, 40f, 0f, 0f);
        private Vector2 _scroll;
        private float _contentHeight;
        private int _page;
        private bool _showAbout = true;
        private bool _ownsCursor;
        private CursorLockMode _savedLock;
        private bool _savedVisible;
        private HotkeyBinding _capture;
        private int _captureFrame;
        private string _status;
        private bool _statusError;
        private readonly UiBlocker _uiBlocker = new UiBlocker();

        internal static bool IsOpen { get; private set; }
        internal ModConfig Config => _config;
        internal ModStyle Style => _style;
        internal IReadOnlyList<HotkeyBinding> Hotkeys => _hotkeys;
        internal FirstPersonController FirstPerson => _firstPerson;
        internal GlobalStealthController Stealth => _stealth;
        internal FovController Fov => _fov;
        internal float BodyWidth { get; private set; }

        internal event Action Opened;
        internal event Action Closed;

        private ModPage CurrentPage => _showAbout ? _aboutPage : _pages[_page];

        internal SettingsMenu(ModConfig config, FirstPersonController firstPerson, GlobalStealthController stealth,
            FovController fov)
        {
            _config = config;
            _firstPerson = firstPerson;
            _stealth = stealth;
            _fov = fov;
            _pages.Add(new SystemPage());
            _pages.Add(new HotkeyPage());
            _pages.Add(new FirstPersonPage());

            RegisterHotkey("menu", "hk.menu.label", "hk.menu.desc", config.MenuKey, new Hotkey(KeyCode.F12));
            RegisterHotkey("cursor", "hk.cursor.label", "hk.cursor.desc", config.CursorKey,
                new Hotkey(KeyCode.LeftAlt));
            RegisterHotkey("firstperson", "hk.firstPerson.label", "hk.firstPerson.desc", config.ToggleKey,
                new Hotkey(KeyCode.V));
            RegisterHotkey("freelook", "hk.freeLook.label", "hk.freeLook.desc", config.FreeLookKey,
                new Hotkey(KeyCode.B));
            RegisterHotkey("stealth", "hk.stealth.label", "hk.stealth.desc", config.StealthKey,
                new Hotkey(KeyCode.H));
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

            if (IsOpen) _uiBlocker.Keep();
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
            _uiBlocker.Enable();
            try { Opened?.Invoke(); } catch (Exception ex) { Plugin.Log?.LogError(ex); }
        }

        internal void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            CommitDrafts(true);
            _uiBlocker.Disable();
            if (_ownsCursor && Cursor.lockState == CursorLockMode.None && Cursor.visible)
            {
                Cursor.lockState = _savedLock;
                // 还原到锁定状态时不要写 visible：Locked 由引擎隐藏，写 true 会把光标顶出来。
                if (_savedLock != CursorLockMode.Locked)
                    Cursor.visible = _savedVisible || !FirstPersonController.IsActive;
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
                if (pair.Key is ConfigEntry<float> floatEntry)
                {
                    floatEntry.Value = pair.Value;
                    continue;
                }
                if (pair.Key is ConfigEntry<int> intEntry)
                {
                    intEntry.Value = Mathf.RoundToInt(pair.Value);
                }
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
            cache = new NumberCache { Value = value, Format = format, Text = Format(value, format) };
            if (key != null) _numbers[key] = cache;
            return cache.Text;
        }

        /// <summary>
        /// 按自定义格式输出数值。
        ///
        /// .NET 的自定义格式串里 <c>%</c> 是"乘以 100 再补一个百分号"的说明符，
        /// 直接写 "0%" 会把 50 打成 5000%。菜单里的 % 一律是字面量，这里统一转义。
        /// </summary>
        private static string Format(float value, string format)
        {
            if (format.IndexOf('%') >= 0) format = format.Replace("%", "'%'");
            return value.ToString(format);
        }

        // ------------------------------------------------------------------ 改键

        internal void BeginCapture(HotkeyBinding binding)
        {
            _capture = binding;
            _captureFrame = Time.frameCount;
            SetStatus(S.T("menu.status.capture.request"));
        }

        internal string FindConflict(HotkeyBinding binding, Hotkey candidate)
        {
            if (candidate.IsNone) return null;
            foreach (HotkeyBinding other in _hotkeys)
            {
                if (other == binding) continue;
                if (other.Value.Key == candidate.Key)
                    return S.T("menu.status.capture.conflictBinding", other.Label);
            }
            string gameAction = GameKeyAction(candidate.Key);
            if (gameAction != null)
                return S.T("menu.status.capture.conflictGame", gameAction);
            return null;
        }

        /// <summary>
        /// 游戏支持改键（InputManager.KeyCodeTable），所以冲突检查读运行时表而不是写死键位。
        /// 表在游戏初始化前是空的，那段时间不会报冲突。
        /// </summary>
        private static string GameKeyAction(KeyCode key)
        {
            if (key == KeyCode.F1) return S.T("game.action.cursorLock");
            try
            {
                foreach (KeyValuePair<CRC.VirtualKeyCode, KeyCode> pair in CRC.InputManager.KeyCodeTable)
                {
                    if (pair.Value != key) continue;
                    string action;
                    if (GameActions.TryGetValue(pair.Key, out action)) return S.T(action);
                }
            }
            catch { }
            return null;
        }

        private static readonly Dictionary<CRC.VirtualKeyCode, string> GameActions =
            new Dictionary<CRC.VirtualKeyCode, string>
            {
                { CRC.VirtualKeyCode.Interact, "game.action.interact" },
                { CRC.VirtualKeyCode.Cancel, "game.action.cancel" },
                { CRC.VirtualKeyCode.OpenMenu, "game.action.openMenu" },
                { CRC.VirtualKeyCode.OpenMapUI, "game.action.openMap" },
                { CRC.VirtualKeyCode.ToggleWalkTogetherType, "game.action.toggleWalkTogether" },
                { CRC.VirtualKeyCode.CallChangeHoldingScript, "game.action.callChangeHolding" },
                { CRC.VirtualKeyCode.OpenStatusUI, "game.action.openStatus" },
                { CRC.VirtualKeyCode.OpenToDoListUI, "game.action.openTodo" },
                { CRC.VirtualKeyCode.AdvanceTimeSection, "game.action.advanceTime" }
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
                    SetStatus(S.T("menu.status.capture.canceled"));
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
                SetStatus(S.T("menu.status.capture.rejected", conflict), true);
                return;
            }
            binding.Set(hotkey);
            ConfigTouched();
            SetStatus(S.T("menu.status.capture.applied", hotkey.DisplayName()));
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

            ModStyle.DrawPanel(style.WindowBg, new Rect(0f, 0f, width, height));
            ModStyle.DrawPanel(style.HeaderBg, new Rect(1f, 1f, width - 2f, headerHeight));
            ModStyle.DrawPanel(style.FooterBg, new Rect(1f, height - footerHeight - 1f, width - 2f, footerHeight));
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

            GUI.Label(new Rect(contentX, bodyTop, contentWidth, pageTitleHeight), CurrentPage.Title,
                style.PageTitle);

            Rect scrollRect = new Rect(contentX, bodyTop + pageTitleHeight, contentWidth,
                Mathf.Max(style.Unit(80f), height - footerHeight - bodyTop - pageTitleHeight - style.Unit(10f)));
            BodyWidth = contentWidth;
            DrawPage(scrollRect);

            DrawFooter(width, height - footerHeight, footerHeight, contentX);

            if (_capture != null) DrawCaptureOverlay(width, height);

            ModStyle.DrawPanel(style.WindowOutline, new Rect(0f, 0f, width, height));
            GUI.DragWindow(new Rect(0f, 0f, width - style.Unit(60f), headerHeight));
        }

        private void DrawHeader(float width, float headerHeight)
        {
            ModStyle style = _style;
            GUI.Label(new Rect(style.Unit(18f), 1f, width * 0.6f, headerHeight), S.T("app.name"), style.Title);

            if (_config.ShowFps.Value)
            {
                Rect chip = new Rect(width - style.Unit(116f), 1f + (headerHeight - style.Unit(22f)) * 0.5f,
                    style.Unit(64f), style.Unit(22f));
                ModStyle.DrawPanel(style.ChipBg, chip);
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
                if (DrawNavItem(rect, _pages[i].Title, !_showAbout && i == _page))
                {
                    _showAbout = false;
                    _page = i;
                    _scroll = Vector2.zero;
                    _contentHeight = 0f;
                    _status = null;
                    _statusError = false;
                }
            }
        }

        private bool DrawNavItem(Rect rect, string title, bool selected)
        {
            ModStyle style = _style;
            bool hover = rect.Contains(Event.current.mousePosition);
            if (selected) ModStyle.DrawPanel(style.NavSelected, rect);
            else if (hover) ModStyle.DrawPanel(style.NavHover, rect);
            if (selected)
                style.Paint(new Rect(rect.x, rect.y + style.Unit(8f), style.Unit(3f), rect.height - style.Unit(16f)),
                    Theme.Accent);
            GUI.Label(new Rect(rect.x + style.Unit(16f), rect.y, rect.width - style.Unit(16f), rect.height), title,
                selected ? style.NavLabelOn : style.NavLabel);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private void DrawPage(Rect viewRect)
        {
            ModStyle style = _style;
            // 内容区完全手写坐标，不再有任何 GUILayout group：
            // 滚动条宽度固定预留，内容高度用上一帧量到的值。
            float contentWidth = Mathf.Max(style.Unit(200f),
                viewRect.width - style.Unit(Theme.ScrollbarWidth) - style.Unit(6f));
            float contentHeight = _contentHeight > 0f ? _contentHeight : viewRect.height;

            _scroll = GUI.BeginScrollView(viewRect, _scroll, new Rect(0f, 0f, contentWidth, contentHeight));
            PageBuilder builder = new PageBuilder(this, contentWidth);
            try
            {
                try
                {
                    CurrentPage.Draw(builder);
                }
                catch (Exception exception)
                {
                    builder.Error(S.T("menu.pageError", exception.Message));
                    Plugin.Log?.LogError(exception);
                }
            }
            finally
            {
                builder.Finish();
                _contentHeight = builder.ContentHeight + style.Unit(8f);
                GUI.EndScrollView();
            }
        }

        private void DrawFooter(float width, float top, float footerHeight, float contentX)
        {
            ModStyle style = _style;
            string status = _status;
            if (string.IsNullOrEmpty(status))
            {
                status = _config.ShowFps.Value
                    ? S.T("menu.footer.fps", FpsMeter.Value)
                    : S.T("menu.footer.open");
            }
            float textWidth = width - contentX * 2f;
            GUI.Label(new Rect(contentX, top, textWidth, footerHeight), status,
                _statusError ? style.Error : style.Status);
            GUI.Label(new Rect(width - contentX - style.Unit(240f), top, style.Unit(240f), footerHeight),
                S.T("menu.footer.hint", _config.MenuHotkey.DisplayName()), style.StatusRight);
            DrawAboutButton(top, footerHeight);
        }

        private void DrawAboutButton(float top, float footerHeight)
        {
            ModStyle style = _style;
            float size = style.Unit(Theme.FooterIconSize);
            float margin = style.Unit(Theme.FooterIconMargin);
            Rect icon = new Rect(margin, top + (footerHeight - size) * 0.5f, size, size);
            float padding = style.Unit(5f);
            Rect hit = new Rect(icon.x - padding, icon.y - padding, icon.width + padding * 2f,
                icon.height + padding * 2f);
            Event current = Event.current;
            bool hover = current != null && hit.Contains(current.mousePosition);
            GUIContent content = PageBuilder.Content(string.Empty, S.T("about.button.tip"));
            if (GUI.Button(hit, content, GUIStyle.none)) ToggleAbout();
            Color color = _showAbout ? Theme.Accent : hover ? Theme.Text : Theme.TextMuted;
            style.DrawAlertBadge(icon, color);
        }

        private void ToggleAbout()
        {
            _showAbout = !_showAbout;
            _scroll = Vector2.zero;
            _contentHeight = 0f;
            _status = null;
            _statusError = false;
        }

        private void DrawCaptureOverlay(float width, float height)
        {
            ModStyle style = _style;
            style.Paint(new Rect(0f, 0f, width, height), Theme.Overlay);

            float boxWidth = Mathf.Min(style.Unit(430f), width - style.Unit(40f));
            float boxHeight = style.Unit(122f);
            Rect box = new Rect((width - boxWidth) * 0.5f, (height - boxHeight) * 0.5f, boxWidth, boxHeight);
            ModStyle.DrawPanel(style.Card, box);
            GUI.Label(new Rect(box.x + style.Unit(18f), box.y + style.Unit(16f), boxWidth - style.Unit(36f),
                style.Unit(26f)), S.T("menu.capture.title", _capture.Label), style.PageTitle);
            GUI.Label(new Rect(box.x + style.Unit(18f), box.y + style.Unit(52f), boxWidth - style.Unit(36f),
                style.Unit(56f)), S.T("menu.capture.hint"), style.Hint);
        }

        /// <summary>
        /// 浮层提示。IMGUI 窗口外的绘制不受窗口裁剪，所以这里两道约束：
        /// 只在指针位于窗口内时显示，并用 <c>GUI.BeginClip</c> 把绘制限制在窗口矩形里，
        /// 避免它在屏幕上（或游戏画面上）留下一块游离的面板。
        /// </summary>
        private void DrawTooltip()
        {
            if (_capture != null) return;
            if (_style == null || _style.Skin == null) return;
            string text = GUI.tooltip;
            if (string.IsNullOrEmpty(text)) return;

            Event current = Event.current;
            if (current == null || !_rect.Contains(current.mousePosition)) return;

            float padX = _style.Unit(10f);
            float padY = _style.Unit(6f);
            float maxWidth = _style.Unit(320f);
            GUIContent content = PageBuilder.Content(text, null);
            float textWidth = Mathf.Min(maxWidth, _style.TooltipLabel.CalcSize(content).x);
            float textHeight = _style.TextHeight(_style.TooltipLabel, content, textWidth);

            float limitX = Mathf.Max(_style.Unit(80f), _rect.width - _style.Unit(4f));
            float limitY = Mathf.Max(_style.Unit(40f), _rect.height - _style.Unit(4f));
            float width = Mathf.Min(textWidth + padX * 2f, limitX);
            float height = Mathf.Min(textHeight + padY * 2f, limitY);
            if (width <= 0f || height <= 0f) return;

            float x = Mathf.Clamp(current.mousePosition.x + _style.Unit(18f),
                _rect.x + _style.Unit(2f), _rect.x + _rect.width - width - _style.Unit(2f));
            float y = Mathf.Clamp(current.mousePosition.y + _style.Unit(20f),
                _rect.y + _style.Unit(2f), _rect.y + _rect.height - height - _style.Unit(2f));

            GUISkin previous = GUI.skin;
            try
            {
                GUI.skin = _style.Skin;
                GUI.BeginClip(_rect);
                try
                {
                    ModStyle.DrawPanel(_style.TooltipBg, new Rect(x, y, width, height));
                    GUI.Label(new Rect(x + padX, y + padY, width - padX * 2f, height - padY * 2f), content,
                        _style.TooltipLabel);
                }
                finally
                {
                    GUI.EndClip();
                }
            }
            finally
            {
                GUI.skin = previous;
            }
        }

        public void Dispose()
        {
            if (IsOpen) Close();
            _uiBlocker.Dispose();
            _style?.Dispose();
            _style = null;
            _drafts.Clear();
            _numbers.Clear();
        }
    }
}
