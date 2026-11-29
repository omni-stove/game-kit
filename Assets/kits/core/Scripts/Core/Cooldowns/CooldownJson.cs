using System.Collections.Generic;

namespace GameKit.Core
{
    public static class CooldownJson
    {
        public const string ResourcePath = "Tuning/cooldowns";

        public const string CooldownsItem = "cooldowns";

        public const string IdItem = "id";
        public const string MaxChargesItem = "maxCharges";
        public const string ChargeSecondsItem = "chargeSeconds";
        public const string CooldownSecondsItem = "cooldownSeconds";

        private const string _kind = "cooldown JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { CooldownsItem };

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> CooldownItemNames { get; } = new[]
        {
            IdItem,
            MaxChargesItem,
            ChargeSecondsItem,
            CooldownSecondsItem,
        };

        public static IReadOnlyList<CooldownSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var cooldowns = SpecJsonReader.ReadList(fields, CooldownsItem, CooldownItemNames, ReadCooldown);
                return cooldowns == null
                    ? CooldownSpec.DefaultCooldowns
                    : SpecJsonReader.Build(fields, ItemNames, () => CooldownSpec.UniqueById(cooldowns));
            });
        }

        private static CooldownSpec ReadCooldown(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var maxCharges = entry.ReadInt(MaxChargesItem, CooldownSpec.DefaultMaxCharges);
            var chargeSeconds = entry.ReadFloat(ChargeSecondsItem, CooldownSpec.DefaultChargeSeconds);
            var cooldownSeconds = entry.ReadFloat(CooldownSecondsItem, CooldownSpec.DefaultCooldownSeconds);
            return new CooldownSpec(id, maxCharges, chargeSeconds, cooldownSeconds);
        }
    }
}
