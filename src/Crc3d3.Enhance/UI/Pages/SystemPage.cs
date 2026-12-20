using UnityEngine;

namespace Crc3d3.Enhance
{
    internal sealed class SystemPage : ModPage
    {
        internal override string Title => S.T("menu.page.system");

        internal override void Draw(PageBuilder page)
        {
            ModConfig config = page.Config;

            page.Card(S.T("sys.card.general"))
                .Toggle(S.T("sys.enabled.label"), S.T("sys.enabled.tip"), config.Enabled, value =>
                {
                    if (value) return;
                    page.Menu.FirstPerson.StopExternally("fps.stop.modOff");
                    FpsCounterTweak.Apply(config);
                })
                .Hint(S.T("sys.general.hint"));

            page.Card(S.T("sys.card.lang"))
                .ChoiceValue(S.T("lang.label"), S.T("lang.tip"), config.Language, Langs.ConfigValues,
                    value => value == Langs.Auto
                        ? S.T("lang.autoWith", S.CurrentName)
                        : Langs.DisplayName(value == Langs.ZhCn ? Lang.ZhCn : Lang.En),
                    value => config.SetLanguage(value))
                .ReadOnly(S.T("lang.detected"), Application.systemLanguage + " → " + S.CurrentName)
                .Hint(S.T("lang.hint"));

            page.Card(S.T("sys.card.fps"))
                .Toggle(S.T("sys.unlockFps.label"), S.T("sys.unlockFps.tip"), config.UnlockFps,
                    _ => FpsUnlocker.ApplyFromConfig(config))
                .IntSlider(S.T("sys.maxFps.label"), S.T("sys.maxFps.tip"), 0, 360, config.MaxFps,
                    S.T("sys.maxFps.zero"), null, true)
                .Slider(S.T("sys.fpsTextScale.label"), S.T("sys.fpsTextScale.tip"),
                    FpsCounterTweak.MinScale, FpsCounterTweak.MaxScale, config.FpsTextScale, "0.00x", false,
                    _ => FpsCounterTweak.Apply(config))
                .ReadOnly(S.T("sys.fpsText.base"),
                    FpsCounterTweak.BaseSize > 0f ? FpsCounterTweak.BaseSize.ToString("0.#") : "-")
                .Toggle(S.T("sys.showFps.label"), S.T("sys.showFps.tip"), config.ShowFps)
                .ReadOnly(S.T("sys.currentFps.label"), FpsMeter.Value.ToString())
                .ReadOnly(S.T("sys.targetFrameRate.label"), Application.targetFrameRate.ToString())
                .ReadOnly(S.T("sys.vsync.label"), QualitySettings.vSyncCount.ToString())
                .Hint(S.T("sys.fps.hint"));

            FovController fov = page.Menu.Fov;
            string baseFov = "-";
            string tpsFov = "-";
            string fpFov = "-";
            if (fov != null && fov.TryGetBaseFov(out float baseValue))
            {
                baseFov = baseValue.ToString("0.#") + "°";
                tpsFov = fov.EffectiveTpsFov.ToString("0.#") + "°";
                fpFov = fov.EffectiveFpFov.ToString("0.#") + "°";
            }

            page.Card(S.T("sys.card.fov"))
                .IntSlider(S.T("sys.tpsFovOffset.label"), S.T("sys.tpsFovOffset.tip"),
                    FovController.MinOffset, FovController.MaxOffset, config.TpsFovOffset,
                    S.T("sys.fov.follow"), null, false, OffsetText)
                .IntSlider(S.T("sys.fpFovOffset.label"), S.T("sys.fpFovOffset.tip"),
                    FovController.MinOffset, FovController.MaxOffset, config.FpFovOffset,
                    S.T("sys.fov.follow"), null, false, OffsetText)
                .ReadOnly(S.T("sys.fov.game"), baseFov)
                .ReadOnly(S.T("sys.fov.tpsEffective"), tpsFov)
                .ReadOnly(S.T("sys.fov.fpEffective"), fpFov)
                .Hint(S.T("sys.fov.hint"));

            page.Card(S.T("sys.card.ui"))
                .Slider(S.T("sys.uiScale.label"), S.T("sys.uiScale.tip"), 0.8f, 1.5f, config.UiScale,
                    "0.00", true)
                .Slider(S.T("sys.fontScale.label"), S.T("sys.fontScale.tip"), 0.8f, 1.5f, config.FontScale,
                    "0.00", true)
                .Hint(S.T("sys.font.hint"));

            page.Action(S.T("sys.reset"), () =>
            {
                config.UnlockFps.Value = false;
                config.MaxFps.Value = 0;
                config.FpsTextScale.Value = 1f;
                config.ShowFps.Value = true;
                config.TpsFovOffset.Value = 0;
                config.FpFovOffset.Value = 0;
                config.UiScale.Value = 1.25f;
                config.FontScale.Value = 1.25f;
                config.SaveIfNeeded();
                FpsUnlocker.ApplyFromConfig(config);
                FpsCounterTweak.Apply(config);
                page.Menu.SetStatus(S.T("sys.reset.done"));
            });
        }

        private static string OffsetText(int value)
        {
            if (value == 0) return S.T("sys.fov.follow");
            return (value > 0 ? "+" : string.Empty) + value + "°";
        }
    }
}
