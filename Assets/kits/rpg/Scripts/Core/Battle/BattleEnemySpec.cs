using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 行動を書かない敵、どの候補の条件にも合わない敵はたたかうだけを選ぶ。drops が無ければ何も落とさない。
    public sealed class BattleEnemySpec
    {
        public BattleEnemySpec(string enemyId, IReadOnlyList<EnemyActionSpec> actions = null, LootTable drops = null, IReadOnlyList<ElementRate> elementRates = null)
        {
            EnemyId = SpecLists.Id(enemyId, nameof(enemyId));
            Actions = ContentGuard.List(actions, nameof(actions));
            Drops = drops;
            ElementRates = BattleSpecParts.Rates(elementRates, nameof(elementRates));
        }

        public string EnemyId { get; }

        public IReadOnlyList<EnemyActionSpec> Actions { get; }

        public LootTable Drops { get; }

        public IReadOnlyList<ElementRate> ElementRates { get; }
    }
}
