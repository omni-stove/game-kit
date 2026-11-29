using System;

namespace Shooter.Core
{
    /// <summary>
    /// 歩いたときの左右の揺れの位相と幅。左右の 1 往復が 2 歩で、位相 0 から右へ振れ始める。
    /// 見た目の銃 (ViewmodelSway) と持った盾 (RiotShieldSway) が同じ式で揺れるよう、ここ 1 か所に持つ。
    /// </summary>
    public sealed class WalkBob
    {
        // 指数で近づけるだけだと 0 に届かず「静止時は揺れ 0」にならないので、これより小さい差は詰め切る。
        public const float RestEpsilon = 1e-5f;

        private const float _twoPi = 2f * MathF.PI;

        /// <summary>位相 (ラジアン、0 から 2π)。</summary>
        public float Phase { get; private set; }

        /// <summary>揺れの幅の倍率。基準の速さで 1、止まると 0。</summary>
        public float Weight { get; private set; }

        /// <summary>左右の振れ (-1 から 1)。右が +。</summary>
        public float Side => MathF.Sin(Phase);

        /// <summary>一歩ごとの沈み (-1 から 0)。左右の倍の速さで、足が着くたびに沈む。位相 0 で 0 から始め、沈む向きだけに振る。</summary>
        public float StepDip => (MathF.Cos(2f * Phase) - 1f) * 0.5f;

        /// <summary>
        /// 水平の速さ <paramref name="horizontalSpeed"/> (m/s) で <paramref name="deltaSeconds"/> 秒進める。幅は速さを <paramref name="referenceSpeed"/> で割った値へ
        /// <paramref name="sharpness"/> の鋭さで寄せ、<paramref name="maxScale"/> で抑える。位相は 1 m ごとに <paramref name="cyclesPerMeter"/> 往復ぶん進む。
        /// </summary>
        public void Step(float deltaSeconds, float horizontalSpeed, float cyclesPerMeter, float referenceSpeed, float maxScale, float sharpness)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be a non-negative finite number");
            }

            if (!(horizontalSpeed >= 0f) || float.IsInfinity(horizontalSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(horizontalSpeed), horizontalSpeed, "horizontalSpeed must be a non-negative finite number");
            }

            if (deltaSeconds == 0f)
            {
                return;
            }

            Weight = Approach(Weight, Math.Min(maxScale, horizontalSpeed / referenceSpeed), sharpness, deltaSeconds);
            Phase = (Phase + (_twoPi * cyclesPerMeter * horizontalSpeed * deltaSeconds)) % _twoPi;
        }

        /// <summary>位相を <paramref name="phase"/> (ラジアン) に合わせる。幅はそのまま。</summary>
        public void MatchPhase(float phase)
        {
            if (float.IsNaN(phase) || float.IsInfinity(phase))
            {
                throw new ArgumentOutOfRangeException(nameof(phase), phase, "phase must be finite");
            }

            Phase = ((phase % _twoPi) + _twoPi) % _twoPi;
        }

        public void Reset()
        {
            Phase = 0f;
            Weight = 0f;
        }

        private static float Approach(float current, float target, float sharpness, float deltaSeconds)
        {
            var next = target + ((current - target) * MathF.Exp(-sharpness * deltaSeconds));
            return MathF.Abs(next - target) < RestEpsilon ? target : next;
        }
    }
}
