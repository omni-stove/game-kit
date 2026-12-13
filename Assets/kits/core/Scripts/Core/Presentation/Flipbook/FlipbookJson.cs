using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public static class FlipbookJson
    {
        public const string ResourcePath = "Tuning/flipbook";

        public const string ClipsItem = "clips";

        public const string IdItem = "id";
        public const string FramesPerSecondItem = "framesPerSecond";
        public const string WrapItem = "wrap";

        private const string _kind = "flipbook JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { ClipsItem };

        public static IReadOnlyList<string> ClipItemNames { get; } = new[] { IdItem, FramesPerSecondItem, WrapItem };

        // 絵はキットごとに違い、どのクリップを使うかも決まっていないので、既定は空にする。
        public static IReadOnlyList<FlipbookSpec> DefaultClips { get; } = Array.AsReadOnly(Array.Empty<FlipbookSpec>());

        public static IReadOnlyList<FlipbookSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                // 配列の書き忘れを空の一覧と取り違えないよう、項目は必ず書かせる。
                var clips = SpecJsonReader.ReadUniqueList(fields, ClipsItem, ClipItemNames, ReadClip, c => c.Id, "clip", MissingList.Required);
                return (IReadOnlyList<FlipbookSpec>)clips.AsReadOnly();
            });
        }

        private static FlipbookSpec ReadClip(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var framesPerSecond = entry.ReadFloat(FramesPerSecondItem, FlipbookSpec.DefaultFramesPerSecond);
            var wrap = entry.ReadEnum(WrapItem, FlipbookSpec.DefaultWrap);
            return new FlipbookSpec(id, framesPerSecond, wrap);
        }
    }
}
