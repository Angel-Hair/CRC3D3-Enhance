using UnityEngine;

namespace Crc3d3.Enhance
{
    /// <summary>
    /// 行内列宽。所有设置行共用同一套列：
    /// 标签左边缘、控件起点、数值右边缘各只有一条线。
    /// 列宽从"当帧真实可用的行宽"推导，不依赖窗口宽度。
    /// </summary>
    internal readonly struct Grid
    {
        internal readonly float Width;
        internal readonly float LabelWidth;
        internal readonly float ValueWidth;
        internal readonly float Gap;
        internal readonly float RowHeight;

        private Grid(float width, float labelWidth, float valueWidth, float gap, float rowHeight)
        {
            Width = width;
            LabelWidth = labelWidth;
            ValueWidth = valueWidth;
            Gap = gap;
            RowHeight = rowHeight;
        }

        internal float ControlWidth
        {
            get
            {
                float width = Width - LabelWidth - ValueWidth - Gap;
                return Mathf.Max(72f, width);
            }
        }

        internal static Grid Create(float width, float rowHeight)
        {
            width = Mathf.Max(240f, width);
            float value = Mathf.Clamp(width * 0.12f, 56f, 88f);
            const float gap = 10f;
            float label = Mathf.Clamp(width * 0.42f, 110f, 300f);
            float room = width - value - gap - 120f;
            if (label > room) label = Mathf.Max(80f, room);
            return new Grid(width, label, value, gap, rowHeight);
        }

        internal Rect LabelRect(Rect row)
        {
            return new Rect(row.x, row.y, LabelWidth, row.height);
        }

        internal Rect ControlRect(Rect row)
        {
            return new Rect(row.x + LabelWidth, row.y, ControlWidth, row.height);
        }

        internal Rect ValueRect(Rect row)
        {
            return new Rect(row.x + Width - ValueWidth, row.y, ValueWidth, row.height);
        }

        /// <summary>控件列右侧边缘（开关、按钮右对齐到这里，和滑条数值列保持同一条线）。</summary>
        internal float RightEdge(Rect row)
        {
            return row.x + Width;
        }
    }
}
