using System.Collections.Generic;
using GameKit.Core;

namespace Shooter.Core
{
    public static class KillStatJson
    {
        public const string ResourcePath = "Tuning/kill-stats";

        public const string MeleeWeaponIdsItem = "meleeWeaponIds";

        private const string _kind = "kill stat JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { MeleeWeaponIdsItem };

        public static KillStatSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var meleeWeaponIds = SpecJsonReader.ReadStrings(fields, MeleeWeaponIdsItem);
                return SpecJsonReader.Build(fields, ItemNames, () => new KillStatSpec(meleeWeaponIds));
            });
        }
    }
}
