using GameKit.Core;
using GameKit.World;

namespace Action3D.Core
{
    // 取った星が StarsNeeded 以上になると開き、体が Area に入ると To のステージへ移す扉。閉じている間は Area が壁になる。
    public sealed class DoorSpec
    {
        public DoorSpec(string id, string to, int starsNeeded, Aabb3 area)
        {
            Id = SpecLists.Id(id, nameof(id));
            To = SpecLists.Id(to, nameof(to));
            StarsNeeded = SpecGuard.NonNegative(starsNeeded, nameof(starsNeeded));
            Area = area;
        }

        public string Id { get; }

        // 入った先のステージの Id。
        public string To { get; }

        public int StarsNeeded { get; }

        public Aabb3 Area { get; }

        public bool IsOpenWith(int stars)
        {
            return stars >= StarsNeeded;
        }
    }
}
