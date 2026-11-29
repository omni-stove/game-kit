using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace TopDown.Core
{
    // 振りと床の上の点の読み方。core に床の上の点を JSON から読む型が無いので、ここで持つ。状態異常は core の StatusEffectJson で読む。
    public static class TopDownJsonParts
    {
        public const string RangeItem = "range";
        public const string ArcDegreesItem = "arcDegrees";
        public const string DamageItem = "damage";
        public const string WindupSecondsItem = "windupSeconds";
        public const string CooldownSecondsItem = "cooldownSeconds";
        public const string StatusEffectItem = "statusEffect";

        public static IReadOnlyList<string> AttackItemNames { get; } = new[]
        {
            RangeItem, ArcDegreesItem, DamageItem, WindupSecondsItem, CooldownSecondsItem, StatusEffectItem,
        };

        // 書かなかった項目は fallback の値を使う。振りの一部 (ダメージだけなど) を変えるのに、全部を書き写さずに済むようにするため。
        public static TopDownAttackSpec ReadAttack(ServerDataJson.Fields parent, string name, TopDownAttackSpec fallback)
        {
            var fields = parent.Object(name, AttackItemNames);
            if (fields == null)
            {
                return fallback;
            }

            var range = fields.ReadFloat(RangeItem, fallback.Range);
            var arc = fields.ReadFloat(ArcDegreesItem, fallback.ArcDegrees);
            var damage = fields.ReadInt(DamageItem, fallback.Damage);
            var windup = fields.ReadFloat(WindupSecondsItem, fallback.WindupSeconds);
            var cooldown = fields.ReadFloat(CooldownSecondsItem, fallback.CooldownSeconds);
            var effect = fields.Has(StatusEffectItem) ? StatusEffectJson.Read(fields, StatusEffectItem) : fallback.StatusEffect;
            return SpecJsonReader.Build(fields, AttackItemNames, () => new TopDownAttackSpec(range, arc, damage, windup, cooldown, effect));
        }

        public static Vector2? ReadPoint(ServerDataJson.Fields fields, string name)
        {
            var node = fields.Find(name);
            return node == null ? (Vector2?)null : ToPoint(fields, fields.ItemPath(name), node);
        }

        // 床の上の点は [x, z] の 2 つの数で書く。高さは床が決めるので書かせない。
        public static Vector2 ToPoint(ServerDataJson.Fields fields, string item, JsonNode node)
        {
            if (node.Kind != JsonNodeKind.Array || node.Elements.Count != 2)
            {
                throw fields.Invalid(item, node, "must be an array of 2 numbers (x, z), but is " + node.Describe());
            }

            return new Vector2(fields.ToFloat(item + "[0]", node.Elements[0]), fields.ToFloat(item + "[1]", node.Elements[1]));
        }
    }
}
