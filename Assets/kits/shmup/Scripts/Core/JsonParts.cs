using System.Collections.Generic;
using GameKit.Core;

namespace Shmup.Core
{
    // ショットとコマ送りの表の読み方。tuning.json の shot と focusShot、playerFlipbook と enemyFlipbook がそれぞれ同じ形なので、1 か所にまとめる。
    public static class JsonParts
    {
        public const string CountItem = "count";
        public const string SpreadItem = "spread";
        public const string GapItem = "gap";
        public const string SpeedItem = "speed";
        public const string DamageItem = "damage";
        public const string IntervalItem = "interval";
        public const string RadiusItem = "radius";
        public const string VisualIdItem = "visualId";

        public static IReadOnlyList<string> ShotItemNames { get; } = new[]
        {
            CountItem, SpreadItem, GapItem, SpeedItem, DamageItem, IntervalItem, RadiusItem, VisualIdItem,
        };

        // 書かなかった項目は fallback の値を使う。弾の速さだけなどを変えるのに、全部を書き写さずに済むようにするため。
        public static ShotSpec ReadShot(ServerDataJson.Fields parent, string name, ShotSpec fallback)
        {
            var fields = parent.Object(name, ShotItemNames);
            if (fields == null)
            {
                return fallback;
            }

            var count = fields.ReadInt(CountItem, fallback.Count);
            var spread = fields.ReadFloat(SpreadItem, fallback.Spread);
            var gap = fields.ReadFloat(GapItem, fallback.Gap);
            var speed = fields.ReadFloat(SpeedItem, fallback.Speed);
            var damage = fields.ReadInt(DamageItem, fallback.Damage);
            var interval = fields.ReadFloat(IntervalItem, fallback.Interval);
            var radius = fields.ReadFloat(RadiusItem, fallback.Radius);
            var visualId = fields.ReadString(VisualIdItem, fallback.VisualId);
            return SpecJsonReader.Build(fields, ShotItemNames, () => new ShotSpec(count, spread, gap, speed, damage, interval, radius, visualId));
        }

        // 項目の形は core の FlipbookStateMapJson にそろえる。書いた表は fallback と混ぜずに丸ごと替える。
        // 混ぜると、既定の表にある状態を消す書き方が無くなるため。
        public static FlipbookStateMap ReadFlipbookStates(ServerDataJson.Fields parent, string name, FlipbookStateMap fallback)
        {
            var fields = parent.Object(name, FlipbookStateMapJson.ItemNames);
            if (fields == null)
            {
                return fallback;
            }

            // 配列の書き忘れを空の表と取り違えないよう、項目は必ず書かせる。
            var states = SpecJsonReader.ReadUniqueList(
                fields,
                FlipbookStateMapJson.StatesItem,
                FlipbookStateMapJson.StateKeyItem,
                FlipbookStateMapJson.StateItemNames,
                ReadFlipbookState,
                s => s.StateKey,
                "state",
                MissingList.Required);
            var fallbackClipId = fields.ReadString(FlipbookStateMapJson.FallbackClipIdItem, string.Empty);
            return SpecJsonReader.Build(fields, FlipbookStateMapJson.ItemNames, () => new FlipbookStateMap(states, fallbackClipId));
        }

        private static FlipbookStateClip ReadFlipbookState(ServerDataJson.Fields entry)
        {
            return new FlipbookStateClip(
                SpecJsonReader.RequireText(entry, FlipbookStateMapJson.StateKeyItem),
                SpecJsonReader.RequireText(entry, FlipbookStateMapJson.ClipIdItem));
        }
    }
}
