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
                fields.ReadFloat(MinLandingVolumeItem, FootstepCadenceSpec.DefaultMinLandingVolume))));
        }
    }
}
