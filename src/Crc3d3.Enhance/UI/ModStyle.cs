using System;
using System.Collections.Generic;
using UnityEngine;

// i18n-ignore-file
// 本文件里的中文字面量是系统字体族名（微软雅黑 / 思源黑体），属于资源标识而不是界面文案，
// 不参与翻译。校验脚本见 tools/i18n_check.py。

namespace Crc3d3.Enhance
{
    /// <summary>
    /// 全部样式与纹理的唯一来源。尺寸/字号改动时整体重建，
    /// 因此所有 9-slice 圆角都能保持与 uiScale 一致。
    /// </summary>
    internal sealed class ModStyle : IDisposable
    {
        private static GUISkin _template;

        private readonly Font _font;
        private readonly List<Texture2D> _textures = new List<Texture2D>();
        private readonly Dictionary<object, float> _anim = new Dictionary<object, float>();
        private float _ui = -1f;
        private float _text = -1f;

        internal GUISkin Skin { get; private set; }

        // 面板
        internal GUIStyle WindowBg;
        internal GUIStyle WindowOutline;
        internal GUIStyle HeaderBg;
        internal GUIStyle FooterBg;
        internal GUIStyle Card;
        internal GUIStyle NavSelected;
        internal GUIStyle NavHover;
        internal GUIStyle ChipBg;
        internal GUIStyle TooltipBg;

        // 文字
        internal GUIStyle Title;
        internal GUIStyle PageTitle;
        internal GUIStyle Section;
        internal GUIStyle Body;
        internal GUIStyle Hint;
        internal GUIStyle Error;
        internal GUIStyle Value;
        internal GUIStyle ValueRight;
        internal GUIStyle Status;
        internal GUIStyle StatusRight;
        internal GUIStyle NavLabel;
        internal GUIStyle NavLabelOn;
        internal GUIStyle ChipLabel;
        internal GUIStyle TooltipLabel;

        // 按钮
        internal GUIStyle Button;
        internal GUIStyle ButtonPrimary;
        internal GUIStyle Ghost;

        // 纹理
        internal Texture2D Circle;
        internal Texture2D Thumb;
        internal Texture2D White;
        internal Texture2D AlertBadge;

        internal float Unit(float value) => value * Mathf.Max(0.1f, _ui);
        internal int Px(float value) => Mathf.RoundToInt(value * Mathf.Max(0.1f, _ui));
        internal float RowHeight => Unit(Theme.RowHeight);
        internal float RowGap => Unit(Theme.RowGap);
        internal float SwitchWidth => Unit(Theme.SwitchWidth);
        internal float SwitchHeight => Unit(Theme.SwitchHeight);
        internal float ButtonHeight => Unit(Theme.ButtonHeight);

        internal ModStyle()
        {
            if (_template == null) _template = GUI.skin;
            _font = CreateFont();
        }

        internal void ApplyScale(float ui, float font)
        {
            ui = Mathf.Clamp(ui, 0.8f, 1.5f);
            font = Mathf.Clamp(font, 0.8f, 1.5f);
            if (_ui > 0f && Mathf.Abs(ui - _ui) < 0.005f && Mathf.Abs(font - _text) < 0.005f) return;
            Build(ui, font);
        }

        // ------------------------------------------------------------------ 绘制守卫

        /// <summary>
        /// 只有 Repaint 事件才真正绘制。
        ///
        /// IMGUI 每帧会对 OnGUI 走多个事件（Layout、Repaint、各种输入事件），窗口函数在 Layout 阶段
        /// 也会被调用一次。`GUI.Label` / `GUI.Button` 这类控件自己只在 Repaint 输出，但**我们手写的
        /// `GUIStyle.Draw` 和 `GUI.DrawTexture` 在 Layout 阶段照样会画**，而那时的坐标系并不是窗口
        /// 局部坐标——面板底、描边、开关、滑条这些东西会直接落到屏幕上，形成一块游离的残影。
        ///
        /// 因此所有手写绘制都走这里：非 Repaint 直接跳过。交互逻辑（按钮点击、滑条拖动）不受影响，
        /// 它们走的是控件自己的事件处理，不经过这里。
        /// </summary>
        internal static bool CanDraw
        {
            get
            {
                Event current = Event.current;
                return current == null || current.type == EventType.Repaint;
            }
        }

