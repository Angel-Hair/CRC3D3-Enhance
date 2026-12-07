using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace Crc3d3.ModMenu
{
    /// <summary>
    /// 声明式页面构建器。所有设置行都走同一套列（Grid），
    /// 因此标签左边缘、控件起点、数值右边缘天然对齐。
    /// 页面只声明"有什么"，不再算宽度和行高。
    /// </summary>
    internal sealed class PageBuilder
    {
        private static readonly Dictionary<string, GUIContent> ContentCache = new Dictionary<string, GUIContent>();

        private readonly ModMenu _menu;
        private readonly ModStyle _style;
        private Grid _grid;
        private bool _hasGrid;
        private bool _card;

        internal PageBuilder(ModMenu menu)
        {
            _menu = menu;
            _style = menu.Style;
        }

        internal ModMenu Menu => _menu;
        internal ModConfig Config => _menu.Config;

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
            GUILayout.Space(_style.Unit(5f));
            GUILayout.BeginVertical(_style.Card);
            _card = true;
            _hasGrid = false;
            if (!string.IsNullOrEmpty(title)) DrawSection(title);
            return this;
        }

        internal PageBuilder Section(string title)
        {
            if (_card) DrawSection(title);
            return this;
        }

        internal void Finish()
        {
            CloseCard();
        }

        internal PageBuilder Blank(float designPixels)
        {
            EnsureGrid();
            GUILayout.Space(_style.Unit(designPixels));
            return this;
        }

        private void CloseCard()
        {
            if (!_card) return;
            GUILayout.Space(_style.Unit(4f));
            GUILayout.EndVertical();
            GUILayout.Space(_style.Unit(9f));
            _card = false;
            _hasGrid = false;
        }

        private void DrawSection(string title)
        {
            float textHeight = _style.Section.CalcHeight(Content(title, null), 100000f);
            float height = Mathf.Max(_style.Unit(22f), textHeight + _style.Unit(10f));
            Rect row = GUILayoutUtility.GetRect(1f, height, GUILayout.ExpandWidth(true));
            _style.DrawSectionMark(row, height);
            GUI.Label(new Rect(row.x + _style.Unit(11f), row.y, row.width - _style.Unit(11f), height), title,
                _style.Section);
        }

        // ------------------------------------------------------------------ 行骨架

        private Grid EnsureGrid()
        {
            if (_hasGrid) return _grid;
            Rect probe = GUILayoutUtility.GetRect(1f, 0f, GUILayout.ExpandWidth(true));
            float width = probe.width;
            if (width < 120f) width = _menu.BodyWidth;
            _grid = Grid.Create(width, _style.RowHeight);
            _hasGrid = true;
            return _grid;
        }

        private Rect RowRect(float height)
        {
            float gap = _style.RowGap;
            Rect row = GUILayoutUtility.GetRect(1f, height + gap, GUILayout.ExpandWidth(true));
            return new Rect(row.x, row.y, row.width, height);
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
            GUI.Label(grid.LabelRect(row), Content(label, tooltip), _style.Body);
            GUI.Label(new Rect(row.x + grid.LabelWidth, row.y, row.width - grid.LabelWidth, height),
                value ?? string.Empty, _style.Value);
            return this;
        }

        internal PageBuilder Toggle(string label, string tooltip, ConfigEntry<bool> entry, Action<bool> onChanged = null)
        {
            if (entry == null) return this;
            Grid grid = EnsureGrid();
            float height = LabelHeight(label, grid);
            Rect row = RowRect(height);
            GUI.Label(grid.LabelRect(row), Content(label, tooltip), _style.Body);

            Rect box = new Rect(row.x + grid.Width - _style.SwitchWidth,
                row.y + (height - _style.SwitchHeight) * 0.5f, _style.SwitchWidth, _style.SwitchHeight);
            if (_style.DrawSwitch(box, entry.Value, entry))
            {
                entry.Value = !entry.Value;
                _menu.ConfigTouched();
                if (onChanged != null) onChanged(entry.Value);
            }
            return this;
        }

        internal PageBuilder Slider(string label, string tooltip, float min, float max, ConfigEntry<float> entry,
            string format, bool deferred = false, Action<float> onChanged = null)
        {
            if (entry == null) return this;
            Grid grid = EnsureGrid();
            float height = LabelHeight(label, grid);
            Rect row = RowRect(height);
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
            return this;
        }

        internal PageBuilder IntSlider(string label, string tooltip, int min, int max, ConfigEntry<int> entry,
            string zeroText = null, Action<int> onChanged = null)
        {
            if (entry == null) return this;
            Grid grid = EnsureGrid();
            float height = LabelHeight(label, grid);
            Rect row = RowRect(height);
            GUI.Label(grid.LabelRect(row), Content(label, tooltip), _style.Body);

            int current = Mathf.Clamp(entry.Value, min, max);
            int next = Mathf.Clamp(Mathf.RoundToInt(_style.DrawSlider(grid.ControlRect(row), current, min, max)),
                min, max);
            if (next != entry.Value)
            {
                entry.Value = next;
                if (onChanged != null) onChanged(next);
            }
            string text = next == 0 && !string.IsNullOrEmpty(zeroText) ? zeroText : next.ToString();
            GUI.Label(grid.ValueRect(row), text, _style.ValueRight);
            return this;
        }

        internal PageBuilder Choice(string label, string tooltip, ConfigEntry<int> entry, string[] names,
            Action<int> onChanged = null)
        {
            if (entry == null || names == null || names.Length == 0) return this;
            Grid grid = EnsureGrid();
            float height = LabelHeight(label, grid);
            Rect row = RowRect(height);
            GUI.Label(grid.LabelRect(row), Content(label, tooltip), _style.Body);

            int index = Mathf.Clamp(entry.Value, 0, names.Length - 1);
            float width = Mathf.Min(grid.ControlWidth, _style.Unit(220f));
            Rect box = new Rect(row.x + grid.LabelWidth, row.y + (height - _style.ButtonHeight) * 0.5f, width,
                _style.ButtonHeight);
            if (GUI.Button(box, names[index], _style.Button))
            {
                int next = (index + 1) % names.Length;
                entry.Value = next;
                _menu.ConfigTouched();
                if (onChanged != null) onChanged(next);
            }
            return this;
        }

        internal PageBuilder Button(string label, string tooltip, string text, Action onClick)
        {
            Grid grid = EnsureGrid();
            float height = LabelHeight(label, grid);
            Rect row = RowRect(height);
            GUI.Label(grid.LabelRect(row), Content(label, tooltip), _style.Body);

            float width = _style.Unit(132f);
            Rect box = new Rect(row.x + grid.Width - width, row.y + (height - _style.ButtonHeight) * 0.5f, width,
                _style.ButtonHeight);
            if (GUI.Button(box, text, _style.Button)) onClick?.Invoke();
            return this;
        }

        internal PageBuilder KeyRow(string label, string value, string detail, bool error, string buttonText,
            Action onClick)
        {
            Grid grid = EnsureGrid();
            float height = Mathf.Max(grid.RowHeight, _style.Unit(36f));
            Rect row = RowRect(height);
            GUI.Label(grid.LabelRect(row), Content(label, null), _style.Body);

            float buttonWidth = _style.Unit(84f);
            float valueWidth = Mathf.Max(0f, grid.Width - grid.LabelWidth - buttonWidth - _style.Unit(10f));
            GUI.Label(new Rect(row.x + grid.LabelWidth, row.y, valueWidth, height), value, _style.Value);
            Rect box = new Rect(row.x + grid.Width - buttonWidth, row.y + (height - _style.ButtonHeight) * 0.5f,
                buttonWidth, _style.ButtonHeight);
            if (GUI.Button(box, buttonText, _style.Button)) onClick?.Invoke();

            if (!string.IsNullOrEmpty(detail))
            {
                GUIStyle style = error ? _style.Error : _style.Hint;
                GUIContent content = Content(detail, null);
                float detailWidth = row.width - grid.LabelWidth;
                float detailHeight = style.CalcHeight(content, detailWidth);
                Rect detailRow = RowRect(detailHeight + _style.Unit(2f));
                GUI.Label(new Rect(detailRow.x + grid.LabelWidth, detailRow.y, detailWidth, detailHeight), content,
                    style);
            }
            return this;
        }

        internal PageBuilder Hint(string text)
        {
            if (string.IsNullOrEmpty(text)) return this;
            Grid grid = EnsureGrid();
            GUIContent content = Content(text, null);
            float height = _style.Hint.CalcHeight(content, grid.Width);
            Rect row = RowRect(height + _style.Unit(6f));
            GUI.Label(new Rect(row.x, row.y + _style.Unit(2f), grid.Width, height), content, _style.Hint);
            return this;
        }

        internal PageBuilder Divider()
        {
            Grid grid = EnsureGrid();
            Rect row = RowRect(_style.Unit(13f));
            _style.DrawDivider(new Rect(row.x, row.y + _style.Unit(6f), grid.Width, 1f), Theme.Divider);
            return this;
        }

        internal PageBuilder Action(string text, Action onClick)
        {
            Rect row = RowRect(_style.ButtonHeight + _style.Unit(10f));
            Rect box = new Rect(row.x, row.y + _style.Unit(5f), row.width, _style.ButtonHeight);
            if (GUI.Button(box, text, _style.Ghost)) onClick?.Invoke();
            return this;
        }
    }
}
