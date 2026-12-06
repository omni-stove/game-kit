using GameKit.Core;

namespace Rpg.Core
{
    public sealed class FieldTroopWeight
    {
        public const int DefaultWeight = 1;

        public FieldTroopWeight(string troopId, int weight = DefaultWeight)
        {
            TroopId = SpecLists.Id(troopId, nameof(troopId));
            Weight = SpecGuard.AtLeast(weight, 1, nameof(weight));
        }

        public string TroopId { get; }

        public int Weight { get; }
    }
}
