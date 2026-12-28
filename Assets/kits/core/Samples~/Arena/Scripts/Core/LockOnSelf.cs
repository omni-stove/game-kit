using System;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace GameKit.Samples.Arena.Core
{
    public readonly struct LockOnSelf
    {
        public LockOnSelf(
            int id,
            Vector3 position,
            Vector3 aimPoint,
            BodyCapsule body,
            bool isGrounded,
            int jumpsLeft,
            int airDashesLeft,
            bool isAirDashing,
            bool isInLandingLag,
            bool isDowned,
            int? targetId)
        {
            if (!WorldGeometry.IsFinite(position))
            {
                throw new ArgumentOutOfRangeException(nameof(position), position, "position must be finite");
            }

            // 銃口の高さを足元から測るので、狙う点が足元より下だと届く距離を出せない。
            if (!WorldGeometry.IsFinite(aimPoint) || aimPoint.Y < position.Y)
            {
                throw new ArgumentOutOfRangeException(nameof(aimPoint), aimPoint, "aimPoint must be finite and not below position");
            }

            Id = id;
            Position = position;
            AimPoint = aimPoint;
            Body = body;
            IsGrounded = isGrounded;
            JumpsLeft = SpecGuard.NonNegative(jumpsLeft, nameof(jumpsLeft));
            AirDashesLeft = SpecGuard.NonNegative(airDashesLeft, nameof(airDashesLeft));
            IsAirDashing = isAirDashing;
            IsInLandingLag = isInLandingLag;
            IsDowned = isDowned;
            TargetId = targetId;
        }

        public int Id { get; }

        public Vector3 Position { get; }

        public Vector3 AimPoint { get; }

        public BodyCapsule Body { get; }

        public bool IsGrounded { get; }

        public int JumpsLeft { get; }

        public int AirDashesLeft { get; }

        public bool IsAirDashing { get; }

        public bool IsInLandingLag { get; }

        public bool IsDowned { get; }

        // ロックし終えた相手だけを入れる。狙い始めただけの相手を入れると、機体の向きへ外れた弾を撃ってしまう。
        public int? TargetId { get; }

        public float MuzzleHeight => AimPoint.Y - Position.Y;
    }
}
