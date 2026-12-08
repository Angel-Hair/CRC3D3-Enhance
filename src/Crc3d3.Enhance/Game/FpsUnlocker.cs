using UnityEngine;

namespace Crc3d3.Enhance
{
    internal static class FpsUnlocker
    {
        private static bool _applied;
        private static int _originalTarget = 60;
        private static int _originalVSync;
        private static int _lastMaxFps = -999;
        private static bool _lastEnabled;
        private static float _nextCheck;

        internal static void Initialize()
        {
            try
            {
                _originalTarget = Application.targetFrameRate;
                _originalVSync = QualitySettings.vSyncCount;
            }
            catch { }
        }

        internal static void ApplyFromConfig(ModConfig config)
        {
            if (config == null) return;
            if (!config.UnlockFps.Value)
            {
                Restore();
                return;
            }

            int maxFps = Mathf.Clamp(config.MaxFps.Value, 0, 360);
            if (_applied && _lastEnabled && _lastMaxFps == maxFps) return;

            _lastEnabled = true;
            _lastMaxFps = maxFps;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = maxFps > 0 ? maxFps : -1;
            _applied = true;
            Plugin.Log?.LogInfo("[FPS] unlock applied: target=" + Application.targetFrameRate + " vsync=" + QualitySettings.vSyncCount);
        }

        internal static void Tick(ModConfig config)
        {
            if (config == null) return;
            if (!config.UnlockFps.Value)
            {
                if (_applied) Restore();
                return;
            }

            if (Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + 1f;

            int maxFps = Mathf.Clamp(config.MaxFps.Value, 0, 360);
            int desired = maxFps > 0 ? maxFps : -1;
            if (QualitySettings.vSyncCount != 0 || Application.targetFrameRate != desired)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = desired;
            }
            _applied = true;
        }

        internal static void ReapplyFromGame()
        {
            Plugin instance = Plugin.Instance;
            if (instance == null) return;
            ApplyFromConfig(instance.ConfigModel);
        }

        internal static void Restore()
        {
            if (!_applied)
            {
                _lastEnabled = false;
                return;
            }
            _applied = false;
            _lastEnabled = false;
            int target = _originalTarget;
            int vSync = _originalVSync;
            try
            {
                ApplicationConfigManager manager = GameMain.ConfigManager;
                if (manager != null && manager.system != null)
                {
                    target = manager.system.targetFrameRate;
                    vSync = manager.system.vSyncMode;
                }
            }
            catch { }
            try
            {
                Application.targetFrameRate = target;
                QualitySettings.vSyncCount = vSync;
            }
            catch { }
            Plugin.Log?.LogInfo("[FPS] restored: target=" + target + " vsync=" + vSync);
        }
    }
}
