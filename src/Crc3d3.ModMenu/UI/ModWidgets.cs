using System;
using UnityEngine;

namespace Crc3d3.ModMenu
{
    internal abstract class ModPage
    {
        internal abstract string Title { get; }
        internal abstract void Draw(ModMenu menu);
    }

    internal static class ModWidgets
    {
        internal static float RowHeight(ModMenu menu)
        {
            return Mathf.Max(menu.Style.Body.lineHeight + menu.Style.Unit(8f), menu.Style.ControlHeight(28f));
        }

        internal static void Section(ModMenu menu, string text)
        {
            GUILayout.Space(menu.Style.Unit(10f));
            GUILayout.Label(text, menu.Style.Heading, GUILayout.MinHeight(menu.Style.Heading.lineHeight + menu.Style.Unit(3f)));
            GUILayout.Space(menu.Style.Unit(2f));
        }

        internal static void Hint(ModMenu menu, string text)
        {
            GUILayout.Label(text, menu.Style.Detail, GUILayout.MinHeight(menu.Style.Detail.lineHeight + menu.Style.Unit(3f)));
        }

        internal static bool ToggleRow(ModMenu menu, string label, string tooltip, bool value)
        {
            float row = RowHeight(menu);
            GUILayout.BeginHorizontal();
            GUILayout.Label(new GUIContent(label, tooltip), menu.Style.Body, GUILayout.Width(menu.LabelWidth),
                GUILayout.Height(row));
            bool result = value;
            if (GUILayout.Button(value ? "开" : "关", menu.Style.Button,
                    GUILayout.Width(menu.Style.Unit(54f)), GUILayout.Height(row)))
                result = !value;
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            return result;
        }

        internal static float SliderRow(ModMenu menu, string label, string tooltip, float min, float max,
            float value, string format)
        {
            float row = RowHeight(menu);
            GUILayout.BeginHorizontal();
            GUILayout.Label(new GUIContent(label, tooltip), menu.Style.Body, GUILayout.Width(menu.LabelWidth),
                GUILayout.Height(row));
            float sliderHeight = menu.Style.Unit(18f);
            GUILayout.BeginVertical(GUILayout.Height(row), GUILayout.ExpandWidth(true));
            GUILayout.Space(Mathf.Max(0f, (row - sliderHeight) * 0.5f));
            float result = GUILayout.HorizontalSlider(value, min, max,
                GUILayout.Height(sliderHeight), GUILayout.ExpandWidth(true));
            GUILayout.EndVertical();
            GUILayout.Label(result.ToString(format), menu.Style.Detail, GUILayout.Width(menu.Style.Unit(76f)),
                GUILayout.Height(row));
            GUILayout.EndHorizontal();
            return result;
        }

        internal static int IntSliderRow(ModMenu menu, string label, string tooltip, int min, int max,
            int value, string suffix = "")
        {
            float row = RowHeight(menu);
            GUILayout.BeginHorizontal();
            GUILayout.Label(new GUIContent(label, tooltip), menu.Style.Body, GUILayout.Width(menu.LabelWidth),
                GUILayout.Height(row));
            float sliderHeight = menu.Style.Unit(18f);
            GUILayout.BeginVertical(GUILayout.Height(row), GUILayout.ExpandWidth(true));
            GUILayout.Space(Mathf.Max(0f, (row - sliderHeight) * 0.5f));
            int result = Mathf.RoundToInt(GUILayout.HorizontalSlider(value, min, max,
                GUILayout.Height(sliderHeight), GUILayout.ExpandWidth(true)));
            GUILayout.EndVertical();
            GUILayout.Label(result + suffix, menu.Style.Detail, GUILayout.Width(menu.Style.Unit(76f)),
                GUILayout.Height(row));
            GUILayout.EndHorizontal();
            return result;
        }

        internal static void LabelRow(ModMenu menu, string label, string value, string tooltip = null)
        {
            float row = RowHeight(menu);
            GUILayout.BeginHorizontal();
            GUILayout.Label(new GUIContent(label, tooltip), menu.Style.Body, GUILayout.Width(menu.LabelWidth),
                GUILayout.Height(row));
            GUILayout.Label(value ?? string.Empty, menu.Style.Detail, GUILayout.ExpandWidth(true),
                GUILayout.Height(row));
            GUILayout.EndHorizontal();
        }

        internal static bool ButtonRow(ModMenu menu, string label, string button, string tooltip = null)
        {
            float row = RowHeight(menu);
            GUILayout.BeginHorizontal();
            GUILayout.Label(new GUIContent(label, tooltip), menu.Style.Body, GUILayout.Width(menu.LabelWidth),
                GUILayout.Height(row));
            bool clicked = GUILayout.Button(button, menu.Style.Button,
                GUILayout.Width(menu.Style.Unit(130f)), GUILayout.Height(row));
            GUILayout.EndHorizontal();
            return clicked;
        }

        internal static void BeginCard(ModMenu menu)
        {
            GUILayout.BeginVertical(menu.Style.Card);
        }

        internal static void EndCard()
        {
            GUILayout.EndVertical();
        }

        internal static void Divider(ModMenu menu)
        {
            GUILayout.Space(menu.Style.Unit(4f));
            ModStyle.Paint(GUILayoutUtility.GetRect(1f, menu.Style.Unit(1f), GUILayout.ExpandWidth(true)),
                ModStyle.Line);
            GUILayout.Space(menu.Style.Unit(4f));
        }
    }

    internal static class FpsMeter
    {
        private static int _frames;
        private static float _time;
        private static int _value;

        internal static int Value => _value;

        internal static void Tick()
        {
            _frames++;
            _time += Time.unscaledDeltaTime;
            if (_time < 0.5f) return;
            _value = Mathf.RoundToInt(_frames / _time);
            _frames = 0;
            _time = 0f;
        }
    }
}


