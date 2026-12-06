using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Platformer.Core
{
    public static class AbilityJson
    {
        public const string AbilitiesItem = "abilities";

        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string VisualIdItem = "visualId";

        private const string _kind = "platformer abilities JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { AbilitiesItem };

        public static IReadOnlyList<string> AbilityItemNames { get; } = new[] { IdItem, NameKeyItem, VisualIdItem };

        // abilities を書かなければ既定の能力を使う。空の配列は「能力無し」と読み、取得物を置かないマップだけで遊ぶ。
        public static AbilityCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var abilities = SpecJsonReader.ReadList(fields, AbilitiesItem, AbilityItemNames, entry => new AbilitySpec(
                    SpecJsonReader.RequireText(entry, IdItem),
                    entry.ReadString(NameKeyItem, null),
                    entry.ReadString(VisualIdItem, null)));
                if (abilities == null)
                {
                    return AbilityCatalog.Default;
                }

                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < abilities.Count; i++)
                {
                    if (!ids.Add(abilities[i].Id))
                    {
                        throw fields.Rejected(fields.ElementPath(AbilitiesItem, i) + "." + IdItem, "id '" + abilities[i].Id + "' is used by more than one ability");
                    }
                }

                return new AbilityCatalog(abilities);
            });
        }
    }
}
