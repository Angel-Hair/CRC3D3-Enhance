using UnityEngine;

namespace Crc3d3.Enhance
{
    /// <summary>
    /// 夜战第一人称的共用视角模型：基准位姿 + 相对 yaw/pitch 偏移。
    ///
    /// 默认 V 模式每帧用头骨/眼位更新基准位姿；B 固定机位只冻结基准位姿，
    /// 保留当前偏移，鼠标继续修改同一组偏移。两者共用同一套限位，但都不做回中
    /// （回中只属于城市自由视角）。
    /// </summary>
    internal sealed class RomanceViewRig
    {
        internal Vector3 BasePosition { get; private set; }
        internal Quaternion BaseRotation { get; private set; } = Quaternion.identity;
        internal bool HasBase { get; private set; }
        internal float YawOffset { get; private set; }
        internal float PitchOffset { get; private set; }

        internal Quaternion Rotation => BaseRotation * Quaternion.Euler(PitchOffset, YawOffset, 0f);

        internal void SetBase(Vector3 position, Quaternion rotation)
        {
            BasePosition = position;
            BaseRotation = rotation;
            HasBase = true;
        }

        internal void AddLook(float yawDelta, float pitchDelta)
        {
            if (!float.IsFinite(yawDelta) || !float.IsFinite(pitchDelta)) return;
            YawOffset += yawDelta;
            PitchOffset += pitchDelta;
        }

        internal void ClampOffsets(bool fullYaw, float yawLimit, float pitchUpLimit, float pitchDownLimit)
        {
            if (!fullYaw)
            {
                float limit = Mathf.Clamp(yawLimit, 0f, 180f);
                YawOffset = Mathf.Clamp(YawOffset, -limit, limit);
            }
            PitchOffset = Mathf.Clamp(PitchOffset,
                -Mathf.Clamp(pitchUpLimit, 0f, 85f),
                Mathf.Clamp(pitchDownLimit, 0f, 85f));
        }

        internal void Reset()
        {
            BasePosition = Vector3.zero;
            BaseRotation = Quaternion.identity;
            HasBase = false;
            YawOffset = 0f;
            PitchOffset = 0f;
        }
    }
}
