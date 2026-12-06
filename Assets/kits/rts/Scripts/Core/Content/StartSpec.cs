using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // 1 つの陣営が試合を始めるときの建物とユニット。マップに書いた陣営だけが試合に出る。
    public sealed class StartSpec
    {
        public StartSpec(string factionId, IReadOnlyList<PlacementSpec> buildings, IReadOnlyList<PlacementSpec> units)
        {
            FactionId = SpecLists.Id(factionId, nameof(factionId));
            Buildings = Copy(buildings, nameof(buildings));
            Units = Copy(units, nameof(units));

            // 何も持たずに始めると、始めた刻みで負けが決まってしまう。
            if (Buildings.Count == 0 && Units.Count == 0)
            {
                throw new ArgumentException("the start of '" + FactionId + "' must place at least one building or unit", nameof(buildings));
            }
        }

        public string FactionId { get; }

        public IReadOnlyList<PlacementSpec> Buildings { get; }

        public IReadOnlyList<PlacementSpec> Units { get; }

        private static System.Collections.ObjectModel.ReadOnlyCollection<PlacementSpec> Copy(IReadOnlyList<PlacementSpec> items, string paramName)
        {
            var list = new List<PlacementSpec>();
            foreach (var item in items ?? Array.Empty<PlacementSpec>())
            {
                list.Add(item ?? throw new ArgumentException(paramName + " must not contain null", paramName));
            }

            return list.AsReadOnly();
        }
    }
}
