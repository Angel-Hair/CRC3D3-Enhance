namespace Crc3d3.ModMenu
{
    internal sealed class FirstPersonPage : ModPage
    {
        private static readonly string[] HideModeNames = { "头部及身体皮肤", "整个角色", "不隐藏" };

        internal override string Title => "第一人称";

        internal override void Draw(PageBuilder page)
        {
            ModConfig config = page.Config;
            FirstPersonController fps = page.Menu.FirstPerson;

            page.Card("状态")
                .ReadOnly("当前状态", fps.StatusText)
                .ReadOnly("城市可用性", fps.CityDiagnostic)
                .ReadOnly("夜战可用性", fps.RomanceDiagnostic)
                .ReadOnly("视角模式", fps.FreeLookActive ? "自由视角" : "普通")
                .ReadOnly("切换键", config.ToggleHotkey.DisplayName())
                .ReadOnly("自由视角键", config.FreeLookHotkey.DisplayName())
                .Button("自由视角", "等价于按下自由视角键；第一人称未激活时无效。", "切换",
                    () => fps.ToggleFreeLookFromMenu())
                .Hint("普通模式：A/D 为横移，身体始终跟随镜头。自由视角：A/D 转身，W/S 沿身体前后，镜头不再决定行进方向。")
                .Toggle("启用第一人称", "关闭后切换键不再生效。", config.FirstPersonEnabled, value =>
                {
                    if (!value) fps.StopExternally("第一人称已关闭。");
                });

            page.Card("视角")
                .Toggle("完全自由转向", "取消镜头相对身体的左右角度限制；俯仰仍限制 ±85°。", config.FullFreeLook)
                .Slider("左右限制", "镜头相对身体的最大左右角度。", 0f, 180f, config.YawLimit, "0°")
                .Slider("上仰限制", "自由视角时向上最大角度。", 0f, 85f, config.PitchUpLimit, "0°")
                .Slider("下俯限制", "自由视角时向下最大角度。", 0f, 85f, config.PitchDownLimit, "0°")
                .Slider("转向速度", "自由视角下按住 A/D 的转身速度。", 60f, 900f, config.TurnSpeed, "0°/s")
                .Slider("后退速度", "自由视角下 S 后退的速度倍率。", 0.1f, 1f, config.BackwardSpeedScale, "0.00x")
                .Slider("鼠标灵敏度", "叠加在游戏原生相机灵敏度上。", 0.1f, 5f, config.Sensitivity, "0.00x")
                .Slider("视野角 FOV", "0 = 沿用游戏镜头。", 0f, 120f, config.Fov, "0°");

            page.Card("回中")
                .Toggle("自动回中", "停止转动视角一段时间后让镜头回到身体朝向；只在自由视角与夜战中生效。", config.Recenter)
                .Slider("等待时间", "最后一次视角输入之后等待多久开始回中。", 0f, 5f, config.RecenterDelay, "0.0s")
                .Slider("回中速度", "度/秒。", 10f, 720f, config.RecenterSpeed, "0°/s")
                .Toggle("同时回正俯仰", "关闭则只回正左右角度。", config.RecenterPitch)
                .Hint("普通模式下身体始终追镜头，镜头没有需要回正的偏角，所以回中不会介入。");

            page.Card("位置与效果")
                .Slider("左右偏移", "正数向右。", -1f, 1f, config.OffsetX, "0.00m")
                .Slider("上下偏移", "正数向上。", -1f, 1f, config.OffsetY, "0.00m")
                .Slider("前后偏移", "正数向前。", -1f, 1f, config.OffsetZ, "0.00m")
                .Slider("近裁剪面", "过小可能穿模，过大可能看到脖子。", 0.01f, 0.2f, config.NearClip, "0.000")
                .Choice("隐藏模式", "默认隐藏头部并裁掉身体皮肤顶部，避免第一人称视角被后脑/颈部挡住。", config.HideMode,
                    HideModeNames, _ => fps.RefreshHideMode())
                .Slider("身体皮肤裁剪高度", "0%=裁到胸口，50%=裁到颈部，100%=不裁；按肩线/颈部骨骼锚定，松开鼠标后应用。",
                    0f, 100f, config.BodySkinHidePercent, "0%", true);

            page.Card("夜战")
                .Toggle("夜战自动进入", "进入夜战主阶段且男主可见时自动接管。", config.RomanceAutoEnter)
                .Toggle("夜战允许自由视角", "关闭则只做男主眼位固定视角。", config.RomanceFreeLook)
                .Hint("夜战里用同一个自由视角键切换环视；左键仍然可以推进对话。");

            page.Card("调试")
                .Toggle("详细日志", "输出状态切换和相机接管原因。", config.Debug);

            page.Action("恢复第一人称页默认值", () =>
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
                config.Fov.Value = 0f;
                config.Sensitivity.Value = 1f;
                config.NearClip.Value = 0.05f;
                config.RomanceAutoEnter.Value = true;
                config.RomanceFreeLook.Value = true;
                config.SaveIfNeeded();
                fps.RefreshHideMode();
                page.Menu.SetStatus("第一人称页已恢复默认值。");
            });
        }
    }
}
