using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.World
{
    // 単独の JSON として読むほか、各ゲームの調整値の JSON に jumpHeight と jumpApexSeconds を他の項目と並べて書いて読める。
    // 囲みに入れず並べて読むのは、各ゲームの調整値の JSON に前から並べて書いてある値を書き換えずに読むため。
    public static class JumpArcJson
    {
        public const string JumpHeightItem = "jumpHeight";
        public const string JumpApexSecondsItem = "jumpApexSeconds";

        private const string _kind = "jump arc JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { JumpHeightItem, JumpApexSecondsItem };

        public static JumpArc Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields => Read(fields, JumpArc.Default));
        }

        // fields を作るときの項目の一覧に ItemNames を入れておく。書かなかった項目は fallback の値を使う。
        public static JumpArc Read(ServerDataJson.Fields fields, JumpArc fallback)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            if (fallback == null)
            {
                throw new ArgumentNullException(nameof(fallback));
            }

            var height = fields.ReadFloat(JumpHeightItem, fallback.JumpHeight);
            var apexSeconds = fields.ReadFloat(JumpApexSecondsItem, fallback.JumpApexSeconds);
            return SpecJsonReader.Build(fields, ItemNames, () => new JumpArc(height, apexSeconds));
        }
    }
}
