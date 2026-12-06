using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace Shmup.Core
{
    // 画面の上の点とショットの読み方。core に 2 次元の点を JSON から読む型が無いので、ここで持つ。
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

        public static Vector2? ReadPoint(ServerDataJson.Fields fields, string name)
        {
            var node = fields.Find(name);
            return node == null ? (Vector2?)null : ToPoint(fields, fields.ItemPath(name), node);
        }

        public static List<Vector2> ReadPoints(ServerDataJson.Fields fields, string name)
        {
            if (fields.Find(name) == null)
            {
                return null;
            }

            var nodes = fields.Array(name);
            var points = new List<Vector2>(nodes.Count);
            for (var i = 0; i < nodes.Count; i++)
            {
                points.Add(ToPoint(fields, fields.ElementPath(name, i), nodes[i]));
            }

            return points;
        }

        public static Vector2 ToPoint(ServerDataJson.Fields fields, string item, JsonNode node)
        {
            if (node.Kind != JsonNodeKind.Array || node.Elements.Count != 2)
            {
                throw fields.Invalid(item, node, "must be an array of 2 numbers (x, y), but is " + node.Describe());
            }

            return new Vector2(fields.ToFloat(item + "[0]", node.Elements[0]), fields.ToFloat(item + "[1]", node.Elements[1]));
        }
    }
}