        /// <summary>画一个 9-slice 面板（受 <see cref="CanDraw"/> 约束）。</summary>
        internal static void DrawPanel(GUIStyle style, Rect rect)
        {
            if (style == null || !CanDraw) return;
            style.Draw(rect, false, false, false, false);
        }

        /// <summary>
        /// 文本实际需要的高度。
        ///
        /// <c>CalcHeight</c> 只算到行高，动态字体里 g/p/y、逗号、下划线这些下伸部会超出基线；
        /// 直接拿它的返回值当矩形高度（配 Clip）就会把尾巴裁掉。这里按字号补一点余量。
        /// </summary>
        internal float TextHeight(GUIStyle style, GUIContent content, float width)
        {
            if (style == null) return 0f;
            float measured = style.CalcHeight(content, Mathf.Max(1f, width));
            return measured + Mathf.Max(Unit(2f), style.fontSize * 0.3f);
        }

        // ------------------------------------------------------------------ 构建

        private void Build(float ui, float font)
        {
            Release();
            _ui = ui;
            _text = font;

            GUISkin template = _template;
            Circle = Track(TextureFactory.Circle(64, Color.white));
            Thumb = Track(TextureFactory.Circle(32, Theme.Text));
            White = Track(TextureFactory.Solid(Color.white));
            AlertBadge = Track(TextureFactory.AlertBadge(64));

            Skin = UnityEngine.Object.Instantiate(template);

            int windowRadius = Radius(Theme.WindowRadius);
            int cardRadius = Radius(Theme.CardRadius);
            int controlRadius = Radius(Theme.ControlRadius);
            Color none = new Color(0f, 0f, 0f, 0f);

            WindowBg = Panel(template, windowRadius, Theme.WindowFill, Theme.WindowBorder);
            WindowOutline = Panel(template, windowRadius, none, Theme.WindowBorder);
            HeaderBg = Panel(template, windowRadius, Theme.HeaderFill, none, TextureFactory.Round.Top);
            FooterBg = Panel(template, windowRadius, Theme.FooterFill, none, TextureFactory.Round.Bottom);
            Card = Panel(template, cardRadius, Theme.CardFill, Theme.CardBorder);
            Card.padding = new RectOffset(Px(14f), Px(14f), Px(12f), Px(12f));
            NavSelected = Panel(template, controlRadius, Theme.NavSelected, none);
            NavHover = Panel(template, controlRadius, Theme.ButtonFill, none);
            ChipBg = Panel(template, controlRadius, Theme.ButtonFill, none);
            TooltipBg = Panel(template, controlRadius, Theme.HeaderFill, Theme.WindowBorder);
            TooltipBg.padding = new RectOffset(Px(10f), Px(10f), Px(6f), Px(6f));

            Button = MakeButton(template, controlRadius, Theme.ButtonFill, Theme.ButtonHover, Theme.ButtonActive, Theme.Text);
            ButtonPrimary = MakeButton(template, controlRadius, Theme.AccentDim, Theme.Accent, Theme.Accent,
                new Color(0.04f, 0.11f, 0.09f, 1f));
            Ghost = MakeGhost(template, controlRadius);

            Title = Label(template, Theme.TitleSize, Theme.Text, FontStyle.Bold);
            PageTitle = Label(template, Theme.PageTitleSize, Theme.Text, FontStyle.Bold);
            Section = Label(template, Theme.SectionSize, Theme.Accent, FontStyle.Bold);
            Body = Label(template, Theme.BodySize, Theme.Text);
            Body.wordWrap = true;
            Body.clipping = TextClipping.Clip;
            Hint = Label(template, Theme.HintSize, Theme.TextFaint);
            Hint.wordWrap = true;
            Hint.clipping = TextClipping.Clip;
            Error = Label(template, Theme.HintSize, Theme.Warn);
            Error.wordWrap = true;
            Error.clipping = TextClipping.Clip;
            Value = Label(template, Theme.ValueSize, Theme.TextMuted);
            ValueRight = Label(template, Theme.ValueSize, Theme.TextMuted, FontStyle.Normal, TextAnchor.MiddleRight);
            Status = Label(template, Theme.HintSize, Theme.TextMuted);
            StatusRight = Label(template, Theme.HintSize, Theme.TextFaint, FontStyle.Normal, TextAnchor.MiddleRight);
            NavLabel = Label(template, Theme.BodySize, Theme.TextMuted);
            NavLabelOn = Label(template, Theme.BodySize, Theme.Text, FontStyle.Bold);
            ChipLabel = Label(template, Theme.HintSize, Theme.TextMuted, FontStyle.Normal, TextAnchor.MiddleCenter);
            TooltipLabel = Label(template, Theme.HintSize, Theme.Text);
            TooltipLabel.wordWrap = true;
            TooltipLabel.clipping = TextClipping.Clip;

            if (_font != null)
            {
                Skin.font = _font;
                Skin.label.font = _font;
                Skin.button.font = _font;
                Skin.box.font = _font;
            }

            BuildBars(template);
        }

