using System.Collections.Generic;
using GameKit.Core;

namespace Shmup.Core
{
    // ショットの読み方。tuning.json の shot と focusShot が同じ形なので、1 か所にまとめる。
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
    }
}
