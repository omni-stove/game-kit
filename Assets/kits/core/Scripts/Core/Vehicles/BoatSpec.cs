using System;
using System.Numerics;

namespace GameKit.Core
{
    // 船体を底の四隅の点で表す。点ごとの深さから浮力を出せば、傾いた側が深く沈んで押し戻す力が形を描かずに出るため。
    public sealed class BoatSpec
    {
        public const float DefaultMass = 800f;
        public const float DefaultLength = 4f;
        public const float DefaultWidth = 2f;
        public const float DefaultHullBottom = -0.5f;
        public const float DefaultHullHeight = 1f;
        public const float DefaultDraft = 0.3f;
        public const float DefaultHeaveDamping = 4f;
        public const float DefaultForwardDrag = 0.3f;
        public const float DefaultSideDrag = 3f;
        public const float DefaultThrust = 6f;
        public const float DefaultMaxForwardSpeed = 14f;
        public const float DefaultMaxReverseSpeed = 4f;
        public const float DefaultTurnRate = 50f;
        public const float DefaultTurnSpeed = 3f;
        public const float DefaultTurnResponsiveness = 2f;

        // これより遅ければ、後ろへのスロットルで舵を後退向きに切り替える。止まり切るまで待つと、ほぼ止まった船が後ろへ曲がり出せないため。
        public const float DefaultDirectionChangeSpeed = 0.5f;

        public const int HullPointCount = 4;

        public BoatSpec(
            float mass = DefaultMass,
            float length = DefaultLength,
            float width = DefaultWidth,
            float hullBottom = DefaultHullBottom,
            float hullHeight = DefaultHullHeight,
            float draft = DefaultDraft,
            float heaveDamping = DefaultHeaveDamping,
            float forwardDrag = DefaultForwardDrag,
            float sideDrag = DefaultSideDrag,
            float thrust = DefaultThrust,
            float maxForwardSpeed = DefaultMaxForwardSpeed,
            float maxReverseSpeed = DefaultMaxReverseSpeed,
            float turnRate = DefaultTurnRate,
            float turnSpeed = DefaultTurnSpeed,
            float turnResponsiveness = DefaultTurnResponsiveness,
            float directionChangeSpeed = DefaultDirectionChangeSpeed)
        {
            SpecGuard.PositiveFinite(mass, nameof(mass));
            SpecGuard.PositiveFinite(length, nameof(length));
            SpecGuard.PositiveFinite(width, nameof(width));
            if (float.IsNaN(hullBottom) || float.IsInfinity(hullBottom))
            {
                throw new ArgumentOutOfRangeException(nameof(hullBottom), hullBottom, "hullBottom must be finite");
            }

            SpecGuard.PositiveFinite(hullHeight, nameof(hullHeight));
            SpecGuard.PositiveFinite(draft, nameof(draft));
            // 喫水が船体より深いと、沈み切っても重さを支えられず、浮かずに沈み続けるため。
            if (draft > hullHeight)
            {
                throw new ArgumentOutOfRangeException(nameof(draft), draft, $"draft must not exceed hullHeight {hullHeight}");
            }

            SpecGuard.NonNegativeFinite(heaveDamping, nameof(heaveDamping));
            SpecGuard.NonNegativeFinite(forwardDrag, nameof(forwardDrag));
            SpecGuard.NonNegativeFinite(sideDrag, nameof(sideDrag));
            SpecGuard.NonNegativeFinite(thrust, nameof(thrust));
            SpecGuard.NonNegativeFinite(maxForwardSpeed, nameof(maxForwardSpeed));
            SpecGuard.NonNegativeFinite(maxReverseSpeed, nameof(maxReverseSpeed));
            SpecGuard.NonNegativeFinite(turnRate, nameof(turnRate));
            SpecGuard.PositiveFinite(turnSpeed, nameof(turnSpeed));
            SpecGuard.NonNegativeFinite(turnResponsiveness, nameof(turnResponsiveness));
            SpecGuard.NonNegativeFinite(directionChangeSpeed, nameof(directionChangeSpeed));

            Mass = mass;
            Length = length;
            Width = width;
            HullBottom = hullBottom;
            HullHeight = hullHeight;
            Draft = draft;
            HeaveDamping = heaveDamping;
            ForwardDrag = forwardDrag;
            SideDrag = sideDrag;
            Thrust = thrust;
            MaxForwardSpeed = maxForwardSpeed;
            MaxReverseSpeed = maxReverseSpeed;
            TurnRate = turnRate;
            TurnSpeed = turnSpeed;
            TurnResponsiveness = turnResponsiveness;
            DirectionChangeSpeed = directionChangeSpeed;
        }

        public static BoatSpec Default => new BoatSpec();

        public float Mass { get; }

        public float Length { get; }

        public float Width { get; }

        public float HullBottom { get; }

        public float HullHeight { get; }

        public float Draft { get; }

        public float HeaveDamping { get; }

        public float ForwardDrag { get; }

        public float SideDrag { get; }

        public float Thrust { get; }

        public float MaxForwardSpeed { get; }

        public float MaxReverseSpeed { get; }

        public float TurnRate { get; }

        public float TurnSpeed { get; }

        public float TurnResponsiveness { get; }

        public float DirectionChangeSpeed { get; }

        public Vector3 Propeller => new Vector3(0f, HullBottom, -Length / 2f);

        public Vector3 HullPoint(int index)
        {
            var halfWidth = Width / 2f;
            var halfLength = Length / 2f;
            switch (index)
            {
                case 0: return new Vector3(-halfWidth, HullBottom, halfLength);
                case 1: return new Vector3(halfWidth, HullBottom, halfLength);
                case 2: return new Vector3(-halfWidth, HullBottom, -halfLength);
                case 3: return new Vector3(halfWidth, HullBottom, -halfLength);
                default: throw new ArgumentOutOfRangeException(nameof(index), index, $"index must be between 0 and {HullPointCount - 1}");
            }
        }
    }
}