        private void BuildBars(GUISkin template)
        {
            Color none = new Color(0f, 0f, 0f, 0f);

            // 滚动条：细、圆角、无轨道底色，避免和内容抢视觉。
            Skin.verticalScrollbar.fixedWidth = Unit(Theme.ScrollbarWidth);
            Skin.verticalScrollbar.normal.background = Track(TextureFactory.Solid(none));
            Skin.verticalScrollbar.hover.background = Skin.verticalScrollbar.normal.background;
            Skin.verticalScrollbar.active.background = Skin.verticalScrollbar.normal.background;

            int thumbRadius = Radius(3f);
            Skin.verticalScrollbarThumb.border = Border(thumbRadius);
            Skin.verticalScrollbarThumb.normal.background =
                Track(TextureFactory.Rounded(thumbRadius, Theme.Divider, none));
            Skin.verticalScrollbarThumb.hover.background =
                Track(TextureFactory.Rounded(thumbRadius, Theme.TextFaint, none));
            Skin.verticalScrollbarThumb.active.background = Skin.verticalScrollbarThumb.hover.background;

            Skin.scrollView.normal.background = null;
            Skin.scrollView.border = new RectOffset();
            Skin.scrollView.padding = new RectOffset();
            Skin.scrollView.margin = new RectOffset();

            // 滑条：轨道与填充由我们自己画（见 DrawSlider），这里只留交互与拇指。
            Skin.horizontalSlider.normal.background = null;
            Skin.horizontalSlider.hover.background = null;
            Skin.horizontalSlider.active.background = null;
            Skin.horizontalSlider.border = new RectOffset();
            Skin.horizontalSlider.fixedHeight = Unit(Theme.SliderTrack);

            Skin.horizontalSliderThumb.normal.background = Thumb;
            Skin.horizontalSliderThumb.hover.background = Thumb;
            Skin.horizontalSliderThumb.active.background = Thumb;
            Skin.horizontalSliderThumb.border = new RectOffset();
            Skin.horizontalSliderThumb.fixedWidth = Unit(Theme.SliderThumb);
            Skin.horizontalSliderThumb.fixedHeight = Unit(Theme.SliderThumb);

            Skin.horizontalScrollbar.fixedHeight = Unit(Theme.ScrollbarWidth);
        }

        private GUIStyle Panel(GUISkin template, int radius, Color fill, Color border,
            TextureFactory.Round round = TextureFactory.Round.All)
        {
            var style = new GUIStyle(template.box);
            style.border = Border(radius);
            style.normal.background = Track(TextureFactory.Rounded(radius, fill, border, round));
            style.margin = new RectOffset();
            style.padding = new RectOffset();
            return style;
        }

        private GUIStyle MakeButton(GUISkin template, int radius, Color normal, Color hover, Color active, Color text)
        {
            Color none = new Color(0f, 0f, 0f, 0f);
            var style = new GUIStyle(template.button);
            style.font = _font;
            style.fontSize = FontPx(Theme.ButtonSize);
            style.alignment = TextAnchor.MiddleCenter;
            style.clipping = TextClipping.Clip;
            style.border = Border(radius);
            style.normal.background = Track(TextureFactory.Rounded(radius, normal, none));
            style.hover.background = Track(TextureFactory.Rounded(radius, hover, none));
            style.active.background = Track(TextureFactory.Rounded(radius, active, none));
            style.focused.background = style.hover.background;
            style.normal.textColor = text;
            style.hover.textColor = text;
            style.active.textColor = text;
            style.focused.textColor = text;
            style.padding = new RectOffset(Px(10f), Px(10f), 0, 0);
            style.margin = new RectOffset();
            return style;
        }

