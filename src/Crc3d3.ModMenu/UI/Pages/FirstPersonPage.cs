using UnityEngine;

namespace Crc3d3.ModMenu
{
    internal sealed class FirstPersonPage : ModPage
    {
        private float _bodyHideDraft = -1f;
        private bool _bodyHideHeld;

        internal override string Title => "第一人称";

        internal override void Draw(ModMenu menu)
        {
            ModConfig cfg = menu.Config;
            FirstPersonController fps = menu.FirstPerson;

            ModWidgets.BeginCard(menu);
            ModWidgets.Section(menu, "状态");
            ModWidgets.LabelRow(menu, "当前状态", fps.StatusText);
            ModWidgets.LabelRow(menu, "城市可用性", fps.CityDiagnostic);
            ModWidgets.LabelRow(menu, "夜战可用性", fps.RomanceDiagnostic);
            ModWidgets.LabelRow(menu, "切换键", cfg.ToggleHotkey.DisplayName());
            ModWidgets.LabelRow(menu, "自由转向", "按住 " + cfg.FreeLookHotkey.DisplayName());
            ModWidgets.Hint(menu, "正常态身体跟随镜头；按住自由转向键后身体冻结、镜头独立转向，前进方向锁定为转向前的身体方向。");
            bool enabled = ModWidgets.ToggleRow(menu, "启用第一人称", "关闭后 V 键不再切换。", cfg.FirstPersonEnabled.Value);
            if (enabled != cfg.FirstPersonEnabled.Value)
            {
                cfg.FirstPersonEnabled.Value = enabled;
                cfg.SaveIfNeeded();
                if (!enabled) fps.StopExternally("第一人称已关闭。");
            }
            ModWidgets.EndCard();

            ModWidgets.BeginCard(menu);
            ModWidgets.Section(menu, "视角");
            bool full = ModWidgets.ToggleRow(menu, "完全自由转向", "取消左右角度限制；俯仰仍限制 ±85°。", cfg.FullFreeLook.Value);
            if (full != cfg.FullFreeLook.Value) cfg.FullFreeLook.Value = full;

            float yawLimit = ModWidgets.SliderRow(menu, "左右限制", "自由转向和站定不动时，镜头相对身体的最大左右角度。", 0f, 180f,
                cfg.YawLimit.Value, "0°");
            if (!Mathf.Approximately(yawLimit, cfg.YawLimit.Value)) cfg.YawLimit.Value = yawLimit;

            float up = ModWidgets.SliderRow(menu, "上仰限制", "自由转向时向上最大角度。", 0f, 85f,
                cfg.PitchUpLimit.Value, "0°");
            if (!Mathf.Approximately(up, cfg.PitchUpLimit.Value)) cfg.PitchUpLimit.Value = up;

            float down = ModWidgets.SliderRow(menu, "下俯限制", "自由转向时向下最大角度。", 0f, 85f,
                cfg.PitchDownLimit.Value, "0°");
            if (!Mathf.Approximately(down, cfg.PitchDownLimit.Value)) cfg.PitchDownLimit.Value = down;

            float sensitivity = ModWidgets.SliderRow(menu, "鼠标灵敏度", "叠加在游戏原生相机灵敏度上。", 0.1f, 5f,
                cfg.Sensitivity.Value, "0.00x");
            if (!Mathf.Approximately(sensitivity, cfg.Sensitivity.Value)) cfg.Sensitivity.Value = sensitivity;

            float fov = ModWidgets.SliderRow(menu, "视野角 FOV", "0 = 沿用游戏镜头。", 0f, 120f, cfg.Fov.Value, "0°");
            if (!Mathf.Approximately(fov, cfg.Fov.Value)) cfg.Fov.Value = fov;
            ModWidgets.EndCard();

            ModWidgets.BeginCard(menu);
            ModWidgets.Section(menu, "回中");
            bool recenter = ModWidgets.ToggleRow(menu, "自动回中", "松开自由转向键并空闲一段时间后缓慢回中。", cfg.Recenter.Value);
            if (recenter != cfg.Recenter.Value) cfg.Recenter.Value = recenter;

            float delay = ModWidgets.SliderRow(menu, "等待时间", "松开后等待多久开始回中。", 0f, 5f,
                cfg.RecenterDelay.Value, "0.0s");
            if (!Mathf.Approximately(delay, cfg.RecenterDelay.Value)) cfg.RecenterDelay.Value = delay;

            float speed = ModWidgets.SliderRow(menu, "回中速度", "度/秒。", 10f, 720f, cfg.RecenterSpeed.Value, "0°/s");
            if (!Mathf.Approximately(speed, cfg.RecenterSpeed.Value)) cfg.RecenterSpeed.Value = speed;
            ModWidgets.EndCard();

            ModWidgets.BeginCard(menu);
            ModWidgets.Section(menu, "位置与效果");
            float ox = ModWidgets.SliderRow(menu, "左右偏移", "正数向右。", -1f, 1f, cfg.OffsetX.Value, "0.00m");
            if (!Mathf.Approximately(ox, cfg.OffsetX.Value)) cfg.OffsetX.Value = ox;
            float oy = ModWidgets.SliderRow(menu, "上下偏移", "正数向上。", -1f, 1f, cfg.OffsetY.Value, "0.00m");
            if (!Mathf.Approximately(oy, cfg.OffsetY.Value)) cfg.OffsetY.Value = oy;
            float oz = ModWidgets.SliderRow(menu, "前后偏移", "正数向前。", -1f, 1f, cfg.OffsetZ.Value, "0.00m");
            if (!Mathf.Approximately(oz, cfg.OffsetZ.Value)) cfg.OffsetZ.Value = oz;


            float near = ModWidgets.SliderRow(menu, "近裁剪面", "过小可能穿模，过大可能看到脖子。", 0.01f, 0.2f,
                cfg.NearClip.Value, "0.000");
            if (!Mathf.Approximately(near, cfg.NearClip.Value)) cfg.NearClip.Value = near;

            string[] hideNames = { "头部及身体皮肤", "整个角色", "不隐藏" };
            int hide = Mathf.Clamp(cfg.HideMode.Value, 0, 2);
            if (GUILayout.Button("隐藏模式：" + hideNames[hide], menu.Style.Button,
                    GUILayout.Height(menu.Style.ControlHeight(28f))))
            {
                hide = (hide + 1) % 3;
                cfg.HideMode.Value = hide;
                fps.RefreshHideMode();
            }
            ModWidgets.Hint(menu, "默认会隐藏头部并裁掉身体皮肤顶部，避免第一人称视角被后脑/颈部挡住；隐藏整个角色会连衣服一起消失。");

            if (!_bodyHideHeld) _bodyHideDraft = cfg.BodySkinHidePercent.Value;
            _bodyHideDraft = ModWidgets.SliderRow(menu, "身体皮肤裁剪高度",
                "0%=裁到胸口，50%=裁到颈部（默认），100%=不裁；按肩线/颈部骨骼锚定，松开鼠标后应用。",
                0f, 100f, _bodyHideDraft, "0%");
            if (Input.GetMouseButton(0))
            {
                _bodyHideHeld = true;
            }
            else
            {
                _bodyHideHeld = false;
                if (!Mathf.Approximately(_bodyHideDraft, cfg.BodySkinHidePercent.Value))
                    cfg.BodySkinHidePercent.Value = _bodyHideDraft;
            }
            ModWidgets.EndCard();

            ModWidgets.BeginCard(menu);
            ModWidgets.Section(menu, "夜战");
            bool auto = ModWidgets.ToggleRow(menu, "夜战自动进入", "进入夜战主阶段且男主可见时自动接管。", cfg.RomanceAutoEnter.Value);
            if (auto != cfg.RomanceAutoEnter.Value) cfg.RomanceAutoEnter.Value = auto;
            bool romanceFree = ModWidgets.ToggleRow(menu, "夜战允许自由转向", "关闭则只做男主眼位固定视角，不抢鼠标。", cfg.RomanceFreeLook.Value);
            if (romanceFree != cfg.RomanceFreeLook.Value) cfg.RomanceFreeLook.Value = romanceFree;
            ModWidgets.Hint(menu, "夜战相机由 @RomanceCamera 控制；第一人称激活期间会临时屏蔽原生中键/右键相机输入，退出后恢复。");
            ModWidgets.EndCard();

            ModWidgets.BeginCard(menu);
            ModWidgets.Section(menu, "调试");
            bool debug = ModWidgets.ToggleRow(menu, "详细日志", "输出状态切换和相机接管原因。", cfg.Debug.Value);
            if (debug != cfg.Debug.Value) cfg.Debug.Value = debug;
            ModWidgets.EndCard();

            if (GUILayout.Button("恢复第一人称页默认值", menu.Style.Button,
                    GUILayout.Height(menu.Style.ControlHeight(28f))))
            {
                cfg.FirstPersonEnabled.Value = true;
                cfg.FullFreeLook.Value = false;
                cfg.YawLimit.Value = 105f;
                cfg.PitchUpLimit.Value = 60f;
                cfg.PitchDownLimit.Value = 60f;
                cfg.Recenter.Value = false;
                cfg.RecenterDelay.Value = 1.5f;
                cfg.RecenterSpeed.Value = 180f;
                cfg.OffsetX.Value = 0f;
                cfg.OffsetY.Value = 0f;
                cfg.OffsetZ.Value = 0f;
                cfg.HideMode.Value = 0;
                cfg.BodySkinHidePercent.Value = 50f;

                cfg.Fov.Value = 0f;
                cfg.Sensitivity.Value = 1f;
                cfg.NearClip.Value = 0.05f;
                cfg.RomanceAutoEnter.Value = true;
                cfg.RomanceFreeLook.Value = true;
                cfg.SaveIfNeeded();
                fps.RefreshHideMode();
                menu.SetStatus("第一人称页已恢复默认值。");
            }
        }
    }
}




