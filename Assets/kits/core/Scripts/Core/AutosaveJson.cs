using System.Collections.Generic;

namespace GameKit.Core
{
    public static class AutosaveJson
    {
        public const string ResourcePath = "Tuning/autosave";

        public const string IntervalSecondsItem = "intervalSeconds";
        public const string MinGapSecondsItem = "minGapSeconds";
        public const string BlockingReasonsItem = "blockingReasons";

        private const string _kind = "autosave JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { IntervalSecondsItem, MinGapSecondsItem, BlockingReasonsItem };

        public static AutosaveSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var intervalSeconds = fields.ReadFloat(IntervalSecondsItem, AutosaveSpec.DefaultIntervalSeconds);
                var minGapSeconds = fields.ReadFloat(MinGapSecondsItem, AutosaveSpec.DefaultMinGapSeconds);
                var blockingReasons = SpecJsonReader.ReadStrings(fields, BlockingReasonsItem);
                return SpecJsonReader.Build(fields, ItemNames, () => new AutosaveSpec(intervalSeconds, minGapSeconds, blockingReasons));
            });
        }
    }
}
