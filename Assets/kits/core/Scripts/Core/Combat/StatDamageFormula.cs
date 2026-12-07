using System;

namespace GameKit.Core
{
    // 攻撃 × attackRatio − 防御 × defenseRatio を 0 で止めた差を元に、丸めて minDamage まで引き上げる。
    public sealed class StatDamageFormula
    {
        public const float DefaultAttackRatio = 1f;
        public const float DefaultDefenseRatio = 1f;
        public const int DefaultMinDamage = 0;
        public const DamageRounding DefaultRounding = DamageRounding.Nearest;

        public static StatDamageFormula Default { get; } = new StatDamageFormula();

        public StatDamageFormula(
            float attackRatio = DefaultAttackRatio,
            float defenseRatio = DefaultDefenseRatio,
            int minDamage = DefaultMinDamage,
            DamageRounding rounding = DefaultRounding)
        {
            AttackRatio = SpecGuard.NonNegativeFinite(attackRatio, nameof(attackRatio));
            DefenseRatio = SpecGuard.NonNegativeFinite(defenseRatio, nameof(defenseRatio));
            MinDamage = SpecGuard.NonNegative(minDamage, nameof(minDamage));
            Rounding = SpecGuard.Defined(rounding, nameof(rounding));
        }

        public float AttackRatio { get; }

        public float DefenseRatio { get; }

        public int MinDamage { get; }

        public DamageRounding Rounding { get; }

        // 差・丸め・下限を分けて出すのは、差に倍率を掛けてから丸めたり、下限を当てる場合を選んだりするジャンルがあるため。
        public int Damage(double attack, double defense)
        {
            return AtLeastMinimum(Round(Difference(attack, defense)));
        }

        // double で引くのは、int の能力値どうしを引いて桁あふれさせないため。
        public double Difference(double attack, double defense)
        {
            RequireFinite(attack, nameof(attack));
            RequireFinite(defense, nameof(defense));
            return Math.Max(0d, (attack * AttackRatio) - (defense * DefenseRatio));
        }

        public int Round(double raw)
        {
            return Round(raw, Rounding);
        }

        public int AtLeastMinimum(int amount)
        {
            return Math.Max(MinDamage, amount);
        }

        // 回復量のようにダメージの式を持たない値も同じ丸め方でそろえられるよう、丸め方を引数で受ける版を置く。
        public static int Round(double raw, DamageRounding rounding)
        {
            if (double.IsNaN(raw))
            {
                throw new ArgumentOutOfRangeException(nameof(raw), raw, "raw must be a number");
            }

            double rounded;
            switch (rounding)
            {
                case DamageRounding.Floor:
                    rounded = Math.Floor(raw);
                    break;
                case DamageRounding.Ceiling:
                    rounded = Math.Ceiling(raw);
                    break;
                case DamageRounding.Nearest:
                    rounded = Math.Round(raw, MidpointRounding.AwayFromZero);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(rounding), rounding, "unknown rounding");
            }

            return rounded <= 0d ? 0 : rounded >= int.MaxValue ? int.MaxValue : (int)rounded;
        }

        private static void RequireFinite(double value, string paramName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite");
            }
        }
    }
}
