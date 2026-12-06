using System;
using GameKit.Core;

namespace Rpg.Core
{
    // statId を書かなければ式の攻撃のステータスを使う。道具のように決まった量だけ効かせるときは power を 0 にして flat で決める。
    public sealed class BattleEffectSpec
    {
        public const BattleTarget DefaultTarget = BattleTarget.OneFoe;
        public const BattleEffectKind DefaultKind = BattleEffectKind.Damage;
        public const float DefaultPower = 1f;
        public const int DefaultFlat = 0;
        public const float DefaultStatusChance = 1f;
        public const bool DefaultCanCritical = true;

        public static BattleEffectSpec DefaultAttack { get; } = new BattleEffectSpec();

        public BattleEffectSpec(
            BattleTarget target = DefaultTarget,
            BattleEffectKind kind = DefaultKind,
            float power = DefaultPower,
            int flat = DefaultFlat,
            string statId = null,
            string elementId = null,
            string statusId = null,
            float statusChance = DefaultStatusChance,
            bool canCritical = DefaultCanCritical)
        {
            Target = SpecGuard.Defined(target, nameof(target));
            Kind = SpecGuard.Defined(kind, nameof(kind));
            Power = SpecGuard.NonNegativeFinite(power, nameof(power));
            Flat = SpecGuard.NonNegative(flat, nameof(flat));
            StatId = SpecGuard.ReferenceId(statId);
            ElementId = SpecGuard.ReferenceId(elementId);
            StatusId = SpecGuard.ReferenceId(statusId);
            StatusChance = SpecGuard.Fraction(statusChance, nameof(statusChance));
            CanCritical = canCritical;

            // 付ける・治す状態異常が無いと、使っても何も起きない技になる。
            if ((kind == BattleEffectKind.Afflict || kind == BattleEffectKind.Cure) && StatusId.Length == 0)
            {
                throw new ArgumentException(nameof(statusId) + " must name a status when " + nameof(kind) + " is " + kind, nameof(statusId));
            }
        }

        public BattleTarget Target { get; }

        public BattleEffectKind Kind { get; }

        public float Power { get; }

        public int Flat { get; }

        public string StatId { get; }

        public string ElementId { get; }

        public string StatusId { get; }

        public float StatusChance { get; }

        public bool CanCritical { get; }

        public bool TargetsOne => Target == BattleTarget.OneFoe || Target == BattleTarget.OneAlly;

        public bool TargetsFoes => Target == BattleTarget.OneFoe || Target == BattleTarget.AllFoes;
    }
}
