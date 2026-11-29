using System.Collections.Generic;

namespace GameKit.Core
{
    public static class HitStopJson
    {
        public const string ResourcePath = "Tuning/hit-stop";

        public const string ReasonItem = "reason";
        public const string StrengthsItem = "strengths";

        public const string IdItem = "id";
        public const string SecondsItem = "seconds";
        public const string ScaleItem = "scale";

        private const string _kind = "hit stop JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { ReasonItem, StrengthsItem };

        public static IReadOnlyList<string> StrengthItemNames { get; } = new[] { IdItem, SecondsItem, ScaleItem };

        public static HitStopSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var reason = fields.ReadString(ReasonItem, HitStopSpec.DefaultReason);
                var strengths = SpecJsonReader.ReadList(fields, StrengthsItem, StrengthItemNames, ReadStrength);
                return SpecJsonReader.Build(fields, ItemNames, () => new HitStopSpec(reason, strengths));
            });
        }

        // 強さごとに長さと速さの釣り合いが違うので、片方だけの既定を混ぜないよう両方を書かせる。
        private static HitStopStrength ReadStrength(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var seconds = entry.ToFloat(entry.ItemPath(SecondsItem), entry.Require(SecondsItem));
            var scale = entry.ToFloat(entry.ItemPath(ScaleItem), entry.Require(ScaleItem));
            return new HitStopStrength(id, seconds, scale);
        }
    }
}
