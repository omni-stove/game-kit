using GameKit.Core;

namespace Rpg.Core
{
    // facing を書かなければ、出口を踏んだときの向きのまま入る。
    public sealed class FieldEntranceSpec
    {
        public FieldEntranceSpec(string id, int x, int y, FieldDirection? facing = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            X = x;
            Y = y;
            Facing = facing.HasValue ? SpecGuard.Defined(facing.Value, nameof(facing)) : (FieldDirection?)null;
        }

        public string Id { get; }

        public int X { get; }

        public int Y { get; }

        public FieldDirection? Facing { get; }
    }
}
