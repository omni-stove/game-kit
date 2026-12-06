using System;

namespace GameKit.Core
{
    // 既定の速さはキット自身のクリップでなく、人型のモーションキャプチャの歩き・走りのクリップから測った値にする。
    // キットのクリップはルートが動かず、どの速さにも合わせられるので、差し替えたクリップの側に合わせる。
    public sealed class StrideSpec
    {
        public const float DefaultWalkClipSpeed = 1.37f;
        public const float DefaultRunClipSpeed = 2.94f;
        public const float DefaultFastRunClipSpeed = 5.55f;

        // 待機のクリップは長く、歩きと混ぜると足が遅くなりすぎるので、低い速さで歩きへ移りきる。
        public const float DefaultWalkStartSpeed = 0.4f;
        public const float DefaultFastRunStartSpeed = 4f;

        // 超える速さでは、足がばたつくより滑るほうを選ぶ。
        public const float DefaultMinRate = 0.5f;
        public const float DefaultMaxRate = 1.5f;

        // 前後の境で向きが毎フレーム入れ替わらないよう、戻る角度を入る角度より小さくする。
        public const float DefaultBackwardDegrees = 100f;
        public const float DefaultForwardDegrees = 80f;

        public static StrideSpec Default { get; } = new StrideSpec();

        public StrideSpec(
            float walkClipSpeed = DefaultWalkClipSpeed,
            float runClipSpeed = DefaultRunClipSpeed,
            float fastRunClipSpeed = DefaultFastRunClipSpeed,
            float walkStartSpeed = DefaultWalkStartSpeed,
            float fastRunStartSpeed = DefaultFastRunStartSpeed,
            float minRate = DefaultMinRate,
            float maxRate = DefaultMaxRate,
            float backwardDegrees = DefaultBackwardDegrees,
            float forwardDegrees = DefaultForwardDegrees)
        {
            WalkClipSpeed = SpecGuard.PositiveFinite(walkClipSpeed, nameof(walkClipSpeed));
            RunClipSpeed = Above(runClipSpeed, WalkClipSpeed, nameof(runClipSpeed), nameof(walkClipSpeed));
            FastRunClipSpeed = Above(fastRunClipSpeed, RunClipSpeed, nameof(fastRunClipSpeed), nameof(runClipSpeed));
            WalkStartSpeed = SpecGuard.PositiveFinite(walkStartSpeed, nameof(walkStartSpeed));
            FastRunStartSpeed = Above(fastRunStartSpeed, RunClipSpeed, nameof(fastRunStartSpeed), nameof(runClipSpeed));
            MinRate = SpecGuard.PositiveFinite(minRate, nameof(minRate));
            MaxRate = SpecGuard.PositiveFinite(maxRate, nameof(maxRate));
            if (MaxRate < MinRate)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRate), maxRate, "maxRate must be at least minRate");
            }

            BackwardDegrees = HalfTurn(backwardDegrees, nameof(backwardDegrees));
            ForwardDegrees = HalfTurn(forwardDegrees, nameof(forwardDegrees));
            if (ForwardDegrees > BackwardDegrees)
            {
                throw new ArgumentOutOfRangeException(nameof(forwardDegrees), forwardDegrees, "forwardDegrees must be at most backwardDegrees");
            }
        }

        public float WalkClipSpeed { get; }

        public float RunClipSpeed { get; }

        public float FastRunClipSpeed { get; }

        public float WalkStartSpeed { get; }

        public float FastRunStartSpeed { get; }

        public float MinRate { get; }

        public float MaxRate { get; }

        public float BackwardDegrees { get; }

        public float ForwardDegrees { get; }

        private static float Above(float value, float floor, string paramName, string floorName)
        {
            if (!(value > floor) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite and greater than " + floorName);
            }

            return value;
        }

        private static float HalfTurn(float degrees, string paramName)
        {
            if (!(degrees >= 0f && degrees <= 180f))
            {
                throw new ArgumentOutOfRangeException(paramName, degrees, paramName + " must be between 0 and 180");
            }

            return degrees;
        }
    }
}
