using System;
using GameKit.Core;

namespace Rpg.Core
{
    // スキルと道具の戦闘での効き目。内容の skills と items は戦闘の外でも使う一覧なので、効き目は Id で引いて別に持つ。
    public sealed class BattleUseSpec
    {
        public BattleUseSpec(string id, BattleEffectSpec effect)
        {
            Id = SpecLists.Id(id, nameof(id));
            Effect = effect ?? throw new ArgumentNullException(nameof(effect));
        }

        public string Id { get; }

        public BattleEffectSpec Effect { get; }
    }
}
