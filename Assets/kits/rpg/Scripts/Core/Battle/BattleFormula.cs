using System;
using GameKit.Core;

namespace Rpg.Core
{
    public static class BattleFormula
    {
        // 乱数を引く所と分けるのは、どの値でいくつのダメージになるかをテストで決め打ちに確かめるため。
        public static BattleHit Damage(
            BattleFormulaSpec formula,
            BattleEffectSpec effect,
            float attack,
            float defense,
            float elementRate,
            bool guarding,
            double varianceRoll,
            double criticalRoll)
        {
            if (formula == null)
            {
                throw new ArgumentNullException(nameof(formula));
            }

            if (effect == null)
            {
                throw new ArgumentNullException(nameof(effect));
            }

            RequireRoll(varianceRoll, nameof(varianceRoll));
            RequireRoll(criticalRoll, nameof(criticalRoll));

            var raw = formula.Stat.Difference(attack, defense);
            raw = (raw * effect.Power) + effect.Flat;
            raw *= 1d + (formula.Variance * ((2d * varianceRoll) - 1d));
            raw *= Math.Max(0f, elementRate);
            var critical = effect.CanCritical && criticalRoll < formula.CriticalChance;
            if (critical)
            {
                raw *= formula.CriticalMultiplier;
            }

            if (guarding)
            {
                raw *= formula.GuardMultiplier;
            }

            var amount = formula.Stat.Round(raw);

            // 防御が攻撃を上回っても 0 が続いて決着しなくならないよう、下限まで上げる。効かない属性 (倍率 0) だけは 0 のままにする。
            if (elementRate > 0f)
            {
                amount = formula.Stat.AtLeastMinimum(amount);
            }

            return new BattleHit(amount, critical);
        }

        public static int Heal(BattleEffectSpec effect, float stat)
        {
            if (effect == null)
            {
                throw new ArgumentNullException(nameof(effect));
            }

            return StatDamageFormula.Round((Math.Max(0d, stat) * effect.Power) + effect.Flat, DamageRounding.Nearest);
        }

        private static void RequireRoll(double roll, string paramName)
        {
            if (!(roll >= 0d) || roll >= 1d)
            {
                throw new ArgumentOutOfRangeException(paramName, roll, paramName + " must be in [0, 1)");
            }
        }
    }
}
