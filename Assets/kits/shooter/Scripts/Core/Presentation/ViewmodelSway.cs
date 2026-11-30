using System;
using System.Numerics;

namespace Shooter.Core
{
    public sealed class ViewmodelSway
    {
        // 指数で近づけるだけだと 0 に届かず「静止時は揺れ 0」にならないので、これより小さい差は詰め切る。
        public const float RestEpsilon = WalkBob.RestEpsilon;

        private readonly WalkBob _bob = new WalkBob();
        private ViewmodelSwaySettings _settings;
        private float _lagYaw;
        private float _lagPitch;
        private float _kick;
        private float _ads;

        public ViewmodelSway(ViewmodelSwaySettings settings = null)
        {
            _settings = settings ?? ViewmodelSwaySettings.Default;
        }

        public ViewmodelSwaySettings Settings
        {
            get => _settings;
            set => _settings = value ?? throw new ArgumentNullException(nameof(value));
        }

        public float BobWeight => _bob.Weight;

        public float BobPhase => _bob.Phase;

        public float Kicks => _kick;

        public bool IsAtRest => _bob.Weight == 0f && _lagYaw == 0f && _lagPitch == 0f && _kick == 0f;

        public Vector3 Position => BobPosition + new Vector3(0f, 0f, -_settings.KickBackMeters * _kick * KickScale);

        public float PitchUpDegrees => (_lagPitch * SwayScale) + BobPitchUpDegrees + (_settings.KickPitchDegrees * _kick * KickScale);

        public float YawRightDegrees => (_lagYaw * SwayScale) + BobYawRightDegrees;

        public float RollLeftDegrees => BobRollLeftDegrees;

        public Vector3 BobPosition
        {
            get
            {
                var bob = _bob.Weight * SwayScale;
                return new Vector3(_bob.Side * _settings.BobHorizontalMeters * bob, _bob.StepDip * _settings.BobVerticalMeters * bob, 0f);
            }
        }

        public float BobPitchUpDegrees => _bob.StepDip * _settings.BobPitchDegrees * _bob.Weight * SwayScale;

        public float BobYawRightDegrees => _bob.Side * _settings.BobYawDegrees * _bob.Weight * SwayScale;

        // 振れた側へ傾けないと、銃が平行移動するだけで腕の振りにつられて見えない。
        public float BobRollLeftDegrees => -_bob.Side * _settings.BobRollDegrees * _bob.Weight * SwayScale;

        private float SwayScale => Lerp(1f, _settings.AdsSwayScale, _ads);

        private float KickScale => Lerp(1f, _settings.AdsKickScale, _ads);

        public void Tick(
            float deltaSeconds,
            float horizontalSpeed,
            float yawRightDegreesPerSecond,
            float pitchUpDegreesPerSecond,
            float adsProgress)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be a non-negative finite number");
            }

            if (!(horizontalSpeed >= 0f) || float.IsInfinity(horizontalSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(horizontalSpeed), horizontalSpeed, "horizontalSpeed must be a non-negative finite number");
            }

            RequireFinite(yawRightDegreesPerSecond, nameof(yawRightDegreesPerSecond));
            RequireFinite(pitchUpDegreesPerSecond, nameof(pitchUpDegreesPerSecond));
            RequireFinite(adsProgress, nameof(adsProgress));

            _ads = Math.Clamp(adsProgress, 0f, 1f);
            if (deltaSeconds == 0f)
            {
                return;
            }

            var s = _settings;
            _bob.Step(deltaSeconds, horizontalSpeed, s.BobCyclesPerMeter, s.BobReferenceSpeed, s.BobMaxScale, s.BobSharpness);

            var maxLag = s.MaxLookLagDegrees;
            var yawTarget = Math.Clamp(-yawRightDegreesPerSecond * s.LookLagSeconds, -maxLag, maxLag);
            var pitchTarget = Math.Clamp(-pitchUpDegreesPerSecond * s.LookLagSeconds, -maxLag, maxLag);
            _lagYaw = Approach(_lagYaw, yawTarget, s.LookLagSharpness, deltaSeconds);
            _lagPitch = Approach(_lagPitch, pitchTarget, s.LookLagSharpness, deltaSeconds);

            _kick = Approach(_kick, 0f, s.KickReturnPerSecond, deltaSeconds);
        }

        public void MatchBobPhase(float phase)
        {
            _bob.MatchPhase(phase);
        }

        public void Kick()
        {
            _kick = Math.Min(_settings.MaxKicks, _kick + 1f);
        }

        public void Reset()
        {
            _bob.Reset();
            _lagYaw = 0f;
            _lagPitch = 0f;
            _kick = 0f;
            _ads = 0f;
        }

        private static float Approach(float current, float target, float sharpness, float deltaSeconds)
        {
            var next = target + ((current - target) * MathF.Exp(-sharpness * deltaSeconds));
            return MathF.Abs(next - target) < RestEpsilon ? target : next;
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + ((b - a) * t);
        }

        private static void RequireFinite(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, $"{name} must be finite");
            }
        }
    }
}
