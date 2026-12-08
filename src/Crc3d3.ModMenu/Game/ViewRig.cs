using UnityEngine;

namespace Crc3d3.ModMenu
{
    /// <summary>
    /// 城市第一人称的视角模型：把"镜头朝向"和"身体朝向"拆成两个自由度。
    ///
    /// 普通模式：移动时身体跟随镜头；站定时身体冻结，镜头以 YawLimit 限位。
    /// 自由视角：鼠标只改镜头，A/D 只改身体；转身时镜头同增，偏角保持不变。
    /// 偏角 Offset = 镜头 − 身体，是回中唯一的目标量。
    /// </summary>
    internal sealed class ViewRig
    {
        private float _idle;

        /// <summary>身体朝向。决定移动方向，也是牵手/抱臂的基准。</summary>
        internal float BodyYaw { get; private set; }

        /// <summary>镜头朝向。</summary>
        internal float ViewYaw { get; private set; }

        /// <summary>俯仰，正数向下。</summary>
        internal float ViewPitch { get; private set; }

        /// <summary>自由视角开关（切换式）。</summary>
        internal bool FreeLook { get; private set; }

        internal float Offset => Mathf.DeltaAngle(BodyYaw, ViewYaw);

        internal float IdleTime => _idle;

        internal void Reset(float bodyYaw)
        {
            BodyYaw = Normalize(bodyYaw);
            ViewYaw = BodyYaw;
            ViewPitch = 0f;
            FreeLook = false;
            _idle = 0f;
        }

        /// <summary>
        /// 进出自由视角都把身体对齐到当前视线：画面不跳，退出后第一下的移动方向也不会突变。
        /// 第一人称下身体不可见，所以这次"瞬移"没有观感代价。
        /// </summary>
        internal void SetFreeLook(bool value)
        {
            if (value == FreeLook) return;
            BodyYaw = ViewYaw;
            FreeLook = value;
            _idle = 0f;
        }

        internal void AddLook(float yawDelta, float pitchDelta)
        {
            ViewYaw = Normalize(ViewYaw + yawDelta);
            ViewPitch = Mathf.Clamp(ViewPitch + pitchDelta, -85f, 85f);
            _idle = 0f;
        }

        /// <summary>转身：身体与镜头同增，偏角不变。</summary>
        internal void AddTurn(float degrees)
        {
            if (!float.IsFinite(degrees) || Mathf.Abs(degrees) < 0.0001f) return;
            BodyYaw = Normalize(BodyYaw + degrees);
            ViewYaw = Normalize(ViewYaw + degrees);
            _idle = 0f;
        }

        internal void FollowView()
        {
            BodyYaw = ViewYaw;
        }

        internal void SetBody(float yaw)
        {
            BodyYaw = Normalize(yaw);
        }

        internal void ClampOffset(float limit)
        {
            float delta = Offset;
            limit = Mathf.Clamp(limit, 0f, 180f);
            if (Mathf.Abs(delta) <= limit) return;
            ViewYaw = Normalize(BodyYaw + Mathf.Sign(delta) * limit);
        }

        internal void ClampPitch(float upLimit, float downLimit)
        {
            ViewPitch = Mathf.Clamp(ViewPitch, -Mathf.Clamp(upLimit, 0f, 85f), Mathf.Clamp(downLimit, 0f, 85f));
        }

        internal void ResetIdle()
        {
            _idle = 0f;
        }

        /// <summary>空闲计时只服务于回中，所以只在自由视角下累计。</summary>
        internal void TickIdle(float deltaTime)
        {
            if (!FreeLook)
            {
                _idle = 0f;
                return;
            }
            _idle += deltaTime;
        }

        /// <summary>把偏角按速度收回 0；返回是否仍在回中。</summary>
        internal bool StepRecenter(float deltaTime, float speed, bool withPitch)
        {
            float step = Mathf.Max(10f, speed) * deltaTime;
            ViewYaw = Mathf.MoveTowardsAngle(ViewYaw, BodyYaw, step);
            if (withPitch) ViewPitch = Mathf.MoveTowards(ViewPitch, 0f, step);

            bool done = Mathf.Abs(Offset) < 0.5f && (!withPitch || Mathf.Abs(ViewPitch) < 0.5f);
            if (!done) return true;

            ViewYaw = BodyYaw;
            if (withPitch) ViewPitch = 0f;
            return false;
        }

        internal static float Normalize(float angle)
        {
            angle %= 360f;
            if (angle < 0f) angle += 360f;
            return angle;
        }
    }
}
