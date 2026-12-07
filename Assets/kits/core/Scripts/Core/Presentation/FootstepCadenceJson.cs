using System.Collections.Generic;

namespace GameKit.Core.Surfaces
{
    public static class FootstepCadenceJson
    {
        public const string WalkStrideItem = "walkStride";
        public const string SprintStrideItem = "sprintStride";
        public const string CrouchStrideItem = "crouchStride";
        public const string WalkVolumeItem = "walkVolume";
        public const string SprintVolumeItem = "sprintVolume";
        public const string CrouchVolumeItem = "crouchVolume";
        public const string MinLandingFallSpeedItem = "minLandingFallSpeed";
        public const string HardLandingFallSpeedItem = "hardLandingFallSpeed";
        public const string MinLandingVolumeItem = "minLandingVolume";
        public const string StillSpeedItem = "stillSpeed";
        public const string TeleportDistanceItem = "teleportDistance";
        public const string FirstStepProgressItem = "firstStepProgress";
        public const string StopSecondsItem = "stopSeconds";
        public const string SprintSpeedRatioItem = "sprintSpeedRatio";

        private const string _kind = "footstep cadence JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            WalkStrideItem,
            SprintStrideItem,
            CrouchStrideItem,
            WalkVolumeItem,
            SprintVolumeItem,
            CrouchVolumeItem,
            MinLandingFallSpeedItem,
            HardLandingFallSpeedItem,
            MinLandingVolumeItem,
            StillSpeedItem,
            TeleportDistanceItem,
            FirstStepProgressItem,
            StopSecondsItem,
            SprintSpeedRatioItem,
        };

        public static FootstepCadenceSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields => SpecJsonReader.Build(fields, ItemNames, () => new FootstepCadenceSpec(
                fields.ReadFloat(WalkStrideItem, FootstepCadenceSpec.DefaultWalkStride),
                fields.ReadFloat(SprintStrideItem, FootstepCadenceSpec.DefaultSprintStride),
                fields.ReadFloat(CrouchStrideItem, FootstepCadenceSpec.DefaultCrouchStride),
                fields.ReadFloat(WalkVolumeItem, FootstepCadenceSpec.DefaultWalkVolume),
                fields.ReadFloat(SprintVolumeItem, FootstepCadenceSpec.DefaultSprintVolume),
                fields.ReadFloat(CrouchVolumeItem, FootstepCadenceSpec.DefaultCrouchVolume),
                fields.ReadFloat(MinLandingFallSpeedItem, FootstepCadenceSpec.DefaultMinLandingFallSpeed),
                fields.ReadFloat(HardLandingFallSpeedItem, FootstepCadenceSpec.DefaultHardLandingFallSpeed),
                fields.ReadFloat(MinLandingVolumeItem, FootstepCadenceSpec.DefaultMinLandingVolume),
                fields.ReadFloat(StillSpeedItem, FootstepCadenceSpec.DefaultStillSpeed),
                fields.ReadFloat(TeleportDistanceItem, FootstepCadenceSpec.DefaultTeleportDistance),
                fields.ReadFloat(FirstStepProgressItem, FootstepCadenceSpec.DefaultFirstStepProgress),
                fields.ReadFloat(StopSecondsItem, FootstepCadenceSpec.DefaultStopSeconds),
                fields.ReadFloat(SprintSpeedRatioItem, FootstepCadenceSpec.DefaultSprintSpeedRatio))));
        }
    }
}
