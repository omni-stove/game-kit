using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Platformer.Core
{
    public sealed class AbilityCatalog
    {
        public const string DashId = AbilitySet.Dash;
        public const string DoubleJumpId = AbilitySet.DoubleJump;
        public const string WallJumpId = AbilitySet.WallJump;

        private readonly IdTable<AbilitySpec> _table;

        // 空を許すのは、JSON の空の配列を「能力無し」と読み、取得物を置かないマップだけで遊べるようにするため。
        public AbilityCatalog(IEnumerable<AbilitySpec> abilities)
        {
            if (abilities == null)
            {
                throw new ArgumentNullException(nameof(abilities));
            }

            _table = new IdTable<AbilitySpec>(new List<AbilitySpec>(abilities), ability => ability.Id, "abilities", true);
        }

        public static AbilityCatalog Default { get; } = new AbilityCatalog(new[]
        {
            new AbilitySpec(DashId, "platformer.ability.dash", "ability.dash"),
            new AbilitySpec(DoubleJumpId, "platformer.ability.double-jump", "ability.double-jump"),
            new AbilitySpec(WallJumpId, "platformer.ability.wall-jump", "ability.wall-jump"),
        });

        public IReadOnlyList<AbilitySpec> Abilities => _table.Items;

        public bool Contains(string id)
        {
            return _table.Contains(id);
        }

        // IdTable.Find のように投げないのは、見た目を選ぶ所が一覧に無い能力を null で受けて仮の形にするため。
        public AbilitySpec Find(string id)
        {
            return _table.TryFind(id, out var ability) ? ability : null;
        }
    }
}
