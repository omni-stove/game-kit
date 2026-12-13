using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public static class FlipbookStateMapJson
    {
        public const string ResourcePath = "Tuning/flipbook-states";

        public const string StatesItem = "states";
        public const string FallbackClipIdItem = "fallbackClipId";

        public const string StateKeyItem = "stateKey";
        public const string ClipIdItem = "clipId";

        private const string _kind = "flipbook state map JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { StatesItem, FallbackClipIdItem };

        public static IReadOnlyList<string> StateItemNames { get; } = new[] { StateKeyItem, ClipIdItem };

        public static FlipbookStateMap Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, Read);
        }

        // キットの調整値の JSON に囲みとして書いた表を読む。囲みが無ければ fallback をそのまま返す。
        public static FlipbookStateMap Read(ServerDataJson.Fields parent, string name, FlipbookStateMap fallback)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            if (fallback == null)
            {
                throw new ArgumentNullException(nameof(fallback));
            }

            var fields = parent.Object(name, ItemNames);
            return fields == null ? fallback : Read(fields);
        }

        // キットの調整値の JSON に入れ子で置いた表を読む。fields は ItemNames を項目として開いたもの。
        public static FlipbookStateMap Read(ServerDataJson.Fields fields)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            // 配列の書き忘れを空の表と取り違えないよう、項目は必ず書かせる。
            var states = SpecJsonReader.ReadUniqueList(
                fields, StatesItem, StateKeyItem, StateItemNames, ReadState, s => s.StateKey, "state", MissingList.Required);
            var fallback = fields.ReadString(FallbackClipIdItem, string.Empty);
            return SpecJsonReader.Build(fields, ItemNames, () => new FlipbookStateMap(states, fallback));
        }

        private static FlipbookStateClip ReadState(ServerDataJson.Fields entry)
        {
            return new FlipbookStateClip(SpecJsonReader.RequireText(entry, StateKeyItem), SpecJsonReader.RequireText(entry, ClipIdItem));
        }
    }
}
