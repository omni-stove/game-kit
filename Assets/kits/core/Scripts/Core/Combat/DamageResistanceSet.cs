using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 倍率と軽減量を同じ属性に重ねられるよう、属性と種類の組ごとに 1 つまで持つ。
    public sealed class DamageResistanceSet
    {
        public static DamageResistanceSet None { get; } = new DamageResistanceSet();

        private readonly DamageResistance[] _resistances;

        public DamageResistanceSet(IReadOnlyList<DamageResistance> resistances = null)
        {
            var list = resistances ?? Array.Empty<DamageResistance>();
            _resistances = new DamageResistance[list.Count];
            for (var i = 0; i < _resistances.Length; i++)
            {
                var resistance = list[i] ?? throw new ArgumentException(nameof(resistances) + " must not contain null", nameof(resistances));
                if (Find(resistance.DamageTypeId, resistance.Kind) != null)
                {
                    throw new ArgumentException(
                        nameof(resistances) + " has two " + resistance.Kind + " resistances to '" + resistance.DamageTypeId + "'", nameof(resistances));
                }

                _resistances[i] = resistance;
            }
        }

        public IReadOnlyList<DamageResistance> Resistances => _resistances;

        public DamageResistance Find(string damageTypeId, DamageResistanceKind kind)
        {
            foreach (var resistance in _resistances)
            {
                if (resistance != null && resistance.Kind == kind && string.Equals(resistance.DamageTypeId, damageTypeId, StringComparison.Ordinal))
                {
                    return resistance;
                }
            }

            return null;
        }
    }
}
