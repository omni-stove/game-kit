using GameKit.Core;
using GameKit.Navigation;

namespace Rts.Core
{
    // 初期の拠点に置くユニットか建物の 1 つ。建物の cell は左上のマス。
    public sealed class PlacementSpec
    {
        public PlacementSpec(string typeId, Cell cell)
        {
            TypeId = SpecLists.Id(typeId, nameof(typeId));
            Cell = cell;
        }

        public string TypeId { get; }

        public Cell Cell { get; }
    }
}
