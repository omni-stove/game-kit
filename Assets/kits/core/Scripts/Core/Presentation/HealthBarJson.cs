using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 各キットの調整値の JSON に "healthBar": { "width": 1, "height": 0.12, "depth": 0.15, "gap": 0.35 } として書く。
    // 書かない項目は、キットが渡す既定 (fallback) の値のまま残す。
    public static class HealthBarJson
    {
        public const string Item = "healthBar";

        public const string WidthItem = "width";
        public const string HeightItem = "height";
        public const string DepthItem = "depth";
        public const string GapItem = "gap";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            WidthItem,
            HeightItem,
            DepthItem,
            GapItem,
        };

        // fields に healthBar の囲みが無ければ fallback をそのまま返す。
        public static HealthBarSpec Read(ServerDataJson.Fields fields, HealthBarSpec fallback)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            if (fallback == null)
            {
                throw new ArgumentNullException(nameof(fallback));
            }

            var bar = fields.Object(Item, ItemNames);
            if (bar == null)
            {
                return fallback;
            }

            var width = bar.ReadFloat(WidthItem, fallback.Width);
            var height = bar.ReadFloat(HeightItem, fallback.Height);
            var depth = bar.ReadFloat(DepthItem, fallback.Depth);
            var gap = bar.ReadFloat(GapItem, fallback.Gap);
            return SpecJsonReader.Build(bar, ItemNames, () => new HealthBarSpec(width, height, depth, gap));
        }
    }
}
