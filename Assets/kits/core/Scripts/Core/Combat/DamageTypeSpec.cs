using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class DamageTypeSpec
    {
        public const string DefaultDamageTypeId = "physical";

        public const DamageRounding DefaultRounding = DamageRounding.Nearest;

        // 既定を 0 にするのは、倍率 0 の属性を「効かない」と読めるようにするため。
        public const int DefaultMinimumDamage = 0;

        public const bool DefaultReductionFirst = false;

        public static IReadOnlyList<string> DefaultDamageTypes { get; } = Array.AsReadOnly(new[] { DefaultDamageTypeId });

        public static DamageTypeSpec Default { get; } = new DamageTypeSpec();

        private readonly string[] _damageTypes;

        // defaultDamageType を書かなければ damageTypes の先頭を既定にする。
        public DamageTypeSpec(
            IReadOnlyList<string> damageTypes = null,
            string defaultDamageType = null,
            DamageRounding rounding = DefaultRounding,
            int minimumDamage = DefaultMinimumDamage,
            bool reductionFirst = DefaultReductionFirst)
        {
            _damageTypes = CopyTypes(damageTypes ?? DefaultDamageTypes);
            if (_damageTypes.Length == 0)
            {
                throw new ArgumentException(nameof(damageTypes) + " must list at least one damage type", nameof(damageTypes));
            }

            var fallback = defaultDamageType == null ? _damageTypes[0] : SpecLists.Id(defaultDamageType, nameof(defaultDamageType));
            if (Array.IndexOf(_damageTypes, fallback) < 0)
            {
                throw new ArgumentException(nameof(defaultDamageType) + " '" + fallback + "' is not in damageTypes", nameof(defaultDamageType));
            }

            DefaultDamageType = fallback;
            Rounding = SpecGuard.Defined(rounding, nameof(rounding));
            if (minimumDamage < 0 || minimumDamage > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(minimumDamage), minimumDamage, nameof(minimumDamage) + " must be 0 or 1");
            }

            MinimumDamage = minimumDamage;
            ReductionFirst = reductionFirst;
        }

        public IReadOnlyList<string> DamageTypes => _damageTypes;

        public string DefaultDamageType { get; }

        public DamageRounding Rounding { get; }

        // 元のダメージが 0 より大きいときだけ、丸めた後にこの値まで引き上げる。
        public int MinimumDamage { get; }

        // true なら軽減量を引いてから倍率を掛ける。false なら倍率を掛けてから軽減量を引く。
        public bool ReductionFirst { get; }

        public bool Has(string damageTypeId)
        {
            return damageTypeId != null && Array.IndexOf(_damageTypes, damageTypeId) >= 0;
        }

        // 空か null なら既定の属性を返す。
        public string Require(string damageTypeId)
        {
            if (string.IsNullOrWhiteSpace(damageTypeId))
            {
                return DefaultDamageType;
            }

            var id = damageTypeId.Trim();
            if (!Has(id))
            {
                throw new ArgumentException("no damage type has the id '" + id + "'", nameof(damageTypeId));
            }

            return id;
        }

        private static string[] CopyTypes(IReadOnlyList<string> damageTypes)
        {
            var copy = new string[damageTypes.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                var id = SpecLists.Id(damageTypes[i], nameof(damageTypes));
                if (Array.IndexOf(copy, id, 0, i) >= 0)
                {
                    throw new ArgumentException(nameof(damageTypes) + " contains the id '" + id + "' twice", nameof(damageTypes));
                }

                copy[i] = id;
            }

            return copy;
        }
    }
}
