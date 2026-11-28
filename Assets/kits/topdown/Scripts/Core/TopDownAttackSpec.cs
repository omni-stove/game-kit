using System;
using GameKit.Core;

namespace TopDown.Core
{
    // プレイヤーと敵の近接の振りを同じ型で持つのは、届く範囲・溜め・待ちの決まりを両者でそろえ、同じ判定 (TopDownMelee) で当てるため。
    public sealed class TopDownAttackSpec
    {
        public const float MaxArcDegrees = 360f;

        public TopDownAttackSpec(
            float range,
            float arcDegrees,
            int damage,
            float windupSeconds,
            float cooldownSeconds,
            StatusEffectSpec statusEffect = null)
        {
            Range = SpecGuard.PositiveFinite(range, nameof(range));
            if (!(arcDegrees > 0f && arcDegrees <= MaxArcDegrees))
            {
                throw new ArgumentOutOfRangeException(nameof(arcDegrees), arcDegrees, "arcDegrees must be greater than 0 and at most " + MaxArcDegrees);
            }

            ArcDegrees = arcDegrees;
            Damage = SpecGuard.AtLeast(damage, 1, nameof(damage));
            WindupSeconds = SpecGuard.NonNegativeFinite(windupSeconds, nameof(windupSeconds));

            // 回数 1 の AbilitySlot を待ちの長さで戻すので、待ちが 0 だと一度振ったきり二度と振れなくなる。
            CooldownSeconds = SpecGuard.PositiveFinite(cooldownSeconds, nameof(cooldownSeconds));
            StatusEffect = statusEffect;
            Ability = new AbilitySpec(1, CooldownSeconds, CooldownSeconds, WindupSeconds);
        }

        public float Range { get; }

        public float ArcDegrees { get; }

        public int Damage { get; }

        public float WindupSeconds { get; }

        public float CooldownSeconds { get; }

        // null なら当たっても状態異常を与えない。
        public StatusEffectSpec StatusEffect { get; }

        public AbilitySpec Ability { get; }
    }
}
