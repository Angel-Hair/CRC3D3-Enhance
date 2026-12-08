namespace Crc3d3.ModMenu
{
    internal sealed class HotkeyPage : ModPage
    {
        internal override string Title => "快捷键";

        internal override void Draw(PageBuilder page)
        {
            page.Card("功能快捷键")
                .Hint("点击“改键”后按下新的键盘键或鼠标键；Esc 取消。");

            foreach (HotkeyBinding binding in page.Menu.Hotkeys)
            {
                string conflict = page.Menu.FindConflict(binding, binding.Value);
                page.KeyRow(binding.Label, binding.Value.DisplayName(), conflict ?? binding.Description,
                    conflict != null, "改键", () => page.Menu.BeginCapture(binding));
            }

            page.Card("说明")
                .Hint("菜单键默认 F12；第一人称切换默认 V；自由视角切换默认 B。")
                .Hint("自由视角是切换式：按一次进入，再按一次回到普通模式。城市与夜战通用。")
                .Hint("左键保持游戏原生用途（夜战推进对话），本插件不再占用。")
                .Hint("改键会保存到 BepInEx/config/crc3d3.modmenu.cfg。");

            page.Action("恢复快捷键默认值", () =>
            {
                foreach (HotkeyBinding binding in page.Menu.Hotkeys) binding.Set(binding.Default);
                page.Menu.ConfigTouched();
                page.Menu.SetStatus("快捷键已恢复默认值。");
            });
        }
    }
}
