using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 地形や配置はフィールドの描き手が visualId から引くので、ここではそのマップで出会う敵の群れだけを持つ。
    public sealed class MapSpec
    {
        public MapSpec(string id, string nameKey = null, string visualId = null, IReadOnlyList<string> troopIds = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            TroopIds = ContentGuard.Ids(troopIds, false, nameof(troopIds));
        }

        public string Id { get; }

        public string NameKey { get; }

        public string VisualId { get; }

        public IReadOnlyList<string> TroopIds { get; }
    }
}
