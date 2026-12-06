using System.Collections.Generic;

namespace GameKit.Core
{
    public static class CameraFollowJson
    {
        public const string ResourcePath = "Tuning/camera-follow";

        public const string HalfLifeSecondsItem = "halfLifeSeconds";
        public const string DeadZoneXItem = "deadZoneX";
        public const string DeadZoneYItem = "deadZoneY";
        public const string DeadZoneZItem = "deadZoneZ";
        public const string LookaheadSecondsItem = "lookaheadSeconds";
        public const string LookaheadMaxDistanceItem = "lookaheadMaxDistance";
        public const string LookaheadChangeSpeedItem = "lookaheadChangeSpeed";
        public const string MaxLagDistanceItem = "maxLagDistance";

        private const string _kind = "camera follow JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            HalfLifeSecondsItem,
            DeadZoneXItem,
            DeadZoneYItem,
            DeadZoneZItem,
            LookaheadSecondsItem,
            LookaheadMaxDistanceItem,
            LookaheadChangeSpeedItem,
            MaxLagDistanceItem,
        };

        public static CameraFollowSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var halfLifeSeconds = fields.ReadFloat(HalfLifeSecondsItem, CameraFollowSpec.DefaultHalfLifeSeconds);
                var deadZoneX = fields.ReadFloat(DeadZoneXItem, CameraFollowSpec.DefaultDeadZoneX);
                var deadZoneY = fields.ReadFloat(DeadZoneYItem, CameraFollowSpec.DefaultDeadZoneY);
                var deadZoneZ = fields.ReadFloat(DeadZoneZItem, CameraFollowSpec.DefaultDeadZoneZ);
                var lookaheadSeconds = fields.ReadFloat(LookaheadSecondsItem, CameraFollowSpec.DefaultLookaheadSeconds);
                var lookaheadMaxDistance = fields.ReadFloat(LookaheadMaxDistanceItem, CameraFollowSpec.DefaultLookaheadMaxDistance);
                var lookaheadChangeSpeed = fields.ReadFloat(LookaheadChangeSpeedItem, CameraFollowSpec.DefaultLookaheadChangeSpeed);
                var maxLagDistance = fields.ReadFloat(MaxLagDistanceItem, CameraFollowSpec.DefaultMaxLagDistance);
                return SpecJsonReader.Build(fields, ItemNames, () => new CameraFollowSpec(
                    halfLifeSeconds,
                    deadZoneX,
                    deadZoneY,
                    deadZoneZ,
                    lookaheadSeconds,
                    lookaheadMaxDistance,
                    lookaheadChangeSpeed,
                    maxLagDistance));
            });
        }
    }
}
