using System;
using System.Numerics;

namespace Shooter.Core
{
    // オフラインの HeldRiotShield とサーバーの ServerHitboxes が別々に板を置くと当たりがずれるので、揺れの進め方と板の置き方をここ 1 か所に持つ。
    public sealed class RiotShieldSway
    {
        public const float MaxSpeed = 30f;

        private const float _degreesToRadians = MathF.PI / 180f;

        private readonly WalkBob _bob = new WalkBob();
        private Vector3? _lastPosition;

        public RiotShieldSway(RiotShieldSwaySpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public RiotShieldSwaySpec Spec { get; }

        public float Phase => _bob.Phase;

        public float Weight => _bob.Weight;

        public Vector3 Offset => new Vector3(
            _bob.Side * Spec.HorizontalMeters * _bob.Weight,
            _bob.StepDip * Spec.VerticalMeters * _bob.Weight,
            0f);

        public float PitchUpDegrees => _bob.StepDip * Spec.PitchDegrees * _bob.Weight;

        public float YawRightDegrees => _bob.Side * Spec.YawDegrees * _bob.Weight;

        public float RollLeftDegrees => -_bob.Side * Spec.RollDegrees * _bob.Weight;

        public Quaternion Rotation => Quaternion.CreateFromYawPitchRoll(
            YawRightDegrees * _degreesToRadians, -PitchUpDegrees * _degreesToRadians, RollLeftDegrees * _degreesToRadians);

        public float SprintLift => Spec.SprintLift * 0.5f * (1f + _bob.Side) * Math.Min(1f, _bob.Weight);

        public void Step(float deltaSeconds, float horizontalSpeed)
        {
            _bob.Step(deltaSeconds, horizontalSpeed, Spec.CyclesPerMeter, Spec.ReferenceSpeed, Spec.MaxScale, Spec.Sharpness);
        }

        // 入力の速さでなく位置の差から速さを出すのは、持ち主が何で動くか (入力・経路・押し出し) によらず同じに揺らすため。
        public void StepTo(float deltaSeconds, Vector3 holderPosition)
        {
            Step(deltaSeconds, SpeedTo(deltaSeconds, holderPosition));
        }

        public void ForgetPosition()
        {
            _lastPosition = null;
        }

        public static Vector3 PlateCenter(Vector3 holderPosition, float yaw, Vector3 swayOffset)
        {
            var local = new Vector3(0f, 0f, RiotShieldSpec.HeldForward) + swayOffset;
            return holderPosition + Vector3.Transform(local, YawRotation(yaw));
        }

        public static Quaternion PlateRotation(float yaw, Quaternion swayRotation)
        {
            return Quaternion.Normalize(YawRotation(yaw) * swayRotation);
        }

        private static Quaternion YawRotation(float yaw)
        {
            return Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
        }

        private float SpeedTo(float deltaSeconds, Vector3 position)
        {
            var last = _lastPosition;
            _lastPosition = position;
            if (!last.HasValue || !(deltaSeconds > 0f))
            {
                return 0f;
            }

            var dx = position.X - last.Value.X;
            var dz = position.Z - last.Value.Z;
            var speed = MathF.Sqrt((dx * dx) + (dz * dz)) / deltaSeconds;
            return speed > MaxSpeed || float.IsNaN(speed) ? 0f : speed;
        }
    }
}
