using System.Collections.Generic;

namespace GameKit.Core
{
    public static class CameraFeelJson
    {
        public const string ResourcePath = "Tuning/camera-feel";

        public const string FovMinSpeedItem = "fovMinSpeed";
        public const string FovMaxSpeedItem = "fovMaxSpeed";
        public const string MaxFovBoostItem = "maxFovBoost";
        public const string FovHalfLifeItem = "fovHalfLife";
        public const string MaxRollItem = "maxRoll";
        public const string RollLateralSpeedItem = "rollLateralSpeed";
        public const string RollTurnRateItem = "rollTurnRate";
        public const string RollHalfLifeItem = "rollHalfLife";
        public const string MaxPunchItem = "maxPunch";
        public const string PunchFrequencyItem = "punchFrequency";
        public const string PunchDampingItem = "punchDamping";
        public const string BobVerticalItem = "bobVertical";
        public const string BobLateralItem = "bobLateral";
        public const string BobFullSpeedItem = "bobFullSpeed";
        public const string BobHalfLifeItem = "bobHalfLife";

        private const string _kind = "camera feel JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            FovMinSpeedItem,
            FovMaxSpeedItem,
            MaxFovBoostItem,
            FovHalfLifeItem,
            MaxRollItem,
            RollLateralSpeedItem,
            RollTurnRateItem,
            RollHalfLifeItem,
            MaxPunchItem,
            PunchFrequencyItem,
            PunchDampingItem,
            BobVerticalItem,
            BobLateralItem,
            BobFullSpeedItem,
            BobHalfLifeItem,
        };

        public static CameraFeelSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields => SpecJsonReader.Build(fields, ItemNames, () => new CameraFeelSpec(
                fields.ReadFloat(FovMinSpeedItem, CameraFeelSpec.DefaultFovMinSpeed),
                fields.ReadFloat(FovMaxSpeedItem, CameraFeelSpec.DefaultFovMaxSpeed),
                fields.ReadFloat(MaxFovBoostItem, CameraFeelSpec.DefaultMaxFovBoost),
                fields.ReadFloat(FovHalfLifeItem, CameraFeelSpec.DefaultFovHalfLife),
                fields.ReadFloat(MaxRollItem, CameraFeelSpec.DefaultMaxRoll),
                fields.ReadFloat(RollLateralSpeedItem, CameraFeelSpec.DefaultRollLateralSpeed),
                fields.ReadFloat(RollTurnRateItem, CameraFeelSpec.DefaultRollTurnRate),
                fields.ReadFloat(RollHalfLifeItem, CameraFeelSpec.DefaultRollHalfLife),
                fields.ReadFloat(MaxPunchItem, CameraFeelSpec.DefaultMaxPunch),
                fields.ReadFloat(PunchFrequencyItem, CameraFeelSpec.DefaultPunchFrequency),
                fields.ReadFloat(PunchDampingItem, CameraFeelSpec.DefaultPunchDamping),
                fields.ReadFloat(BobVerticalItem, CameraFeelSpec.DefaultBobVertical),
                fields.ReadFloat(BobLateralItem, CameraFeelSpec.DefaultBobLateral),
                fields.ReadFloat(BobFullSpeedItem, CameraFeelSpec.DefaultBobFullSpeed),
                fields.ReadFloat(BobHalfLifeItem, CameraFeelSpec.DefaultBobHalfLife))));
        }
    }
}
