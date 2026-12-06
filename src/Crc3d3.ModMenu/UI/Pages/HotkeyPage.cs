using System.Collections.Generic;
using UnityEngine;

namespace Crc3d3.ModMenu
{
    internal sealed class HotkeyPage : ModPage
    {
        internal override string Title => "快捷键";

        internal override void Draw(ModMenu menu)
        {
            ModWidgets.BeginCard(menu);
            ModWidgets.Section(menu, "功能快捷键");
            ModWidgets.Hint(menu, "点击“改键”后按下新的键盘键或鼠标键；Esc 取消。");
            foreach (HotkeyBinding binding in menu.Hotkeys)
            {
                float row = ModWidgets.RowHeight(menu);
                GUILayout.BeginHorizontal();
                GUILayout.Label(binding.Label, menu.Style.Body, GUILayout.Width(menu.LabelWidth),
                    GUILayout.Height(row));
                GUILayout.Label(binding.Value.DisplayName(), menu.Style.Detail, GUILayout.Width(menu.Style.Unit(160f)),
                    GUILayout.Height(row));
                if (GUILayout.Button("改键", menu.Style.Button, GUILayout.Width(menu.Style.Unit(80f)),
                        GUILayout.Height(row)))
                {
                    menu.BeginCapture(binding);
                }
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();

                string conflict = menu.FindConflict(binding, binding.Value);
                if (!string.IsNullOrEmpty(conflict))
                    GUILayout.Label(conflict, menu.Style.Error);
                else
                    GUILayout.Label(binding.Description, menu.Style.Detail);
            }
            ModWidgets.EndCard();

            ModWidgets.BeginCard(menu);
            ModWidgets.Section(menu, "说明");
            ModWidgets.Hint(menu, "菜单键默认 F12；第一人称切换默认 V；自由转向默认鼠标左键。");
            ModWidgets.Hint(menu, "夜战里鼠标中键/右键是原生相机操作，第一人称激活期间会被 MOD 临时屏蔽。");
            ModWidgets.Hint(menu, "改键会保存到 BepInEx/config/crc3d3.modmenu.cfg。");
            ModWidgets.EndCard();

            if (GUILayout.Button("恢复快捷键默认值", menu.Style.Button, GUILayout.Height(menu.Style.ControlHeight(28f))))
            {
                foreach (HotkeyBinding binding in menu.Hotkeys)
                    binding.Set(binding.Default);
                menu.Config.SaveIfNeeded();
                menu.SetStatus("快捷键已恢复默认值。");
            }
        }
    }
}
