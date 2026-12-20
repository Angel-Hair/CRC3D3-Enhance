using CrcMove.Controller;
using UnityEngine;

namespace Crc3d3.Enhance
{
    /// <summary>
    /// 主相机 FOV 的唯一写入点。
    ///
    /// 游戏只有一个 Game.cameraFOV（35–65），第三人称与原生第一人称共用。这里把它当作
    /// 基线：第三人称和插件第一人称各自用一个相对基线的偏移（0 = 不偏移）。偏移为 0
    /// 的第三人称完全不写相机；第一人称会话期间始终写入「基线 + 第一人称偏移」，因为
    /// 进入第一人称时相机上可能残留第三人称的偏移值。
    ///
    /// 只接管 MOD 自己的范围：城市自由活动第三人称，以及 MOD 第一人称（城市 / 夜战）。
    /// ADV、拍照、小游戏、电梯、原生 FPS 都交给游戏自己。
    /// </summary>
    internal sealed class FovController
    {
        internal const int MinOffset = -60;
        internal const int MaxOffset = 60;
        internal const float MinFov = 20f;
        internal const float MaxFov = 120f;

        private readonly ModConfig _config;
        private bool _hasBase;
        private float _baseFov;
        private bool _owns;
        private float _ownedValue;

        internal FovController(ModConfig config)
        {
            _config = config;
        }

        /// <summary>读取游戏基线的 FOV（cameraFOV）；游戏未就绪时退回上次读到的值。</summary>
        internal bool TryGetBaseFov(out float fov)
        {
            if (GameProbe.TryGetGameFov(out fov))
            {
                _baseFov = fov;
                _hasBase = true;
                return true;
            }
            if (_hasBase)
            {
                fov = _baseFov;
                return true;
            }
            fov = 0f;
            return false;
        }

        internal float EffectiveTpsFov
        {
            get
            {
                return TryGetBaseFov(out float fov)
                    ? Mathf.Clamp(fov + _config.TpsFovOffset.Value, MinFov, MaxFov)
                    : 0f;
            }
        }

        internal float EffectiveFpFov
        {
            get
            {
                return TryGetBaseFov(out float fov)
                    ? Mathf.Clamp(fov + _config.FpFovOffset.Value, MinFov, MaxFov)
                    : 0f;
            }
        }

        /// <summary>每帧在相机位姿写入之后调用。</summary>
        internal void Tick(bool firstPersonActive)
        {
            CameraMain main = GameProbe.MainCamera;
            Camera lens = main != null ? main.camera : null;
            if (lens == null) return;

            float gameFov;
            if (!TryGetBaseFov(out gameFov)) gameFov = lens.fieldOfView;

            float? target = null;
            if (firstPersonActive)
            {
                target = Mathf.Clamp(gameFov + _config.FpFovOffset.Value, MinFov, MaxFov);
            }
            else if (IsTpsScope(main) && _config.TpsFovOffset.Value != 0)
            {
                target = Mathf.Clamp(gameFov + _config.TpsFovOffset.Value, MinFov, MaxFov);
            }

            if (target.HasValue)
            {
                if (Mathf.Abs(lens.fieldOfView - target.Value) > 0.001f)
                    lens.fieldOfView = target.Value;
                _owns = true;
                _ownedValue = target.Value;
                return;
            }

            if (!_owns) return;
            float current = lens.fieldOfView;
            _owns = false;
            // 只有相机仍是自己写入的值时才恢复基线，避免踩掉游戏/剧情刚设置的 FOV。
            if (Mathf.Abs(current - _ownedValue) <= 0.001f && Mathf.Abs(current - gameFov) > 0.001f)
            {
                try { lens.fieldOfView = gameFov; } catch { }
            }
        }

        /// <summary>插件卸载时把仍属于自己的 FOV 恢复成游戏基线。</summary>
        internal void Restore()
        {
            if (!_owns) return;
            _owns = false;
            try
            {
                CameraMain main = GameProbe.MainCamera;
                Camera lens = main != null ? main.camera : null;
                if (lens == null) return;
                if (Mathf.Abs(lens.fieldOfView - _ownedValue) > 0.001f) return;
                if (!TryGetBaseFov(out float gameFov)) return;
                lens.fieldOfView = gameFov;
            }
            catch { }
        }

        private static bool IsTpsScope(CameraMain main)
        {
            if (main == null || main.cameraType != CameraMain.CameraType.Target) return false;
            if (!GameProbe.IsFieldOperationEnabled) return false;
            if (GameProbe.IsPhotoModeActive || GameProbe.IsNativeFpsActive) return false;
            PlayerMoveController player = GameProbe.Player;
            if (player == null) return false;
            PlayerMoveController.CameraMode mode = player.GetCurrentCameraMode();
            return mode == PlayerMoveController.CameraMode.TPS_Head ||
                   mode == PlayerMoveController.CameraMode.TPS_Shoulder ||
                   mode == PlayerMoveController.CameraMode.TPS_HoldingHand;
        }
    }
}
