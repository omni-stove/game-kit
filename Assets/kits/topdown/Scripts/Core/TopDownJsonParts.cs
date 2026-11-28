using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace TopDown.Core
{
    // 振り・状態異常・床の上の点の読み方。core に StatusEffectSpec と床の上の点を JSON から読む型が無いので、ここで持つ (README の「core に足りないもの」)。
    public static class TopDownJsonParts
    {
        public const string RangeItem = "range";
        public const string ArcDegreesItem = "arcDegrees";
        public const string DamageItem = "damage";
        public const string WindupSecondsItem = "windupSeconds";
        public const string CooldownSecondsItem = "cooldownSeconds";
        public const string StatusEffectItem = "statusEffect";

        public const string KindIdItem = "kindId";
        public const string DurationSecondsItem = "durationSeconds";
        public const string TickSecondsItem = "tickSeconds";
        public const string DamagePerTickItem = "damagePerTick";
        public const string VisualIdItem = "visualId";

        public static IReadOnlyList<string> AttackItemNames { get; } = new[]
        {
            RangeItem, ArcDegreesItem, DamageItem, WindupSecondsItem, CooldownSecondsItem, StatusEffectItem,
        };

        public static IReadOnlyList<string> StatusEffectItemNames { get; } = new[]
        {
            KindIdItem, DurationSecondsItem, TickSecondsItem, DamagePerTickItem, VisualIdItem,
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
            var effect = fields.Has(StatusEffectItem) ? ReadStatusEffect(fields, StatusEffectItem) : fallback.StatusEffect;
            return SpecJsonReader.Build(fields, AttackItemNames, () => new TopDownAttackSpec(range, arc, damage, windup, cooldown, effect));
        }

        public static StatusEffectSpec ReadStatusEffect(ServerDataJson.Fields parent, string name)
        {
            var fields = parent.Object(name, StatusEffectItemNames);
            if (fields == null)
            {
                return null;
            }

            var kindId = SpecJsonReader.RequireText(fields, KindIdItem);
            var duration = fields.ToFloat(fields.ItemPath(DurationSecondsItem), fields.Require(DurationSecondsItem));
            var tick = fields.ToFloat(fields.ItemPath(TickSecondsItem), fields.Require(TickSecondsItem));
            var damage = fields.ReadInt(DamagePerTickItem, 0);
            var visualId = fields.ReadString(VisualIdItem, null);
            return SpecJsonReader.Build(fields, StatusEffectItemNames, () => new StatusEffectSpec(kindId, duration, tick, damage, visualId));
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
