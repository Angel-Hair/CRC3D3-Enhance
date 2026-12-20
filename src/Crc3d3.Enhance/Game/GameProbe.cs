using System;
using System.Reflection;
using Scourt.Utility;
using CRC;
using CrcMove.Controller;
using CrcMove.PhotoMode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Crc3d3.Enhance
{
    internal static class GameProbe
    {
        private static readonly FieldInfo CameraTween = typeof(CameraMain).GetField("tweenSequence",
            BindingFlags.Instance | BindingFlags.NonPublic);

        internal static bool IsReady
        {
            get
            {
                try { return GameMain.Instance != null && GameMain.isSetupCompleted; }
                catch { return false; }
            }
        }

        internal static GameManager Manager
        {
            get
            {
                try { return GameMain.GameManager; }
                catch { return null; }
            }
        }

        internal static CameraMain MainCamera
        {
            get
            {
                try { return GameMain.MainCamera; }
                catch { return null; }
            }
        }

        internal static PlayerMoveController Player
        {
            get
            {
                try { return PlayerMoveController.Instance; }
                catch { return null; }
            }
        }

        internal static bool IsAdvMode
        {
            get
            {
                try { return Manager != null && Manager.isADVMode; }
                catch { return false; }
            }
        }

        internal static bool IsFieldOperationEnabled
        {
            get
            {
                try { return Manager != null && Manager.IsFieldOperationEnabled; }
                catch { return false; }
            }
        }

        internal static bool HasCameraTween(CameraMain camera)
        {
            try { return CameraTween != null && camera != null && CameraTween.GetValue(camera) != null; }
            catch { return true; }
        }

        internal static bool IsNativeFpsActive
        {
            get
            {
                try { return CrcMove.FPSCamera.Instance != null || global::FPSCamera.Instance != null; }
                catch { return true; }
            }
        }

        internal static bool IsPhotoModeActive
        {
            get
            {
                try
                {
                    PhotoModeManager photo = PhotoModeManager.Instance;
                    return photo != null && photo.isActiveAndEnabled && photo.IsPhotoModeSetting;
                }
                catch { return true; }
            }
        }

        /// <summary>游戏设置里的基线 FOV（Game.cameraFOV，35–65）。</summary>
        internal static bool TryGetGameFov(out float fov)
        {
            fov = 0f;
            try
            {
                ApplicationConfigManager manager = GameMain.ConfigManager;
                if (manager == null || manager.game == null) return false;
                float value = manager.game.cameraFOV;
                if (!float.IsFinite(value) || value <= 0f) return false;
                fov = value;
                return true;
            }
            catch { return false; }
        }

        private const float ChaseCheckInterval = 0.2f;
        private static float _chaseNextCheck;
        private static float _chaseLogAt;
        private static int _chaseScanCount;
        private static bool _chaseActive;

        internal static bool DebugEnabled;

        internal static bool HasCameraChase(bool force)
        {
            float now = Time.unscaledTime;
            if (!force && now < _chaseNextCheck) return _chaseActive;
            _chaseNextCheck = now + ChaseCheckInterval;
            _chaseActive = ScanCameraChase();
            if (DebugEnabled) CountChaseScan(now);
            return _chaseActive;
        }

        private static bool ScanCameraChase()
        {
            try
            {
                CameraChase[] chases = UnityEngine.Object.FindObjectsOfType<CameraChase>();
                foreach (CameraChase chase in chases)
                    if (chase != null && chase.isActiveAndEnabled) return true;
            }
            catch { }
            return false;
        }

        private static void CountChaseScan(float now)
        {
            if (_chaseLogAt <= 0f)
            {
                _chaseLogAt = now + 1f;
                return;
            }
            _chaseScanCount++;
            if (now < _chaseLogAt) return;
            Plugin.Log?.LogInfo("[Probe] camera chase scans last second: " + _chaseScanCount);
            _chaseScanCount = 0;
            _chaseLogAt = now + 1f;
        }

        internal static bool IsPointerOverUi()
        {
            try
            {
                if (EventSystem.current == null) return false;
                return !InputUtility.IsPassThroughHit(PointerEventData.InputButton.Left, Input.mousePosition);
            }
            catch { return false; }
        }

        internal static bool IsGameFocused
        {
            get
            {
                try { return Application.isFocused; }
                catch { return false; }
            }
        }

        internal static int SceneHandle
        {
            get
            {
                try { return SceneManager.GetActiveScene().handle; }
                catch { return 0; }
            }
        }

        internal static Maid ActivePlayerActor()
        {
            try
            {
                CharacterManager manager = GameMain.CharacterManager;
                if (manager != null && manager.manSlot != null)
                {
                    Maid actor = manager.manSlot.FindActiveChara(0);
                    if (actor != null) return actor;
                }
                return GameMain.GameManager?.castManager?.currentPlayer;
            }
            catch { return null; }
        }

        internal static bool CameraUsable(CameraMain camera)
        {
            if (camera == null || !camera.isActiveAndEnabled) return false;
            if (camera.isHide || camera.isFadeNow) return false;
            Camera lens = camera.camera;
            if (lens == null || !lens.isActiveAndEnabled || lens.orthographic) return false;
            return true;
        }

        internal static string ShortError(Exception exception)
        {
            if (exception == null) return string.Empty;
            return exception.GetType().Name + ": " + exception.Message;
        }
    }
}