        private GUIStyle MakeGhost(GUISkin template, int radius)
        {
            Color none = new Color(0f, 0f, 0f, 0f);
            var style = new GUIStyle(template.button);
            style.font = _font;
            style.fontSize = FontPx(Theme.ButtonSize);
            style.alignment = TextAnchor.MiddleCenter;
            style.clipping = TextClipping.Clip;
            style.border = Border(radius);
            style.normal.background = Track(TextureFactory.Rounded(radius, none, Theme.CardBorder));
            style.hover.background = Track(TextureFactory.Rounded(radius, Theme.ButtonFill, Theme.WindowBorder));
            style.active.background = Track(TextureFactory.Rounded(radius, Theme.ButtonHover, Theme.WindowBorder));
            style.focused.background = style.hover.background;
            style.normal.textColor = Theme.TextMuted;
            style.hover.textColor = Theme.Text;
            style.active.textColor = Theme.Text;
            style.focused.textColor = Theme.Text;
            style.padding = new RectOffset(Px(10f), Px(10f), 0, 0);
            style.margin = new RectOffset();
            return style;
        }

        private GUIStyle Label(GUISkin template, int size, Color color, FontStyle weight = FontStyle.Normal,
            TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var style = new GUIStyle(template.label)
            {
                fontSize = FontPx(size),
                fontStyle = weight,
                alignment = anchor,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };
            if (_font != null) style.font = _font;
            style.normal.textColor = color;
            style.margin = new RectOffset();
            style.padding = new RectOffset();
            return style;
        }

        private RectOffset Border(int radius)
        {
            int edge = radius + 1;
            return new RectOffset(edge, edge, edge, edge);
        }

        private int Radius(float design)
        {
            return Mathf.Max(2, Mathf.RoundToInt(design * Mathf.Max(0.1f, _ui)));
        }

        private int FontPx(int design)
        {
            return Mathf.Max(8, Mathf.RoundToInt(design * Mathf.Max(0.1f, _text)));
        }

        private Texture2D Track(Texture2D texture)
        {
            _textures.Add(texture);
            return texture;
        }

        // ------------------------------------------------------------------ 绘制

        internal void Paint(Rect rect, Color color)
        {
            if (!CanDraw) return;
            if (White == null || rect.width <= 0f || rect.height <= 0f) return;
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, White, ScaleMode.StretchToFill, true);
            GUI.color = previous;
        }

        /// <summary>任意宽高的胶囊（细条、开关轨道），避免 9-slice 在矮元素上退化。</summary>
        internal void DrawPill(Rect rect, Color color)
        {
            if (!CanDraw) return;
            if (Circle == null || rect.width < 1f || rect.height < 1f) return;
            Color previous = GUI.color;
            GUI.color = color;
            float height = Mathf.Min(rect.height, rect.width);
            if (rect.width <= rect.height + 0.5f)
            {
                GUI.DrawTexture(new Rect(rect.x, rect.y + (rect.height - height) * 0.5f, height, height), Circle,
                    ScaleMode.StretchToFill, true);
            }
            else
            {
                GUI.DrawTexture(new Rect(rect.x, rect.y, height, height), Circle, ScaleMode.StretchToFill, true);
                GUI.DrawTexture(new Rect(rect.x + rect.width - height, rect.y, height, height), Circle,
                    ScaleMode.StretchToFill, true);
                GUI.DrawTexture(new Rect(rect.x + height * 0.5f, rect.y, rect.width - height, height), White,
                    ScaleMode.StretchToFill, true);
            }
            GUI.color = previous;
        }

        internal void DrawDivider(Rect rect, Color color)
        {
            Paint(new Rect(rect.x, rect.y, rect.width, 1f), color);
        }

