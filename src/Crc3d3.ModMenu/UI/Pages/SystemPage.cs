using UnityEngine;

namespace Crc3d3.ModMenu
{
    internal sealed class SystemPage : ModPage
    {
        private float _uiDraft = -1f;
        private float _fontDraft = -1f;
        private bool _scalingHeld;

        internal override string Title => "系统";

        internal override void Draw(ModMenu menu)
        {
            ModConfig cfg = menu.Config;

            ModWidgets.BeginCard(menu);
            ModWidgets.Section(menu, "常规");
            bool enabled = ModWidgets.ToggleRow(menu, "启用 MOD", "关闭后停止接管相机和帧率。", cfg.Enabled.Value);
            if (enabled != cfg.Enabled.Value)
            {
                cfg.Enabled.Value = enabled;
                cfg.SaveIfNeeded();
                if (!enabled) menu.FirstPerson.StopExternally("MOD 已关闭。");
            }
            ModWidgets.Hint(menu, "菜单快捷键在“快捷键”页修改。");
            ModWidgets.EndCard();

            ModWidgets.BeginCard(menu);
            ModWidgets.Section(menu, "帧率");
            bool unlock = ModWidgets.ToggleRow(menu, "解除帧率限制",
                "关闭垂直同步并写入 Application.targetFrameRate。", cfg.UnlockFps.Value);
            if (unlock != cfg.UnlockFps.Value)
            {
                cfg.UnlockFps.Value = unlock;
                cfg.SaveIfNeeded();
                FpsUnlocker.ApplyFromConfig(cfg);
                menu.SetStatus(unlock ? "已尝试解除帧率限制。" : "已恢复游戏帧率设置。");
            }

            int maxFps = ModWidgets.IntSliderRow(menu, "最大帧率", "0 = 不限制。", 0, 360, cfg.MaxFps.Value,
                cfg.MaxFps.Value == 0 ? "（不限）" : string.Empty);
            if (maxFps != cfg.MaxFps.Value)
            {
                cfg.MaxFps.Value = maxFps;
                FpsUnlocker.ApplyFromConfig(cfg);
            }

            bool showFps = ModWidgets.ToggleRow(menu, "状态栏显示 FPS", "只影响本 MOD 菜单状态栏。", cfg.ShowFps.Value);
            if (showFps != cfg.ShowFps.Value) cfg.ShowFps.Value = showFps;

            ModWidgets.LabelRow(menu, "当前 FPS", FpsMeter.Value.ToString());
            ModWidgets.LabelRow(menu, "当前 targetFrameRate", Application.targetFrameRate.ToString());
            ModWidgets.LabelRow(menu, "当前 vSyncCount", QualitySettings.vSyncCount.ToString());
            ModWidgets.Hint(menu, "解锁后 GPU 占用和发热会上升；游戏设置界面里的“垂直同步”显示可能仍是旧值，实际以运行时为准。");
            ModWidgets.EndCard();

            ModWidgets.BeginCard(menu);
            ModWidgets.Section(menu, "界面");
            if (!_scalingHeld)
            {
                _uiDraft = cfg.UiScale.Value;
                _fontDraft = cfg.FontScale.Value;
            }
            _uiDraft = ModWidgets.SliderRow(menu, "界面缩放", "菜单整体缩放；松开鼠标后应用，避免拖动时窗口抖动。",
                0.8f, 1.5f, _uiDraft, "0.00");
            _fontDraft = ModWidgets.SliderRow(menu, "字体缩放", "只调整字号；松开鼠标后应用。",
                0.8f, 1.5f, _fontDraft, "0.00");
            if (Input.GetMouseButton(0))
            {
                _scalingHeld = true;
            }
            else
            {
                _scalingHeld = false;
                if (!Mathf.Approximately(_uiDraft, cfg.UiScale.Value)) cfg.UiScale.Value = _uiDraft;
                if (!Mathf.Approximately(_fontDraft, cfg.FontScale.Value)) cfg.FontScale.Value = _fontDraft;
            }
            ModWidgets.Hint(menu, "中文字体优先使用微软雅黑/Noto，找不到时回退到游戏内字体或 Arial。");
            ModWidgets.EndCard();

            if (GUILayout.Button("恢复系统页默认值", menu.Style.Button, GUILayout.Height(menu.Style.ControlHeight(28f))))
            {
                cfg.UnlockFps.Value = false;
                cfg.MaxFps.Value = 0;
                cfg.ShowFps.Value = true;
                cfg.UiScale.Value = 1.25f;
                cfg.FontScale.Value = 1.25f;
                cfg.SaveIfNeeded();
                FpsUnlocker.ApplyFromConfig(cfg);
                menu.SetStatus("系统页已恢复默认值。");
            }
        }
    }
}
