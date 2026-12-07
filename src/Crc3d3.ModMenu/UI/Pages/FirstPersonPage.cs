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
                .ReadOnly("切换键", config.ToggleHotkey.DisplayName())
                .ReadOnly("自由转向", "按住 " + config.FreeLookHotkey.DisplayName())
                .Hint("正常态身体跟随镜头；按住自由转向键后身体冻结、镜头独立转向，前进方向锁定为转向前的身体方向。")
                .Toggle("启用第一人称", "关闭后切换键不再生效。", config.FirstPersonEnabled, value =>
                {
                    if (!value) fps.StopExternally("第一人称已关闭。");
                });

            page.Card("视角")
                .Toggle("完全自由转向", "取消左右角度限制；俯仰仍限制 ±85°。", config.FullFreeLook)
                .Slider("左右限制", "自由转向和站定不动时，镜头相对身体的最大左右角度。", 0f, 180f, config.YawLimit,
                    "0°")
                .Slider("上仰限制", "自由转向时向上最大角度。", 0f, 85f, config.PitchUpLimit, "0°")
                .Slider("下俯限制", "自由转向时向下最大角度。", 0f, 85f, config.PitchDownLimit, "0°")
                .Slider("鼠标灵敏度", "叠加在游戏原生相机灵敏度上。", 0.1f, 5f, config.Sensitivity, "0.00x")
                .Slider("视野角 FOV", "0 = 沿用游戏镜头。", 0f, 120f, config.Fov, "0°");

            page.Card("回中")
                .Toggle("自动回中", "松开自由转向键并空闲一段时间后缓慢回中。", config.Recenter)
                .Slider("等待时间", "松开后等待多久开始回中。", 0f, 5f, config.RecenterDelay, "0.0s")
                .Slider("回中速度", "度/秒。", 10f, 720f, config.RecenterSpeed, "0°/s");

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
                .Toggle("夜战允许自由转向", "关闭则只做男主眼位固定视角，不抢鼠标。", config.RomanceFreeLook)
                .Hint("夜战相机由 @RomanceCamera 控制；第一人称激活期间会临时屏蔽原生中键/右键相机输入，退出后恢复。");

            page.Card("调试")
                .Toggle("详细日志", "输出状态切换和相机接管原因。", config.Debug);

            page.Action("恢复第一人称页默认值", () =>
            {
                config.FirstPersonEnabled.Value = true;
                config.FullFreeLook.Value = false;
                config.YawLimit.Value = 105f;
                config.PitchUpLimit.Value = 60f;
                config.PitchDownLimit.Value = 60f;
                config.Recenter.Value = false;
                config.RecenterDelay.Value = 1.5f;
                config.RecenterSpeed.Value = 180f;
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
