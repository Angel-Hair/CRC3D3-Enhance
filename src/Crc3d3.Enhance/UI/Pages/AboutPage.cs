using System;
using UnityEngine;

namespace Crc3d3.Enhance
{
    internal sealed class AboutPage : ModPage
    {
        internal override string Title => S.T("about.title");

        internal override void Draw(PageBuilder page)
        {
            page.Card(S.T("about.card.links"))
                .ButtonRow(
                    S.T("about.button.modRepo"), PluginInfo.RepositoryUrl,
                    () => CopyLink(page, PluginInfo.RepositoryUrl),
                    S.T("about.button.localeRepo"), PluginInfo.LocalizationRepositoryUrl,
                    () => CopyLink(page, PluginInfo.LocalizationRepositoryUrl))
                .Hint(S.T("about.repo.mod", PluginInfo.RepositoryUrl))
                .Hint(S.T("about.repo.locale", PluginInfo.LocalizationRepositoryUrl));

            page.Card(S.T("about.card.notice"))
                .Paragraph(S.T("about.notice"));
        }

        private static void CopyLink(PageBuilder page, string url)
        {
            try
            {
                GUIUtility.systemCopyBuffer = url;
                Plugin.Log?.LogInfo("[About] copied repository link: " + url);
                page.Menu.SetStatus(S.T("about.copied"));
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning("[About] copy link failed: " + exception.Message);
                page.Menu.SetStatus(S.T("about.copyFailed"), true);
            }
        }
    }
}
