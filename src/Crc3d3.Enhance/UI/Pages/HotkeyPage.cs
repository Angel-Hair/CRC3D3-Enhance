namespace Crc3d3.Enhance
{
    internal sealed class HotkeyPage : ModPage
    {
        internal override string Title => S.T("menu.page.hotkey");

        internal override void Draw(PageBuilder page)
        {
            page.Card(S.T("menu.hotkey.card"))
                .Hint(S.T("menu.hotkey.hint"));

            foreach (HotkeyBinding binding in page.Menu.Hotkeys)
            {
                string conflict = page.Menu.FindConflict(binding, binding.Value);
                page.KeyRow(binding.Label, binding.Value.DisplayName(), conflict ?? binding.DescriptionText,
                    conflict != null, S.T("menu.hotkey.rebind"), () => page.Menu.BeginCapture(binding));
            }

            page.Card(S.T("menu.hotkey.notes"))
                .Hint(S.T("menu.hotkey.note1"))
                .Hint(S.T("menu.hotkey.note2"))
                .Hint(S.T("menu.hotkey.note3"))
                .Hint(S.T("menu.hotkey.note4"))
                .Hint(S.T("menu.hotkey.note5"));

            page.Action(S.T("menu.hotkey.restore"), () =>
            {
                foreach (HotkeyBinding binding in page.Menu.Hotkeys) binding.Set(binding.Default);
                page.Menu.ConfigTouched();
                page.Menu.SetStatus(S.T("menu.hotkey.restored"));
            });
        }
    }
}
