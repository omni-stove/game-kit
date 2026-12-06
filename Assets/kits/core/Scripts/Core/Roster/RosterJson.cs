using System.Collections.Generic;

namespace GameKit.Core
{
    public static class RosterJson
    {
        public const string ResourcePath = "Tuning/roster";

        public const string MaxMembersItem = "maxMembers";
        public const string SwapCooldownSecondsItem = "swapCooldownSeconds";
        public const string AutoSwapOnDownItem = "autoSwapOnDown";

        private const string _kind = "roster JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { MaxMembersItem, SwapCooldownSecondsItem, AutoSwapOnDownItem };

        public static RosterSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var maxMembers = fields.ReadInt(MaxMembersItem, RosterSpec.DefaultMaxMembers);
                var swapCooldownSeconds = fields.ReadFloat(SwapCooldownSecondsItem, RosterSpec.DefaultSwapCooldownSeconds);
                var autoSwapOnDown = fields.ReadBool(AutoSwapOnDownItem, RosterSpec.DefaultAutoSwapOnDown);
                return SpecJsonReader.Build(fields, ItemNames, () => new RosterSpec(maxMembers, swapCooldownSeconds, autoSwapOnDown));
            });
        }
    }
}
