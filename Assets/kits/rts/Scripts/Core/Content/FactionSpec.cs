using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public sealed class FactionSpec
    {
        public const string BlueId = "blue";
        public const string RedId = "red";

        public FactionSpec(string id, string nameKey = null, string visualId = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
        }

        public static IdTable<FactionSpec> Defaults { get; } = Create(new[]
        {
            new FactionSpec(BlueId, "rts.faction.blue", "rts.faction.blue"),
            new FactionSpec(RedId, "rts.faction.red", "rts.faction.red"),
        });

        public string Id { get; }

        public string NameKey { get; }

        // 旗や色を差し替えられるよう、見た目は Runtime がこの Id で引く。空なら Runtime が形を作る。
        public string VisualId { get; }

        public static IdTable<FactionSpec> Create(IReadOnlyList<FactionSpec> factions)
        {
            return new IdTable<FactionSpec>(factions, faction => faction.Id, FactionsJson.FactionsItem, false);
        }
    }
}
