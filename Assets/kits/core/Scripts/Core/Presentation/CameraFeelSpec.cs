using System;

namespace GameKit.Core
{
    public sealed class CameraFeelSpec
    {
        // 歩き (約 4 m/s) では FOV を変えず、ダッシュから先で広げる。
        public const float DefaultFovMinSpeed = 4f;
        public const float DefaultFovMaxSpeed = 12f;
        public const float DefaultMaxFovBoost = 8f;
        public const float DefaultFovHalfLife = 0.2f;

        public const float DefaultMaxRoll = 3f;
        public const float DefaultRollLateralSpeed = 6f;
        public const float DefaultRollTurnRate = 180f;
        public const float DefaultRollHalfLife = 0.1f;

        public const float DefaultMaxPunch = 6f;
        public const float DefaultPunchFrequency = 6f;

        // 1 より小さくして 1 回だけ少し行き過ぎてから戻し、当たった手応えを残す。
        public const float DefaultPunchDamping = 0.45f;

        public const float DefaultBobVertical = 0.035f;
        public const float DefaultBobLateral = 0.02f;
        public const float DefaultBobFullSpeed = 4f;
        public const float DefaultBobHalfLife = 0.1f;

        public static CameraFeelSpec Default { get; } = new CameraFeelSpec();

        public CameraFeelSpec(
            float fovMinSpeed = DefaultFovMinSpeed,
            float fovMaxSpeed = DefaultFovMaxSpeed,
            float maxFovBoost = DefaultMaxFovBoost,
            float fovHalfLife = DefaultFovHalfLife,
            float maxRoll = DefaultMaxRoll,
            float rollLateralSpeed = DefaultRollLateralSpeed,
            float rollTurnRate = DefaultRollTurnRate,
            float rollHalfLife = DefaultRollHalfLife,
            float maxPunch = DefaultMaxPunch,
            float punchFrequency = DefaultPunchFrequency,
            float punchDamping = DefaultPunchDamping,
            float bobVertical = DefaultBobVertical,
            float bobLateral = DefaultBobLateral,
            float bobFullSpeed = DefaultBobFullSpeed,
            float bobHalfLife = DefaultBobHalfLife)
        {
            FovMinSpeed = SpecGuard.NonNegativeFinite(fovMinSpeed, nameof(fovMinSpeed));
            FovMaxSpeed = SpecGuard.PositiveFinite(fovMaxSpeed, nameof(fovMaxSpeed));
            if (!(fovMaxSpeed > fovMinSpeed))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(fovMaxSpeed), fovMaxSpeed, nameof(fovMaxSpeed) + " must be greater than " + nameof(fovMinSpeed));
            }

            MaxFovBoost = SpecGuard.NonNegativeFinite(maxFovBoost, nameof(maxFovBoost));
            FovHalfLife = SpecGuard.NonNegativeFinite(fovHalfLife, nameof(fovHalfLife));
            MaxRoll = SpecGuard.Angle(maxRoll, nameof(maxRoll));
            RollLateralSpeed = SpecGuard.PositiveFinite(rollLateralSpeed, nameof(rollLateralSpeed));
            RollTurnRate = SpecGuard.PositiveFinite(rollTurnRate, nameof(rollTurnRate));
            RollHalfLife = SpecGuard.NonNegativeFinite(rollHalfLife, nameof(rollHalfLife));
            MaxPunch = SpecGuard.NonNegativeFinite(maxPunch, nameof(maxPunch));
            PunchFrequency = SpecGuard.PositiveFinite(punchFrequency, nameof(punchFrequency));

            // 1 を超える (過減衰) と戻りが遅く間延びするうえ、解の式が別になるので受け付けない。
            if (!(punchDamping > 0f && punchDamping <= 1f))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(punchDamping), punchDamping, nameof(punchDamping) + " must be greater than 0 and at most 1");
            }

            PunchDamping = punchDamping;
            BobVertical = SpecGuard.NonNegativeFinite(bobVertical, nameof(bobVertical));
            BobLateral = SpecGuard.NonNegativeFinite(bobLateral, nameof(bobLateral));
            BobFullSpeed = SpecGuard.PositiveFinite(bobFullSpeed, nameof(bobFullSpeed));
            BobHalfLife = SpecGuard.NonNegativeFinite(bobHalfLife, nameof(bobHalfLife));
        }

        public float FovMinSpeed { get; }
        public float FovMaxSpeed { get; }
        public float MaxFovBoost { get; }
        public float FovHalfLife { get; }
        public float MaxRoll { get; }
        public float RollLateralSpeed { get; }
        public float RollTurnRate { get; }
        public float RollHalfLife { get; }
        public float MaxPunch { get; }
        public float PunchFrequency { get; }
        public float PunchDamping { get; }
        public float BobVertical { get; }
        public float BobLateral { get; }
        public float BobFullSpeed { get; }
        public float BobHalfLife { get; }
    }
}
