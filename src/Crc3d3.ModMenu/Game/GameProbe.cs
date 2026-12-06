using System;
using System.Reflection;
using Scourt.Utility;
using CRC;
using CrcMove.Controller;
using CrcMove.PhotoMode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Crc3d3.ModMenu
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

        internal static bool HasCameraChase()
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

