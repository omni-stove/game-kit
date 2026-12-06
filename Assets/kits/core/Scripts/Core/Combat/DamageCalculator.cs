using System;

namespace GameKit.Core
{
    // 元のダメージに当たった部位の倍率と属性の耐性を当て、Health.TakeDamage に渡す整数を返す。
    public sealed class DamageCalculator
    {
        // float の倍率は 0.1 のような値を正確に持てず、10 × 0.1 が 1 をわずかに越えて Ceiling で 2 になるので、丸める前にこの桁で揃える。
        private const int _settleDigits = 4;

        public DamageCalculator(DamageTypeSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public DamageTypeSpec Spec { get; }

        // damageTypeId が空なら既定の属性で計算する。stats は能力値から引く耐性があるときだけ要る。
        public int Calculate(float amount, string damageTypeId, DamageResistanceSet resistances, StatSheet stats = null)
        {
            SpecGuard.NonNegativeFinite(amount, nameof(amount));
            return Compute(amount, DamagePartTracker.NoPartMultiplier, damageTypeId, resistances, stats);
        }

        // 部位の倍率は耐性より先に元のダメージへ掛ける。後に掛けると、軽減量で引いた分まで部位の倍率で膨らむため。
        public int Calculate(float amount, string damageTypeId, DamageResistanceSet resistances, DamagePartTracker parts, string partId, StatSheet stats = null)
        {
            SpecGuard.NonNegativeFinite(amount, nameof(amount));
            if (parts == null)
            {
                throw new ArgumentNullException(nameof(parts));
            }

            return Compute(amount, parts.Multiplier(partId), damageTypeId, resistances, stats);
        }

        private int Compute(float amount, double partMultiplier, string damageTypeId, DamageResistanceSet resistances, StatSheet stats)
        {
            if (resistances == null)
            {
                throw new ArgumentNullException(nameof(resistances));
            }

            var type = Spec.Require(damageTypeId);
            Check(resistances);
            // 倍率 0 の部位も、倍率 0 の耐性と同じく最低ダメージまで引き上げるよう、0 かどうかは部位の倍率を掛ける前に見る。
            if (amount == 0f)
            {
                return 0;
            }

            // 能力値から引いた倍率は負になり得るが、Health は負のダメージを断るので 0 で止める。
            var multiplier = Math.Max(0.0, Read(resistances, type, DamageResistanceKind.Multiplier, stats));
            var reduction = Read(resistances, type, DamageResistanceKind.Reduction, stats);

            var value = amount * partMultiplier;
            if (Spec.ReductionFirst)
            {
                value = Math.Max(0.0, value - reduction) * multiplier;
            }
            else
            {
                value = Math.Max(0.0, value * multiplier - reduction);
            }

            return Math.Max(Spec.MinimumDamage, Round(value));
        }

        // 属性の一覧に無い Id の耐性を黙って効かせないままにしないよう、計算の前に断る。
        public void Check(DamageResistanceSet resistances)
        {
            if (resistances == null)
            {
                throw new ArgumentNullException(nameof(resistances));
            }

            foreach (var resistance in resistances.Resistances)
            {
                if (!Spec.Has(resistance.DamageTypeId))
                {
                    throw new ArgumentException(
                        "the resistance names the damage type '" + resistance.DamageTypeId + "', which is not in the damage types", nameof(resistances));
                }
            }
        }

        private static double Read(DamageResistanceSet resistances, string type, DamageResistanceKind kind, StatSheet stats)
        {
            var resistance = resistances.Find(type, kind);
            if (resistance == null)
            {
                return DamageResistance.DefaultValue(kind);
            }

            if (!resistance.FromStat)
            {
                return resistance.Value;
            }

            if (stats == null)
            {
                throw new ArgumentNullException(
                    nameof(stats), "the resistance to '" + resistance.DamageTypeId + "' reads the stat '" + resistance.StatId + "', but no stat sheet was given");
            }

            return stats.Value(resistance.StatId);
        }

        private int Round(double value)
        {
            var settled = Math.Round(value, _settleDigits, MidpointRounding.AwayFromZero);
            double rounded;
            switch (Spec.Rounding)
            {
                case DamageRounding.Floor:
                    rounded = Math.Floor(settled);
                    break;
                case DamageRounding.Ceiling:
                    rounded = Math.Ceiling(settled);
                    break;
                default:
                    rounded = Math.Round(settled, MidpointRounding.AwayFromZero);
                    break;
            }

            return rounded >= int.MaxValue ? int.MaxValue : (int)rounded;
        }
    }
}
