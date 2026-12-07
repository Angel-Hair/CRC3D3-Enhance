using UnityEngine;

namespace Crc3d3.ModMenu
{
    internal sealed class SystemPage : ModPage
    {
        internal override string Title => "系统";

        internal override void Draw(PageBuilder page)
        {
            ModConfig config = page.Config;

            page.Card("常规")
                .Toggle("启用 MOD", "关闭后停止接管相机和帧率，菜单仍可打开。", config.Enabled, value =>
                {
                    if (!value) page.Menu.FirstPerson.StopExternally("MOD 已关闭。");
                })
                .Hint("菜单快捷键在“快捷键”页修改。");

            page.Card("帧率")
                .Toggle("解除帧率限制", "关闭垂直同步并写入 Application.targetFrameRate。", config.UnlockFps,
                    _ => FpsUnlocker.ApplyFromConfig(config))
                .IntSlider("最大帧率", "0 = 不限制。", 0, 360, config.MaxFps, "（不限）",
                    _ => FpsUnlocker.ApplyFromConfig(config))
                .Toggle("状态栏显示 FPS", "只影响本菜单状态栏。", config.ShowFps)
                .ReadOnly("当前 FPS", FpsMeter.Value.ToString())
                .ReadOnly("targetFrameRate", Application.targetFrameRate.ToString())
                .ReadOnly("vSyncCount", QualitySettings.vSyncCount.ToString())
                .Hint("解锁后 GPU 占用和发热会上升；游戏设置界面里的“垂直同步”显示可能仍是旧值，实际以运行时为准。");

            page.Card("界面")
                .Slider("界面缩放", "菜单整体缩放；松开鼠标后应用，避免拖动时窗口抖动。", 0.8f, 1.5f, config.UiScale,
                    "0.00", true)
                .Slider("字体缩放", "只调整字号；松开鼠标后应用。", 0.8f, 1.5f, config.FontScale, "0.00", true)
                .Hint("中文字体优先使用微软雅黑/Noto，找不到时回退到游戏内字体或 Arial。");

            page.Action("恢复系统页默认值", () =>
            {
                config.UnlockFps.Value = false;
                config.MaxFps.Value = 0;
                config.ShowFps.Value = true;
                config.UiScale.Value = 1.25f;
                config.FontScale.Value = 1.25f;
                config.SaveIfNeeded();
                FpsUnlocker.ApplyFromConfig(config);
                page.Menu.SetStatus("系统页已恢复默认值。");
            });
        }
    }
}
