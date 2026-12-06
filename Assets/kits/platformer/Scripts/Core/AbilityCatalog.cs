using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Platformer.Core
{
    public sealed class AbilityCatalog
    {
        public const string DashId = AbilitySet.Dash;
        public const string DoubleJumpId = AbilitySet.DoubleJump;
        public const string WallJumpId = AbilitySet.WallJump;

        private readonly Dictionary<string, AbilitySpec> _byId = new Dictionary<string, AbilitySpec>(StringComparer.Ordinal);

        public AbilityCatalog(IEnumerable<AbilitySpec> abilities)
        {
            if (abilities == null)
            {
                throw new ArgumentNullException(nameof(abilities));
            }

            var list = new List<AbilitySpec>();
            foreach (var ability in abilities)
            {
                if (ability == null)
                {
                    throw new ArgumentException("abilities must not contain null", nameof(abilities));
                }

                if (!_byId.TryAdd(ability.Id, ability))
                {
                    throw new ArgumentException("ability id '" + ability.Id + "' is used by more than one ability", nameof(abilities));
                }

                list.Add(ability);
            }

            Abilities = new ReadOnlyCollection<AbilitySpec>(list);
        }

        public static AbilityCatalog Default { get; } = new AbilityCatalog(new[]
        {
            new AbilitySpec(DashId, "platformer.ability.dash", "ability.dash"),
            new AbilitySpec(DoubleJumpId, "platformer.ability.double-jump", "ability.double-jump"),
            new AbilitySpec(WallJumpId, "platformer.ability.wall-jump", "ability.wall-jump"),
        });

        public IReadOnlyList<AbilitySpec> Abilities { get; }

        public bool Contains(string id)
        {
            return id != null && _byId.ContainsKey(id);
        }

        public AbilitySpec Find(string id)
        {
            return id != null && _byId.TryGetValue(id, out var ability) ? ability : null;
        }
    }
}
