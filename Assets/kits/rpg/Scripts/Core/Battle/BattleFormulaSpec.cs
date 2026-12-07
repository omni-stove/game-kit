using GameKit.Core;

namespace Rpg.Core
{
    // ダメージは (攻撃 × attackRatio − 防御 × defenseRatio) × 威力 + flat を元に、ばらつき・属性・会心・防御の倍率を掛ける。
    public sealed class BattleFormulaSpec
    {
        public const string DefaultAttackStatId = DefaultStats.Attack;
        public const string DefaultDefenseStatId = DefaultStats.Defense;
        public const float DefaultAttackRatio = 0.5f;
        public const float DefaultDefenseRatio = 0.25f;
        public const float DefaultVariance = 0.1f;
        public const float DefaultCriticalChance = 0.05f;
        public const float DefaultCriticalMultiplier = 1.5f;
        public const float DefaultGuardMultiplier = 0.5f;
        public const int DefaultMinDamage = 1;
        public const DamageRounding DefaultRounding = DamageRounding.Nearest;

        public static BattleFormulaSpec Default { get; } = new BattleFormulaSpec();

        public BattleFormulaSpec(
            string attackStatId = DefaultAttackStatId,
            string defenseStatId = DefaultDefenseStatId,
            float attackRatio = DefaultAttackRatio,
            float defenseRatio = DefaultDefenseRatio,
            float variance = DefaultVariance,
            float criticalChance = DefaultCriticalChance,
            float criticalMultiplier = DefaultCriticalMultiplier,
            float guardMultiplier = DefaultGuardMultiplier,
            int minDamage = DefaultMinDamage,
            DamageRounding rounding = DefaultRounding)
        {
            AttackStatId = SpecLists.Id(attackStatId, nameof(attackStatId));
            DefenseStatId = SpecLists.Id(defenseStatId, nameof(defenseStatId));
            Stat = new StatDamageFormula(attackRatio, defenseRatio, minDamage, rounding);
            Variance = SpecGuard.Fraction(variance, nameof(variance));
            CriticalChance = SpecGuard.Fraction(criticalChance, nameof(criticalChance));
            CriticalMultiplier = SpecGuard.NonNegativeFinite(criticalMultiplier, nameof(criticalMultiplier));
            GuardMultiplier = SpecGuard.Fraction(guardMultiplier, nameof(guardMultiplier));
        }

        public string AttackStatId { get; }

        public string DefenseStatId { get; }

        // 攻撃と防御の差・丸め方・下限。ばらつきなどの倍率は差に掛けてから丸める。
        public StatDamageFormula Stat { get; }

        public float AttackRatio => Stat.AttackRatio;

        public float DefenseRatio => Stat.DefenseRatio;

        public float Variance { get; }

        public float CriticalChance { get; }

        public float CriticalMultiplier { get; }

        public float GuardMultiplier { get; }

        public int MinDamage => Stat.MinDamage;

        public DamageRounding Rounding => Stat.Rounding;
    }
}
