using System;
using GameKit.World;

namespace GameKit.Core
{
    public sealed class LookAngles
    {
        // 真上・真下を向いてジンバルが乱れないよう、既定では ±85° で止める。
        public const float DefaultMaxPitch = 85f;

        public float MaxPitch { get; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }

        public LookAngles(float maxPitch = DefaultMaxPitch)
        {
            MaxPitch = SpecGuard.PositiveAngle(maxPitch, nameof(maxPitch));
        }

        // pitch を (-180, 180] に直してからクランプするのは、Unity の eulerAngles の 0〜360 で渡されても上下を取り違えないため。
        public void Set(float yaw, float pitch)
        {
            Yaw = Angles.PositiveDegrees(SpecGuard.FiniteOrZero(yaw));
            Pitch = ClampPitch(Angles.WrapDegrees(SpecGuard.FiniteOrZero(pitch)));
        }

        // 有限でない入力 (NaN など) を無視するのは、一度入ると向きが壊れたまま戻らないため。
        public void Rotate(float yawDelta, float pitchUpDelta)
        {
            Yaw = Angles.PositiveDegrees(Yaw + SpecGuard.FiniteOrZero(yawDelta));
            Pitch = ClampPitch(Pitch - SpecGuard.FiniteOrZero(pitchUpDelta));
        }

        private float ClampPitch(float pitch)
        {
            return Math.Max(-MaxPitch, Math.Min(MaxPitch, pitch));
        }
    }
}
