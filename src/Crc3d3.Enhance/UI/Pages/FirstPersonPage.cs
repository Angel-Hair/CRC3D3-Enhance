namespace Crc3d3.Enhance
{
    internal sealed class FirstPersonPage : ModPage
    {
        internal override string Title => S.T("menu.page.firstPerson");

        internal override void Draw(PageBuilder page)
        {
            ModConfig config = page.Config;
            FirstPersonController fps = page.Menu.FirstPerson;
            string[] hideModes = { S.T("fp.hideMode.0"), S.T("fp.hideMode.1"), S.T("fp.hideMode.2") };

            page.Card(S.T("fp.card.status"))
                .ReadOnly(S.T("fp.status.current"), fps.StatusText)
                .ReadOnly(S.T("fp.diag.city"), fps.CityDiagnostic)
                .ReadOnly(S.T("fp.diag.romance"), fps.RomanceDiagnostic)
                .ReadOnly(S.T("fp.view.mode"), fps.ViewModeText)
                .ReadOnly(S.T("fp.toggleKey.label"), config.ToggleHotkey.DisplayName())
                .ReadOnly(S.T("fp.freeLookKey.label"), config.FreeLookHotkey.DisplayName())
                .ReadOnly(S.T("fp.stealthKey.label"), config.StealthHotkey.DisplayName())
                .ReadOnly(S.T("fp.stealth.state.label"), page.Menu.Stealth.StatusText)
                .Button(fps.ToggleViewLabel, fps.ToggleViewTip, S.T("fp.button.switch"),
                    () => fps.ToggleFreeLookFromMenu())
                .Hint(S.T("fp.hint.normalVsFree"))
                .Toggle(S.T("fp.enabled.label"), S.T("fp.enabled.tip"), config.FirstPersonEnabled, value =>
                {
                    if (!value) fps.StopExternally("fps.stop.fpOff");
                });

            page.Card(S.T("fp.card.view"))
                .Toggle(S.T("fp.fullFreeLook.label"), S.T("fp.fullFreeLook.tip"), config.FullFreeLook)
                .Slider(S.T("fp.yawLimit.label"), S.T("fp.yawLimit.tip"), 0f, 180f, config.YawLimit, "0°")
                .Slider(S.T("fp.pitchUp.label"), S.T("fp.pitchUp.tip"), 0f, 85f, config.PitchUpLimit, "0°")
                .Slider(S.T("fp.pitchDown.label"), S.T("fp.pitchDown.tip"), 0f, 85f, config.PitchDownLimit, "0°")
                .Slider(S.T("fp.turnSpeed.label"), S.T("fp.turnSpeed.tip"), 60f, 900f, config.TurnSpeed, "0°/s")
                .Slider(S.T("fp.backward.label"), S.T("fp.backward.tip"), 0.1f, 1f, config.BackwardSpeedScale,
                    "0.00x")
                .Slider(S.T("fp.sensitivity.label"), S.T("fp.sensitivity.tip"), 0.1f, 5f, config.Sensitivity,
                    "0.00x");

            page.Card(S.T("fp.card.controls"))
                .Toggle(S.T("fp.autoFreeLook.label"), S.T("fp.autoFreeLook.tip"), config.AutoFreeLookInHolding)
                .Toggle(S.T("fp.wheelFov.label"), S.T("fp.wheelFov.tip"), config.WheelFov)
                .Hint(S.T("fp.wheelFov.hint"));

            page.Card(S.T("fp.card.recenter"))
                .Toggle(S.T("fp.recenter.label"), S.T("fp.recenter.tip"), config.Recenter)
                .Slider(S.T("fp.recenterDelay.label"), S.T("fp.recenterDelay.tip"), 0f, 5f,
                    config.RecenterDelay, "0.0s")
                .Slider(S.T("fp.recenterSpeed.label"), S.T("fp.recenterSpeed.tip"), 10f, 720f,
                    config.RecenterSpeed, "0°/s")
                .Toggle(S.T("fp.recenterPitch.label"), S.T("fp.recenterPitch.tip"), config.RecenterPitch)
                .Hint(S.T("fp.recenter.hint"));

            page.Card(S.T("fp.card.position"))
                .Slider(S.T("fp.offsetX.label"), S.T("fp.offsetX.tip"), -1f, 1f, config.OffsetX, "0.00m")
                .Slider(S.T("fp.offsetY.label"), S.T("fp.offsetY.tip"), -1f, 1f, config.OffsetY, "0.00m")
                .Slider(S.T("fp.offsetZ.label"), S.T("fp.offsetZ.tip"), -1f, 1f, config.OffsetZ, "0.00m")
                .Slider(S.T("fp.nearClip.label"), S.T("fp.nearClip.tip"), 0.01f, 0.2f, config.NearClip, "0.000")
                .Choice(S.T("fp.hideMode.label"), S.T("fp.hideMode.tip"), config.HideMode, hideModes,
                    _ => fps.RefreshHideMode())
                .Slider(S.T("fp.bodySkin.label"), S.T("fp.bodySkin.tip"), 0f, 100f,
                    config.BodySkinHidePercent, "0%", true);

            page.Card(S.T("fp.card.romance"))
                .Hint(S.T("fp.romance.hint"));

            page.Card(S.T("fp.card.debug"))
                .Toggle(S.T("fp.debug.label"), S.T("fp.debug.tip"), config.Debug);

            page.Action(S.T("fp.reset"), () =>
            {
                config.FirstPersonEnabled.Value = true;
                config.FullFreeLook.Value = false;
                config.YawLimit.Value = 105f;
                config.PitchUpLimit.Value = 60f;
                config.PitchDownLimit.Value = 60f;
                config.TurnSpeed.Value = 360f;
                config.BackwardSpeedScale.Value = 0.8f;
                config.Recenter.Value = false;
                config.RecenterDelay.Value = 1.5f;
                config.RecenterSpeed.Value = 180f;
                config.RecenterPitch.Value = true;
                config.OffsetX.Value = 0f;
                config.OffsetY.Value = 0f;
                config.OffsetZ.Value = 0f;
                config.HideMode.Value = 0;
                config.BodySkinHidePercent.Value = 50f;
                config.AutoFreeLookInHolding.Value = true;
                config.WheelFov.Value = true;
                config.Sensitivity.Value = 1f;
                config.NearClip.Value = 0.05f;
                config.SaveIfNeeded();
                fps.RefreshHideMode();
                page.Menu.SetStatus(S.T("fp.reset.done"));
            });
        }
    }
}
