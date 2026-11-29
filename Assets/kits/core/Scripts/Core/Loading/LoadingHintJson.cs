using System.Collections.Generic;

namespace GameKit.Core
{
    public static class LoadingHintJson
    {
        public const string ResourcePath = "Tuning/loading-hints";

        public const string HintsItem = "hints";

        public const string TextKeyItem = "textKey";
        public const string TagsItem = "tags";
        public const string WeightItem = "weight";

        private const string _kind = "loading hint JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { HintsItem };

        public static IReadOnlyList<string> HintItemNames { get; } = new[] { TextKeyItem, TagsItem, WeightItem };

        public static LoadingHintSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var hints = SpecJsonReader.ReadList(fields, HintsItem, HintItemNames, ReadHint);
                return SpecJsonReader.Build(fields, ItemNames, () => new LoadingHintSpec(hints));
            });
        }

        private static LoadingHint ReadHint(ServerDataJson.Fields entry)
        {
            var textKey = SpecJsonReader.RequireText(entry, TextKeyItem);
            var tags = SpecJsonReader.ReadStrings(entry, TagsItem);
            var weight = entry.ReadFloat(WeightItem, LoadingHint.DefaultWeight);
            return new LoadingHint(textKey, tags, weight);
        }
    }
}
