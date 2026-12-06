using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crc3d3.ModMenu
{
    internal sealed class ModStyle : IDisposable
    {
        internal static readonly Color Panel = new Color(0.055f, 0.066f, 0.090f, 0.985f);
        internal static readonly Color Header = new Color(0.075f, 0.095f, 0.130f, 1f);
        internal static readonly Color Sidebar = new Color(0.065f, 0.082f, 0.110f, 1f);
        internal static readonly Color Line = new Color(0.18f, 0.23f, 0.29f, 1f);
        internal static readonly Color Accent = new Color(0.35f, 0.82f, 0.71f, 1f);
        internal static readonly Color Warning = new Color(1f, 0.68f, 0.55f, 1f);
        internal static readonly Color Bright = new Color(0.93f, 0.96f, 0.98f, 1f);
        internal static readonly Color Muted = new Color(0.68f, 0.75f, 0.82f, 1f);

        private readonly Font _font;
        private readonly List<Texture2D> _textures = new List<Texture2D>();
        private float _scale;
        private float _fontScale;

        internal readonly GUISkin Skin;
        internal readonly GUIStyle Title;
        internal readonly GUIStyle PageTitle;
        internal readonly GUIStyle Heading;
        internal readonly GUIStyle Body;
        internal readonly GUIStyle Detail;
        internal readonly GUIStyle Error;
        internal readonly GUIStyle Status;
        internal readonly GUIStyle Card;
        internal readonly GUIStyle Button;
        internal readonly GUIStyle Primary;
        internal readonly GUIStyle Nav;
        internal readonly GUIStyle NavSelected;

        internal ModStyle()
        {
            _font = CreateFont();
            Skin = UnityEngine.Object.Instantiate(GUI.skin);
            Skin.font = _font;
            Skin.label.font = _font;
            Skin.button.font = _font;

            Title = Label(22, Bright, FontStyle.Bold);
            PageTitle = Label(21, Bright, FontStyle.Bold);
            Heading = Label(16, Accent, FontStyle.Bold);
            Body = Label(14, Bright);
            Body.wordWrap = true;
            Detail = Label(12, Muted);
            Detail.wordWrap = true;
            Error = Label(12, Warning);
            Error.wordWrap = true;
            Status = Label(12, new Color(0.83f, 0.92f, 0.94f));
            Status.wordWrap = true;

            Card = new GUIStyle(GUI.skin.box);
            Card.normal.background = Texture(new Color(0.095f, 0.120f, 0.160f, 1f));
            Card.border = new RectOffset();

            var hover = Texture(new Color(0.20f, 0.27f, 0.35f, 1f));
            Button = MakeButton(new Color(0.15f, 0.20f, 0.27f, 1f), hover);
            Primary = MakeButton(new Color(0.13f, 0.39f, 0.36f, 1f), Texture(new Color(0.18f, 0.49f, 0.45f, 1f)));
            Nav = MakeButton(Sidebar, hover);
            NavSelected = MakeButton(new Color(0.14f, 0.27f, 0.31f, 1f), hover);
            Nav.alignment = NavSelected.alignment = TextAnchor.MiddleLeft;
            NavSelected.fontStyle = FontStyle.Bold;

            Skin.toggle.font = _font;
            Skin.toggle.fontSize = 14;
            Skin.toggle.normal.textColor = Skin.toggle.onNormal.textColor = Bright;
            Skin.toggle.onActive.textColor = Accent;
            Skin.toggle.normal.background = Texture(new Color(0.18f, 0.23f, 0.30f));
            Skin.toggle.hover.background = Texture(new Color(0.25f, 0.32f, 0.40f));
            Skin.toggle.onNormal.background = Texture(Accent);
            Skin.toggle.onHover.background = Texture(new Color(0.45f, 0.92f, 0.81f));
            Skin.toggle.border = new RectOffset();
            Skin.horizontalSlider.normal.background = Texture(new Color(0.24f, 0.30f, 0.38f));
            Skin.horizontalSlider.hover.background = Texture(new Color(0.30f, 0.38f, 0.46f));
            Skin.horizontalSlider.active.background = Texture(new Color(0.30f, 0.38f, 0.46f));
            Skin.horizontalSlider.fixedHeight = 8f;
            Skin.horizontalSliderThumb.normal.background = Texture(Accent);
            Skin.horizontalSliderThumb.hover.background = Texture(new Color(0.45f, 0.92f, 0.81f));
            Skin.horizontalSliderThumb.active.background = Texture(new Color(0.45f, 0.92f, 0.81f));
            Skin.horizontalSliderThumb.fixedWidth = 14f;
            Skin.horizontalSliderThumb.fixedHeight = 18f;
            Skin.horizontalScrollbar.normal.background = Texture(new Color(0.07f, 0.09f, 0.12f));
            Skin.horizontalScrollbarThumb.normal.background = Texture(new Color(0.25f, 0.32f, 0.40f));
            Skin.verticalScrollbar.normal.background = Texture(new Color(0.07f, 0.09f, 0.12f));
            Skin.verticalScrollbarThumb.normal.background = Texture(new Color(0.25f, 0.32f, 0.40f));
            Skin.verticalScrollbar.fixedWidth = 9f;
            Skin.window.normal.background = null;

            ApplyScale(1f, 1f);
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

        internal void ApplyScale(float ui, float font)
        {
            ui = Mathf.Clamp(ui, 0.8f, 1.5f);
            font = Mathf.Clamp(font, 0.8f, 1.5f);
            if (Mathf.Approximately(_scale, ui) && Mathf.Approximately(_fontScale, font)) return;
            _scale = ui;
            _fontScale = font;
            Title.fontSize = 22;
            PageTitle.fontSize = FontSize(21);
            Heading.fontSize = FontSize(16);
            Body.fontSize = FontSize(14);
            Detail.fontSize = FontSize(12);
            Error.fontSize = FontSize(12);
            Status.fontSize = FontSize(12);
            Button.fontSize = Primary.fontSize = Nav.fontSize = NavSelected.fontSize = FontSize(14);
            Skin.toggle.fontSize = FontSize(14);
            Body.padding = new RectOffset(0, 0, (int)Unit(2f), (int)Unit(2f));
            Detail.padding = new RectOffset(0, 0, (int)Unit(2f), (int)Unit(2f));
            Heading.padding = new RectOffset(0, 0, (int)Unit(1f), (int)Unit(2f));
            Error.padding = Detail.padding;
            Status.padding = Detail.padding;
            Skin.horizontalSliderThumb.fixedWidth = Unit(14f);
            Skin.horizontalSliderThumb.fixedHeight = Unit(18f);
            Skin.horizontalSlider.fixedHeight = Unit(6f);
            Skin.verticalScrollbar.fixedWidth = Unit(9f);
            Card.padding = new RectOffset((int)Unit(12f), (int)Unit(12f), (int)Unit(10f), (int)Unit(10f));
            Card.margin = new RectOffset(0, 0, (int)Unit(3f), (int)Unit(6f));
            Button.padding = new RectOffset((int)Unit(8f), (int)Unit(8f), (int)Unit(4f), (int)Unit(4f));
            Nav.padding = new RectOffset((int)Unit(12f), (int)Unit(8f), (int)Unit(7f), (int)Unit(7f));
            NavSelected.padding = Nav.padding;
        }

        internal float Unit(float value) => value * _scale;
        internal float ControlHeight(float value) => Mathf.Max(Unit(value), Body.fontSize + Unit(10f));
        private int FontSize(int size) => Mathf.RoundToInt(size * _fontScale);

        private GUIStyle Label(int size, Color color, FontStyle weight = FontStyle.Normal)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = size,
                fontStyle = weight,
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Overflow
            };
            style.normal.textColor = color;
            return style;
        }

        private GUIStyle MakeButton(Color background, Texture2D hover)
        {
            var style = new GUIStyle(GUI.skin.button) { font = _font, fontSize = 14 };
            style.border = new RectOffset();
            style.normal.background = Texture(background);
            style.hover.background = style.active.background = hover;
            style.normal.textColor = style.hover.textColor = style.active.textColor = Bright;
            return style;
        }

        private Texture2D Texture(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixel(0, 0, color);
            texture.Apply(false, true);
            _textures.Add(texture);
            return texture;
        }

        internal static void Paint(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        public void Dispose()
        {
            foreach (Texture2D texture in _textures)
                if (texture != null) UnityEngine.Object.Destroy(texture);
            _textures.Clear();
            if (Skin != null) UnityEngine.Object.Destroy(Skin);
            if (_font != null) UnityEngine.Object.Destroy(_font);
        }
    }
}
