using GameKit.Core;

namespace Rpg.Core
{
    // 踏むと、行き先のマップの入口に移る。
    public sealed class FieldExitSpec
    {
        public FieldExitSpec(string id, int x, int y, string toMapId, string toEntranceId)
        {
            Id = SpecLists.Id(id, nameof(id));
            X = x;
            Y = y;
            ToMapId = SpecLists.Id(toMapId, nameof(toMapId));
            ToEntranceId = SpecLists.Id(toEntranceId, nameof(toEntranceId));
        }

        public string Id { get; }

        public int X { get; }

        public int Y { get; }

        public string ToMapId { get; }

        public string ToEntranceId { get; }
    }
}
