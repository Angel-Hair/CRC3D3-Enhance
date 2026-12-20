using UnityEngine;

namespace Crc3d3.Enhance
{
    /// <summary>
    /// 视觉与度量 token。这里的数值都是 1.0 缩放下的设计值，
    /// 实际绘制时统一乘 uiScale / fontScale，避免散落的魔法数。
    /// </summary>
    internal static class Theme
    {
        // ---- 色板（深色 + 薄荷强调色） ----
        internal static readonly Color WindowFill   = Rgb(0x0E, 0x11, 0x17);
        internal static readonly Color WindowBorder = Rgb(0x27, 0x31, 0x3E);
        internal static readonly Color HeaderFill   = Rgb(0x13, 0x19, 0x22);
        internal static readonly Color FooterFill   = Rgb(0x11, 0x16, 0x1E);
        internal static readonly Color SidebarFill  = Rgb(0x0B, 0x0E, 0x14);
        internal static readonly Color CardFill     = Rgb(0x16, 0x1C, 0x25);
        internal static readonly Color CardBorder   = Rgb(0x21, 0x2A, 0x37);
        internal static readonly Color Divider      = Rgb(0x23, 0x2C, 0x39);
        internal static readonly Color Accent       = Rgb(0x5A, 0xD1, 0xB5);
        internal static readonly Color AccentDim    = Rgb(0x2E, 0xA9, 0x91);
        internal static readonly Color Text         = Rgb(0xE6, 0xED, 0xF3);
        internal static readonly Color TextMuted    = Rgb(0x93, 0xA0, 0xAE);
        internal static readonly Color TextFaint    = Rgb(0x6B, 0x77, 0x86);
        internal static readonly Color Warn         = Rgb(0xFF, 0xAE, 0x8C);
        internal static readonly Color Track        = Rgb(0x2A, 0x34, 0x41);
        internal static readonly Color ButtonFill   = Rgb(0x1C, 0x25, 0x32);
        internal static readonly Color ButtonHover  = Rgb(0x25, 0x31, 0x42);
        internal static readonly Color ButtonActive = Rgb(0x2C, 0x3B, 0x4E);
        internal static readonly Color NavSelected  = Rgb(0x16, 0x23, 0x2B);
        internal static readonly Color Overlay      = new Color(0.02f, 0.03f, 0.04f, 0.74f);

        // ---- 尺寸（未缩放） ----
        internal const float WindowRadius  = 10f;
        internal const float CardRadius    = 8f;
        internal const float ControlRadius = 6f;

        internal const float HeaderHeight    = 56f;
        internal const float FooterHeight    = 52f;
        internal const float SidebarWidth    = 236f;
        internal const float PageTitleHeight = 44f;
        internal const float FooterIconSize   = 26f;
        internal const float FooterIconMargin = 16f;

        internal const float RowHeight    = 34f;
        internal const float RowGap       = 2f;
        internal const float SwitchWidth  = 44f;
        internal const float SwitchHeight = 22f;
        internal const float ButtonHeight = 32f;
        internal const float SliderThumb  = 16f;
        internal const float SliderTrack  = 6f;
        internal const float ScrollbarWidth = 9f;

        // ---- 字号（未缩放） ----
        internal const int TitleSize     = 18;
        internal const int PageTitleSize = 16;
        internal const int SectionSize   = 13;
        internal const int BodySize      = 14;
        internal const int ValueSize     = 13;
        internal const int HintSize      = 12;
        internal const int ButtonSize    = 13;

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f, 1f);
    }
}
