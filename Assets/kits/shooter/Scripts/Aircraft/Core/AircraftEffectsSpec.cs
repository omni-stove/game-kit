using System;
using GameKit.Core;

namespace Shooter.Core
{
    public sealed class AircraftEffectsSpec
    {
        public const float DefaultElevatorAngle = 25f;
        public const float DefaultAileronAngle = 20f;
        public const float DefaultRudderAngle = 25f;
        public const float DefaultMinEnginePitch = 0.6f;
        public const float DefaultMaxEnginePitch = 1.6f;
        public const float DefaultMinEngineVolume = 0.3f;
        public const float DefaultMaxEngineVolume = 1f;
        public const float DefaultEngineSpeedShare = 0.3f;
        public const float DefaultVaporLoadFactor = 4f;

        public AircraftEffectsSpec(
            float elevatorAngle = DefaultElevatorAngle,
            float aileronAngle = DefaultAileronAngle,
            float rudderAngle = DefaultRudderAngle,
            float minEnginePitch = DefaultMinEnginePitch,
            float maxEnginePitch = DefaultMaxEnginePitch,
            float minEngineVolume = DefaultMinEngineVolume,
            float maxEngineVolume = DefaultMaxEngineVolume,
            float engineSpeedShare = DefaultEngineSpeedShare,
            float vaporLoadFactor = DefaultVaporLoadFactor)
        {
            SpecGuard.NonNegativeFinite(elevatorAngle, nameof(elevatorAngle));
            SpecGuard.NonNegativeFinite(aileronAngle, nameof(aileronAngle));
            SpecGuard.NonNegativeFinite(rudderAngle, nameof(rudderAngle));
            SpecGuard.PositiveFinite(minEnginePitch, nameof(minEnginePitch));
            SpecGuard.PositiveFinite(maxEnginePitch, nameof(maxEnginePitch));
            if (maxEnginePitch < minEnginePitch)
            {
                throw new ArgumentOutOfRangeException(nameof(maxEnginePitch), maxEnginePitch, "maxEnginePitch must not be below minEnginePitch");
            }

            SpecGuard.Fraction(minEngineVolume, nameof(minEngineVolume));
            SpecGuard.Fraction(maxEngineVolume, nameof(maxEngineVolume));
            if (maxEngineVolume < minEngineVolume)
            {
                throw new ArgumentOutOfRangeException(nameof(maxEngineVolume), maxEngineVolume, "maxEngineVolume must not be below minEngineVolume");
            }

            SpecGuard.Fraction(engineSpeedShare, nameof(engineSpeedShare));
            SpecGuard.NonNegativeFinite(vaporLoadFactor, nameof(vaporLoadFactor));

            ElevatorAngle = elevatorAngle;
            AileronAngle = aileronAngle;
            RudderAngle = rudderAngle;
            MinEnginePitch = minEnginePitch;
            MaxEnginePitch = maxEnginePitch;
            MinEngineVolume = minEngineVolume;
            MaxEngineVolume = maxEngineVolume;
            EngineSpeedShare = engineSpeedShare;
            VaporLoadFactor = vaporLoadFactor;
        }

        public static AircraftEffectsSpec Default => new AircraftEffectsSpec();

        public float ElevatorAngle { get; }

        public float AileronAngle { get; }

        public float RudderAngle { get; }

        public float MinEnginePitch { get; }

        public float MaxEnginePitch { get; }

        public float MinEngineVolume { get; }

        public float MaxEngineVolume { get; }

        public float EngineSpeedShare { get; }

        public float VaporLoadFactor { get; }
    }
}
