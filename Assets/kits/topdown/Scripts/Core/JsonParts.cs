using System.Collections.Generic;
using GameKit.Core;

namespace TopDown.Core
{
    // 振りの読み方。状態異常は core の StatusEffectJson で読む。
    public static class JsonParts
    {
        // 床の上の点は [x, z] の 2 つの数で書く。高さは床が決めるので書かせない。
        public const string FloorAxes = "x, z";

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
        public static AttackSpec ReadAttack(ServerDataJson.Fields parent, string name, AttackSpec fallback)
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
            return SpecJsonReader.Build(fields, AttackItemNames, () => new AttackSpec(range, arc, damage, windup, cooldown, effect));
        }
    }
}
