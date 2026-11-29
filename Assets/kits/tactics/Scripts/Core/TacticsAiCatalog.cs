using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Tactics.Core
{
    public sealed class TacticsAiCatalog
    {
        public const string AggressiveId = "aggressive";
        public const string DefensiveId = "defensive";

        private readonly Dictionary<string, TacticsAiSpec> _byId = new Dictionary<string, TacticsAiSpec>(StringComparer.Ordinal);

        public static readonly TacticsAiCatalog Default = new TacticsAiCatalog(new[]
        {
            new TacticsAiSpec(AggressiveId, damageWeight: 1f, killWeight: 10f, dangerWeight: 0.2f, approachWeight: 1f, waitUntilInRange: false),
            new TacticsAiSpec(DefensiveId, damageWeight: 1f, killWeight: 8f, dangerWeight: 1.5f, approachWeight: 0.3f, waitUntilInRange: true),
        });

        public TacticsAiCatalog(IEnumerable<TacticsAiSpec> profiles)
        {
            if (profiles == null)
            {
                throw new ArgumentNullException(nameof(profiles));
            }

            var list = new List<TacticsAiSpec>();
            foreach (var profile in profiles)
            {
                if (profile == null)
                {
                    throw new ArgumentException("profiles must not contain null", nameof(profiles));
                }

                if (!_byId.TryAdd(profile.Id, profile))
                {
                    throw new ArgumentException("ai id '" + profile.Id + "' is used by more than one profile", nameof(profiles));
                }

                list.Add(profile);
            }

            Profiles = new ReadOnlyCollection<TacticsAiSpec>(list);
        }

        public IReadOnlyList<TacticsAiSpec> Profiles { get; }

        public bool Contains(string id)
        {
            return id != null && _byId.ContainsKey(id);
        }

        public TacticsAiSpec Find(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (!_byId.TryGetValue(id, out var profile))
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "no ai profile with this id");
            }

            return profile;
        }
    }
}
