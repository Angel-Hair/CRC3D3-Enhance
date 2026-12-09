using UnityEngine;

namespace Crc3d3.Enhance
{
    /// <summary>
    /// 强制呼出 / 收回鼠标：按一次解锁并显示光标，再按一次锁回去。
    /// 用于游戏进行中临时用鼠标，不打开任何菜单；期间游戏镜头的手动旋转会被屏蔽。
    /// </summary>
    internal static class CursorForce
    {
        private static bool _active;

        internal static bool Active => _active;

        internal static void Tick(ModConfig config)
        {
            try
            {
                if (config == null || !config.Enabled.Value)
                {
                    if (_active) Stop();
                    return;
                }
                if (!GameProbe.IsReady) return;

                if (!SettingsMenu.IsOpen && GameProbe.IsGameFocused && config.CursorHotkey.IsDown())
                {
                    if (_active) Stop();
                    else Start();
                }
                // 每帧重放，防止游戏自己（关菜单、恢复移动）把光标锁回去。
                if (_active) Apply();
            }
            catch { }
        }

        internal static void Restore()
        {
            if (_active) Stop();
        }

        private static void Start()
        {
            _active = true;
            Apply();
            Plugin.Log?.LogInfo("[Cursor] forced visible");
        }

        private static void Apply()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private static void Stop()
        {
            _active = false;
            // 在场地或第一人称会话里就锁回去，菜单/ADV/拍照这类场景交还可见光标。
            if (GameProbe.IsFieldOperationEnabled || FirstPersonController.IsActive)
            {
                Cursor.lockState = CursorLockMode.Locked;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            Plugin.Log?.LogInfo("[Cursor] restored");
        }
    }
}
