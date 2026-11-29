using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Tactics.Core
{
    public static class TacticsAiJson
    {
        public const string ProfilesItem = "profiles";

        public const string IdItem = "id";
        public const string DamageWeightItem = "damageWeight";
        public const string KillWeightItem = "killWeight";
        public const string DangerWeightItem = "dangerWeight";
        public const string ApproachWeightItem = "approachWeight";
        public const string WaitUntilInRangeItem = "waitUntilInRange";

        private const string _kind = "tactics ai JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { ProfilesItem };

        public static IReadOnlyList<string> ProfileItemNames { get; } = new[]
        {
            IdItem, DamageWeightItem, KillWeightItem, DangerWeightItem, ApproachWeightItem, WaitUntilInRangeItem,
        };

        // profiles を書かなければ既定のプロファイルを使う。空の配列は「プロファイル無し」と読み、種類が使う AI が無いと TacticsContent が断る。
        public static TacticsAiCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var profiles = SpecJsonReader.ReadList(fields, ProfilesItem, ProfileItemNames, ReadProfile);
                if (profiles == null)
                {
                    return TacticsAiCatalog.Default;
                }

                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < profiles.Count; i++)
                {
                    if (!ids.Add(profiles[i].Id))
                    {
                        throw fields.Rejected(fields.ElementPath(ProfilesItem, i) + "." + IdItem, "id '" + profiles[i].Id + "' is used by more than one ai profile");
                    }
                }

                return new TacticsAiCatalog(profiles);
            });
        }

        private static TacticsAiSpec ReadProfile(ServerDataJson.Fields fields)
        {
            return new TacticsAiSpec(
                SpecJsonReader.RequireText(fields, IdItem),
                fields.ReadFloat(DamageWeightItem, TacticsAiSpec.DefaultDamageWeight),
                fields.ReadFloat(KillWeightItem, TacticsAiSpec.DefaultKillWeight),
                fields.ReadFloat(DangerWeightItem, TacticsAiSpec.DefaultDangerWeight),
                fields.ReadFloat(ApproachWeightItem, TacticsAiSpec.DefaultApproachWeight),
                fields.ReadBool(WaitUntilInRangeItem, TacticsAiSpec.DefaultWaitUntilInRange));
        }
    }
}
