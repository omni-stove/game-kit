using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 各キットの調整値の JSON に "detail": { "levels": [20, 40], "cullDistance": 60, "hysteresis": 1, "checksPerFrame": 64 } として書く。
    // 書かない項目は、キットが渡す既定 (fallback) の値のまま残す。levels を空の配列にすると段を 1 つにする。
    public static class DetailJson
    {
        public const string Item = "detail";

        public const string LevelsItem = "levels";
        public const string CullDistanceItem = "cullDistance";
        public const string HysteresisItem = "hysteresis";
        public const string ChecksPerFrameItem = "checksPerFrame";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            LevelsItem,
            CullDistanceItem,
            HysteresisItem,
            ChecksPerFrameItem,
        };

        // fields に detail の囲みが無ければ fallback をそのまま返す。
        public static DetailSpec Read(ServerDataJson.Fields fields, DetailSpec fallback)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            if (fallback == null)
            {
                throw new ArgumentNullException(nameof(fallback));
            }

            var detail = fields.Object(Item, ItemNames);
            if (detail == null)
            {
                return fallback;
            }

            IReadOnlyList<float> levels = (IReadOnlyList<float>)ReadLevels(detail) ?? fallback.LevelDistances;
            var cullDistance = detail.ReadFloat(CullDistanceItem, fallback.CullDistance);
            var hysteresis = detail.ReadFloat(HysteresisItem, fallback.Hysteresis);
            var checksPerFrame = detail.ReadInt(ChecksPerFrameItem, fallback.ChecksPerFrame);
            return SpecJsonReader.Build(detail, ItemNames, () => new DetailSpec(levels, cullDistance, hysteresis, checksPerFrame));
        }

        private static List<float> ReadLevels(ServerDataJson.Fields detail)
        {
            if (detail.Find(LevelsItem) == null)
            {
                return null;
            }

            var nodes = detail.Array(LevelsItem);
            var levels = new List<float>(nodes.Count);
            for (var i = 0; i < nodes.Count; i++)
            {
                levels.Add(detail.ToFloat(detail.ElementPath(LevelsItem, i), nodes[i]));
            }

            return levels;
        }
    }
}
