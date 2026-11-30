using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Tactics.Core
{
    public static class AiJson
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

        // profiles を書かなければ既定のプロファイルを使う。空の配列は「プロファイル無し」と読み、種類が使う AI が無いと Content が断る。
        public static AiCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var profiles = SpecJsonReader.ReadList(fields, ProfilesItem, ProfileItemNames, ReadProfile);
                if (profiles == null)
                {
                    return AiCatalog.Default;
                }

                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < profiles.Count; i++)
                {
                    if (!ids.Add(profiles[i].Id))
                    {
                        throw fields.Rejected(fields.ElementPath(ProfilesItem, i) + "." + IdItem, "id '" + profiles[i].Id + "' is used by more than one ai profile");
                    }
                }

                return new AiCatalog(profiles);
            });
        }

        private static AiSpec ReadProfile(ServerDataJson.Fields fields)
        {
            return new AiSpec(
                SpecJsonReader.RequireText(fields, IdItem),
                fields.ReadFloat(DamageWeightItem, AiSpec.DefaultDamageWeight),
                fields.ReadFloat(KillWeightItem, AiSpec.DefaultKillWeight),
                fields.ReadFloat(DangerWeightItem, AiSpec.DefaultDangerWeight),
                fields.ReadFloat(ApproachWeightItem, AiSpec.DefaultApproachWeight),
                fields.ReadBool(WaitUntilInRangeItem, AiSpec.DefaultWaitUntilInRange));
        }
    }
}
