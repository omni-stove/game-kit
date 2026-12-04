using System.Collections.Generic;

namespace GameKit.Core
{
    public static class DamageTypeJson
    {
        public const string ResourcePath = "Tuning/damage-types";

        public const string DamageTypesItem = "damageTypes";
        public const string DefaultDamageTypeItem = "defaultDamageType";
        public const string RoundingItem = "rounding";
        public const string MinimumDamageItem = "minimumDamage";
        public const string ReductionFirstItem = "reductionFirst";

        private const string _kind = "damage type JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } =
            new[] { DamageTypesItem, DefaultDamageTypeItem, RoundingItem, MinimumDamageItem, ReductionFirstItem };

        public static DamageTypeSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var damageTypes = SpecJsonReader.ReadStrings(fields, DamageTypesItem);
                var defaultDamageType = fields.ReadString(DefaultDamageTypeItem, null);
                var rounding = fields.ReadEnum(RoundingItem, DamageTypeSpec.DefaultRounding);
                var minimumDamage = fields.ReadInt(MinimumDamageItem, DamageTypeSpec.DefaultMinimumDamage);
                var reductionFirst = fields.ReadBool(ReductionFirstItem, DamageTypeSpec.DefaultReductionFirst);
                return SpecJsonReader.Build(
                    fields, ItemNames, () => new DamageTypeSpec(damageTypes, defaultDamageType, rounding, minimumDamage, reductionFirst));
            });
        }
    }
}
