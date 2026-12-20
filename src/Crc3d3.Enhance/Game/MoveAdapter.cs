using CrcMove.Controller;
using UnityEngine;

namespace Crc3d3.Enhance
{
    /// <summary>
    /// 第一人称的移动适配。
    ///
    /// 普通模式：位移沿镜头朝向，和原版第三人称的"相机相对移动"一致。
    /// 自由视角：位移只沿身体前后；A/D 改为转身，镜头不再决定前进方向。
    ///
    /// 自由视角下 A/D 单按不产生位移，但游戏的移动输入仍然非零，
    /// 所以会保留前进动画原地踏步——原版也没有转向动画，这里沿用同一套动作。
    /// </summary>
    internal sealed class MoveAdapter
    {
        private const float InputEpsilon = 0.01f;

        private readonly ModConfig _config;
        private readonly ViewRig _rig;

        internal MoveAdapter(ModConfig config, ViewRig rig)
        {
            _config = config;
            _rig = rig;
        }

        internal static Vector2 ReadInput(PlayerMoveController player)
        {
            try
            {
                return player != null && player.playerInput != null
                    ? player.playerInput.MoveInput
                    : Vector2.zero;
            }
            catch
            {
                return Vector2.zero;
            }
        }

        /// <summary>
        /// A/D 的转身量（度）。用移动输入的水平分量而不是直接读键，
        /// 这样剧情锁输入、菜单拦截输入时都会自动失效。
        /// </summary>
        internal float TurnDelta(Vector2 input, float deltaTime)
        {
            if (!_rig.FreeLook) return 0f;
            if (Mathf.Abs(input.x) <= InputEpsilon) return 0f;
            return Mathf.Clamp(input.x, -1f, 1f) * _config.TurnSpeed.Value * deltaTime;
        }

        /// <summary>普通模式：把游戏算好的位移方向换成镜头相对方向。</summary>
        internal Vector3 CameraRelativeVector(Vector3 original, Vector2 input, float viewYaw)
        {
            float speed = original.magnitude;
            if (speed < 0.001f) return original;

            Vector3 direction = Quaternion.Euler(0f, viewYaw, 0f) * new Vector3(input.x, 0f, input.y);
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return original;
            return direction.normalized * speed;
        }

        /// <summary>
        /// 自由视角：W 沿身体前方、S 沿身体后方；S 按 BackwardSpeedScale 降速。
        /// 游戏动画只有前进一套，后退仍沿用前进动画。
        /// </summary>
        internal Vector3 BodyRelativeVector(Vector3 original, Vector2 input, float bodyYaw)
        {
            float magnitude = Mathf.Min(1f, Mathf.Abs(input.y));
            if (magnitude <= InputEpsilon) return Vector3.zero;

            float speed = original.magnitude;
            if (speed < 0.001f) return Vector3.zero;
            if (input.y < 0f) speed *= Mathf.Clamp(_config.BackwardSpeedScale.Value, 0.1f, 1f);

            Vector3 forward = Quaternion.Euler(0f, bodyYaw, 0f) * Vector3.forward;
            if (input.y < 0f) forward = -forward;
            return forward * (speed * magnitude);
        }

        internal static void WriteBody(Maid maid, float bodyYaw)
        {
            if (maid == null) return;
            Quaternion target = Quaternion.Euler(0f, bodyYaw, 0f);
            if (Quaternion.Angle(maid.transform.rotation, target) < 0.05f) return;
            maid.transform.rotation = target;
        }
    }
}
