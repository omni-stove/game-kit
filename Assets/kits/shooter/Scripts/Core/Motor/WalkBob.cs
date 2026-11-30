using System;

namespace Shooter.Core
{
    // 見た目の銃 (ViewmodelSway) と持った盾 (RiotShieldSway) が別々に式を持つと揺れがずれるので、ここ 1 か所に持つ。
    public sealed class WalkBob
    {
        // 指数で近づけるだけだと 0 に届かず「静止時は揺れ 0」にならないので、これより小さい差は詰め切る。
        public const float RestEpsilon = 1e-5f;

        private const float _twoPi = 2f * MathF.PI;

        public float Phase { get; private set; }

        public float Weight { get; private set; }

        public float Side => MathF.Sin(Phase);

        public float StepDip => (MathF.Cos(2f * Phase) - 1f) * 0.5f;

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
