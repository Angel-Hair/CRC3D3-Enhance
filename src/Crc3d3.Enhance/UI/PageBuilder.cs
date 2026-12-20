using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace Crc3d3.Enhance
{
    /// <summary>
    /// 声明式页面构建器。
    ///
    /// 这里**不使用任何 GUILayout**：每一行的位置由内部的 y 游标自己算，
    /// 绘制动作先压进队列、到卡片结束时连同卡片底板一起按顺序执行。
    /// 原因是 GUILayout 在"内容比视口矮"时会把剩余高度摊给可伸展的条目，
    /// 行与行之间就会凭空多出大片空白（快捷键页就是这样被撑开的）。
    /// 自己算坐标后，行高完全确定，页面多短都不会被拉伸。
    /// </summary>
    internal sealed class PageBuilder
    {
        private static readonly Dictionary<string, GUIContent> ContentCache = new Dictionary<string, GUIContent>();

        private readonly SettingsMenu _menu;
        private readonly ModStyle _style;
        private readonly float _width;
        private readonly List<Action> _pending = new List<Action>();

        private float _y;
        private float _x;
        private float _rowWidth;
        private float _cardTop;
        private bool _card;
        private bool _hasCardRect;
        private Rect _cardRect;
        private Grid _grid;
        private bool _hasGrid;

        internal PageBuilder(SettingsMenu menu, float width)
        {
            _menu = menu;
            _style = menu.Style;
            _width = Mathf.Max(200f, width);
            _rowWidth = _width;
        }

        internal SettingsMenu Menu => _menu;
        internal ModConfig Config => _menu.Config;

        /// <summary>本页内容总高度，供滚动视图算滚动条。</summary>
        internal float ContentHeight => _y;

        internal static GUIContent Content(string text, string tooltip)
        {
            if (text == null) text = string.Empty;
            string key = string.IsNullOrEmpty(tooltip) ? text : text + "\u0001" + tooltip;
            GUIContent content;
            if (!ContentCache.TryGetValue(key, out content))
            {
                content = new GUIContent(text, tooltip);
                ContentCache[key] = content;
            }
            return content;
        }

        // ------------------------------------------------------------------ 卡片

        internal PageBuilder Card(string title)
        {
            CloseCard();
            _y += _style.Unit(5f);
            _cardTop = _y;
            _card = true;
            _hasGrid = false;

            RectOffset padding = _style.Card.padding;
            _x = padding.left;
            _rowWidth = Mathf.Max(80f, _width - padding.left - padding.right);
            _y += padding.top;
            if (!string.IsNullOrEmpty(title)) Section(title);
            return this;
        }

        internal PageBuilder Section(string title)
        {
            if (!_card || string.IsNullOrEmpty(title)) return this;
            float textHeight = _style.Section.CalcHeight(Content(title, null), 100000f);
            float height = Mathf.Max(_style.Unit(22f), textHeight + _style.Unit(10f));
            Rect row = RowRect(height);
            _pending.Add(() =>
            {
                _style.DrawSectionMark(row, height);
                GUI.Label(new Rect(row.x + _style.Unit(11f), row.y, row.width - _style.Unit(11f), height), title,
                    _style.Section);
            });
            return this;
        }

        private void CloseCard()
        {
            if (!_card) return;
            _y += _style.Card.padding.bottom;
            _cardRect = new Rect(0f, _cardTop, _width, _y - _cardTop);
            _hasCardRect = true;
            Flush();
            _card = false;
            _x = 0f;
            _rowWidth = _width;
            _hasGrid = false;
            _y += _style.Unit(9f);
        }

        /// <summary>先把卡片底板铺上，再按入队顺序执行行绘制（保证面板在下层）。</summary>
        private void Flush()
        {
            if (_hasCardRect)
            {
                ModStyle.DrawPanel(_style.Card, _cardRect);
                _hasCardRect = false;
            }
            for (int i = 0; i < _pending.Count; i++)
            {
                try { _pending[i](); }
                catch (Exception exception) { Plugin.Log?.LogError(exception); }
            }
            _pending.Clear();
        }

        internal void Finish()
        {
            CloseCard();
            Flush();
        }

        internal PageBuilder Blank(float designPixels)
        {
            _y += _style.Unit(designPixels);
            return this;
        }

        /// <summary>页面整体绘制失败时，在内容区顶部留一条错误信息。</summary>
        internal void Error(string message)
        {
            float height = Mathf.Max(_style.RowHeight, _style.Unit(24f));
            Rect row = RowRect(height);
            _pending.Add(() => GUI.Label(row, message, _style.Error));
        }

        // ------------------------------------------------------------------ 行骨架

        private Grid EnsureGrid()
        {
            if (!_hasGrid)
            {
                _grid = Grid.Create(_rowWidth, _style.RowHeight);
                _hasGrid = true;
            }
            return _grid;
        }

        private Rect RowRect(float height)
        {
            Rect row = new Rect(_x, _y, _rowWidth, height);
            _y += height + _style.RowGap;
            return row;
        }

        private float LabelHeight(string text, Grid grid)
        {
            float height = _style.Body.CalcHeight(Content(text, null), grid.LabelWidth);
            return Mathf.Max(grid.RowHeight, height + _style.Unit(2f));
        }

        // ------------------------------------------------------------------ 控件

        internal PageBuilder ReadOnly(string label, string value, string tooltip = null)
        {
            Grid grid = EnsureGrid();
            float height = LabelHeight(label, grid);
            Rect row = RowRect(height);
            _pending.Add(() =>
            {
                GUI.Label(grid.LabelRect(row), Content(label, tooltip), _style.Body);
                GUI.Label(new Rect(row.x + grid.LabelWidth, row.y, row.width - grid.LabelWidth, height),
                    value ?? string.Empty, _style.Value);
            });
            return this;
        }

        internal PageBuilder Toggle(string label, string tooltip, ConfigEntry<bool> entry,
            Action<bool> onChanged = null)
        {
            if (entry == null) return this;
            Grid grid = EnsureGrid();
            float height = LabelHeight(label, grid);
            Rect row = RowRect(height);
            _pending.Add(() =>
            {
                GUI.Label(grid.LabelRect(row), Content(label, tooltip), _style.Body);
                Rect box = new Rect(row.x + grid.Width - _style.SwitchWidth,
                    row.y + (height - _style.SwitchHeight) * 0.5f, _style.SwitchWidth, _style.SwitchHeight);
                if (!_style.DrawSwitch(box, entry.Value, entry)) return;
                entry.Value = !entry.Value;
                _menu.ConfigTouched();
                if (onChanged != null) onChanged(entry.Value);
            });
            return this;
        }

        internal PageBuilder Slider(string label, string tooltip, float min, float max, ConfigEntry<float> entry,
            string format, bool deferred = false, Action<float> onChanged = null)
        {
            if (entry == null) return this;
            Grid grid = EnsureGrid();
            float height = LabelHeight(label, grid);
            Rect row = RowRect(height);
            _pending.Add(() =>
            {
                GUI.Label(grid.LabelRect(row), Content(label, tooltip), _style.Body);
                float current = deferred ? _menu.GetDraft(entry, entry.Value) : entry.Value;
                float next = _style.DrawSlider(grid.ControlRect(row), current, min, max);
                if (!Mathf.Approximately(next, current))
                {
                    if (deferred)
                    {
                        _menu.SetDraft(entry, next);
                    }
                    else
                    {
                        entry.Value = next;
                        if (onChanged != null) onChanged(next);
                    }
                }
                GUI.Label(grid.ValueRect(row), _menu.FormatNumber(entry, next, format), _style.ValueRight);
            });
            return this;
        }

        internal PageBuilder IntSlider(string label, string tooltip, int min, int max, ConfigEntry<int> entry,
            string zeroText = null, Action<int> onChanged = null, bool deferred = false,
            Func<int, string> display = null)
        {
            if (entry == null) return this;
            Grid grid = EnsureGrid();
            float height = LabelHeight(label, grid);
            Rect row = RowRect(height);
            _pending.Add(() =>
            {
                GUI.Label(grid.LabelRect(row), Content(label, tooltip), _style.Body);
                int current = Mathf.Clamp(
                    deferred ? Mathf.RoundToInt(_menu.GetDraft(entry, entry.Value)) : entry.Value, min, max);
                int next = Mathf.Clamp(Mathf.RoundToInt(_style.DrawSlider(grid.ControlRect(row), current, min, max)),
                    min, max);
                if (next != current)
                {
                    if (deferred)
                    {
                        _menu.SetDraft(entry, next);
                    }
                    else
                    {
                        entry.Value = next;
                        if (onChanged != null) onChanged(next);
                    }
                }
                string text = display != null
                    ? display(next)
                    : next == 0 && !string.IsNullOrEmpty(zeroText) ? zeroText : next.ToString();
                GUI.Label(grid.ValueRect(row), text, _style.ValueRight);
            });
            return this;
        }

        internal PageBuilder Choice(string label, string tooltip, ConfigEntry<int> entry, string[] names,
            Action<int> onChanged = null)
        {
            if (entry == null || names == null || names.Length == 0) return this;
            Grid grid = EnsureGrid();
            float height = LabelHeight(label, grid);
            Rect row = RowRect(height);
            _pending.Add(() =>
            {
                GUI.Label(grid.LabelRect(row), Content(label, tooltip), _style.Body);
                int index = Mathf.Clamp(entry.Value, 0, names.Length - 1);
                float width = Mathf.Min(grid.ControlWidth, _style.Unit(220f));
                Rect box = new Rect(row.x + grid.LabelWidth, row.y + (height - _style.ButtonHeight) * 0.5f, width,
                    _style.ButtonHeight);
                if (!GUI.Button(box, names[index], _style.Button)) return;
                int next = (index + 1) % names.Length;
                entry.Value = next;
                _menu.ConfigTouched();
                if (onChanged != null) onChanged(next);
            });
            return this;
        }

        /// <summary>
        /// 取值是字符串的循环选择（例如语言 Auto/zh-CN/en）。
        /// 显示文本交给 <paramref name="display"/>，因为同一取值可能要随当前语言改写。
        /// </summary>
        internal PageBuilder ChoiceValue(string label, string tooltip, ConfigEntry<string> entry, string[] values,
            Func<string, string> display, Action<string> onChanged = null)
        {
            if (entry == null || values == null || values.Length == 0) return this;
            Grid grid = EnsureGrid();
            float height = LabelHeight(label, grid);
            Rect row = RowRect(height);
            _pending.Add(() =>
            {
                GUI.Label(grid.LabelRect(row), Content(label, tooltip), _style.Body);
                string current = entry.Value ?? values[0];
                int index = Array.IndexOf(values, current);
                if (index < 0) index = 0;
                float width = Mathf.Min(grid.ControlWidth, _style.Unit(220f));
                Rect box = new Rect(row.x + grid.LabelWidth, row.y + (height - _style.ButtonHeight) * 0.5f, width,
                    _style.ButtonHeight);
                string shown = display != null ? display(current) : current;
                if (!GUI.Button(box, shown, _style.Button)) return;
                string next = values[(index + 1) % values.Length];
                entry.Value = next;
                _menu.ConfigTouched();
                if (onChanged != null) onChanged(next);
            });
            return this;
        }

        internal PageBuilder Button(string label, string tooltip, string text, Action onClick)
        {
            Grid grid = EnsureGrid();
            float height = LabelHeight(label, grid);
            Rect row = RowRect(height);
            _pending.Add(() =>
            {
                GUI.Label(grid.LabelRect(row), Content(label, tooltip), _style.Body);
                float width = _style.Unit(132f);
                Rect box = new Rect(row.x + grid.Width - width, row.y + (height - _style.ButtonHeight) * 0.5f,
                    width, _style.ButtonHeight);
                if (GUI.Button(box, text, _style.Button)) onClick?.Invoke();
            });
            return this;
        }

        internal PageBuilder KeyRow(string label, string value, string detail, bool error, string buttonText,
            Action onClick)
        {
            Grid grid = EnsureGrid();
            float height = Mathf.Max(grid.RowHeight, _style.Unit(36f));
            Rect row = RowRect(height);
            float buttonWidth = _style.Unit(84f);
            float valueWidth = Mathf.Max(0f, grid.Width - grid.LabelWidth - buttonWidth - _style.Unit(10f));
            _pending.Add(() =>
            {
                GUI.Label(grid.LabelRect(row), Content(label, null), _style.Body);
                GUI.Label(new Rect(row.x + grid.LabelWidth, row.y, valueWidth, height), value, _style.Value);
                Rect box = new Rect(row.x + grid.Width - buttonWidth, row.y + (height - _style.ButtonHeight) * 0.5f,
                    buttonWidth, _style.ButtonHeight);
                if (GUI.Button(box, buttonText, _style.Button)) onClick?.Invoke();
            });

            if (string.IsNullOrEmpty(detail)) return this;
            GUIStyle style = error ? _style.Error : _style.Hint;
            GUIContent content = Content(detail, null);
            float detailWidth = row.width - grid.LabelWidth;
            float detailHeight = _style.TextHeight(style, content, detailWidth);
            Rect detailRow = RowRect(detailHeight + _style.Unit(2f));
            _pending.Add(() => GUI.Label(new Rect(detailRow.x + grid.LabelWidth, detailRow.y, detailWidth,
                detailHeight), content, style));
            return this;
        }

        internal PageBuilder Hint(string text)
        {
            if (string.IsNullOrEmpty(text)) return this;
            Grid grid = EnsureGrid();
            GUIContent content = Content(text, null);
            float height = _style.TextHeight(_style.Hint, content, grid.Width);
            Rect row = RowRect(height + _style.Unit(6f));
            _pending.Add(() => GUI.Label(new Rect(row.x, row.y + _style.Unit(2f), grid.Width, height), content,
                _style.Hint));
            return this;
        }

        internal PageBuilder Divider()
        {
            Grid grid = EnsureGrid();
            Rect row = RowRect(_style.Unit(13f));
            _pending.Add(() => _style.DrawDivider(new Rect(row.x, row.y + _style.Unit(6f), grid.Width, 1f),
                Theme.Divider));
            return this;
        }

        internal PageBuilder Action(string text, Action onClick)
        {
            Rect row = RowRect(_style.ButtonHeight + _style.Unit(10f));
            Rect box = new Rect(row.x, row.y + _style.Unit(5f), row.width, _style.ButtonHeight);
            _pending.Add(() =>
            {
                if (GUI.Button(box, text, _style.Ghost)) onClick?.Invoke();
            });
            return this;
        }

        /// <summary>并排两个按钮，各占一半宽度。</summary>
        internal PageBuilder ButtonRow(string firstLabel, string firstTooltip, Action firstOnClick,
            string secondLabel, string secondTooltip, Action secondOnClick)
        {
            float gap = _style.Unit(10f);
            float width = Mathf.Max(80f, (_rowWidth - gap) * 0.5f);
            float height = _style.ButtonHeight;
            Rect row = RowRect(height);
            _pending.Add(() =>
            {
                Rect first = new Rect(row.x, row.y, width, height);
                Rect second = new Rect(row.x + width + gap, row.y, width, height);
                if (GUI.Button(first, Content(firstLabel, firstTooltip), _style.Button)) firstOnClick?.Invoke();
                if (GUI.Button(second, Content(secondLabel, secondTooltip), _style.Button)) secondOnClick?.Invoke();
            });
            return this;
        }

        /// <summary>整行正文段落（自动换行）。</summary>
        internal PageBuilder Paragraph(string text)
        {
            if (string.IsNullOrEmpty(text)) return this;
            Grid grid = EnsureGrid();
            GUIContent content = Content(text, null);
            float height = _style.TextHeight(_style.Body, content, grid.Width);
            Rect row = RowRect(height + _style.Unit(4f));
            _pending.Add(() => GUI.Label(new Rect(row.x, row.y, grid.Width, height), content, _style.Body));
            return this;
        }
    }
}