        internal void DrawAlertBadge(Rect rect, Color color)
        {
            if (!CanDraw) return;
            if (AlertBadge == null || rect.width <= 0f || rect.height <= 0f) return;
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, AlertBadge, ScaleMode.StretchToFill, true);
            GUI.color = previous;
        }

        internal void DrawSectionMark(Rect row, float height)
        {
            Paint(new Rect(row.x, row.y + Unit(5f), Unit(3f), Mathf.Max(Unit(8f), height - Unit(12f))), Theme.Accent);
        }

        /// <summary>开关：轨道用胶囊，滑块用圆。返回是否被点击。</summary>
        internal bool DrawSwitch(Rect rect, bool on, object key)
        {
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (!CanDraw) return clicked;
            float t = Animate(key, on ? 1f : 0f);
            DrawPill(rect, Color.Lerp(Theme.Track, Theme.AccentDim, t));

            float pad = Unit(2f);
            float diameter = Mathf.Max(Unit(8f), rect.height - pad * 2f);
            float travel = Mathf.Max(0f, rect.width - diameter - pad * 2f);
            float x = rect.x + pad + travel * t;

            Color previous = GUI.color;
            GUI.color = Color.Lerp(Theme.TextMuted, Color.white, t);
            GUI.DrawTexture(new Rect(x, rect.y + pad, diameter, diameter), Circle, ScaleMode.StretchToFill, true);
            GUI.color = previous;
            return clicked;
        }

        /// <summary>滑条：自绘轨道与填充，拇指与交互交给 IMGUI。</summary>
        internal float DrawSlider(Rect rect, float value, float min, float max)
        {
            float thumb = Unit(Theme.SliderThumb);
            if (CanDraw)
            {
                float trackHeight = Unit(Theme.SliderTrack);
                float y = rect.y + (rect.height - trackHeight) * 0.5f;
                Rect track = new Rect(rect.x, y, rect.width, trackHeight);
                DrawPill(track, Theme.Track);

                float t = Mathf.InverseLerp(min, max, Mathf.Clamp(value, min, max));
                float centerX = rect.x + thumb * 0.5f + t * Mathf.Max(0f, rect.width - thumb);
                float fillWidth = Mathf.Max(0f, centerX - rect.x);
                if (fillWidth > 1f) DrawPill(new Rect(rect.x, y, fillWidth, trackHeight), Theme.AccentDim);
            }

            // IMGUI 的 HorizontalSlider 把拇指按 position 顶部对齐绘制：
            // 必须传入与拇指同高、且垂直居中的矩形，否则拇指会浮在轨道上方。
            // 控件本身各事件都要走到，否则拖动与点击失效。
            Rect slider = new Rect(rect.x, rect.y + (rect.height - thumb) * 0.5f, rect.width, thumb);
            return GUI.HorizontalSlider(slider, value, min, max);
        }

        private float Animate(object key, float target)
        {
            float value;
            if (!_anim.TryGetValue(key, out value) || Mathf.Approximately(value, target))
            {
                _anim[key] = target;
                return target;
            }
            value = Mathf.MoveTowards(value, target, Time.unscaledDeltaTime * 9f);
            _anim[key] = value;
            return value;
        }

        private static Font CreateFont()
        {
            try
            {
                Font font = Font.CreateDynamicFontFromOSFont(new[]
                {
                    "Microsoft YaHei UI", "Microsoft YaHei", "微软雅黑",
                    "Noto Sans CJK SC", "Source Han Sans SC", "思源黑体",
                    "SimHei", "SimSun", "Arial Unicode MS", "Arial"
                }, 16);
                if (font != null) return font;
            }
            catch { }

            try
            {
                foreach (Font candidate in Resources.FindObjectsOfTypeAll<Font>())
                {
                    if (candidate == null || string.IsNullOrEmpty(candidate.name)) continue;
                    if (candidate.name.IndexOf("Noto", StringComparison.OrdinalIgnoreCase) >= 0) return candidate;
                }
            }
            catch { }
            return null;
        }

        private void Release()
        {
            for (int i = 0; i < _textures.Count; i++)
            {
                if (_textures[i] != null) UnityEngine.Object.Destroy(_textures[i]);
            }
            _textures.Clear();
            if (Skin != null)
            {
                UnityEngine.Object.Destroy(Skin);
                Skin = null;
            }
            Circle = null;
            Thumb = null;
            White = null;
            AlertBadge = null;
            _anim.Clear();
        }

        public void Dispose()
        {
            Release();
            if (_font != null) UnityEngine.Object.Destroy(_font);
        }
    }
}
