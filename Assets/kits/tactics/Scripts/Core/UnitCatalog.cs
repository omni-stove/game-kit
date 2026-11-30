using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Tactics.Core
{
    public sealed class UnitCatalog
    {
        public const string SwordsmanId = "swordsman";
        public const string LancerId = "lancer";
        public const string ArcherId = "archer";
        public const string ArmorId = "armor";

        private readonly Dictionary<string, UnitSpec> _byId = new Dictionary<string, UnitSpec>(StringComparer.Ordinal);

        public static readonly UnitCatalog Default = new UnitCatalog(new[]
        {
            new UnitSpec(
                SwordsmanId,
                nameKey: "tactics.unit.swordsman",
                visualId: "unit.swordsman",
                maxHealth: 20,
                move: 5,
                attack: 8,
                defense: 3,
                minRange: 1,
                maxRange: 1,
                aiId: AiCatalog.AggressiveId),
            new UnitSpec(
                LancerId,
                nameKey: "tactics.unit.lancer",
                visualId: "unit.lancer",
                maxHealth: 22,
                move: 4,
                attack: 9,
                defense: 4,
                minRange: 1,
                maxRange: 1,
                aiId: AiCatalog.AggressiveId),
            new UnitSpec(
                ArcherId,
                nameKey: "tactics.unit.archer",
                visualId: "unit.archer",
                maxHealth: 16,
                move: 4,
                attack: 7,
                defense: 1,
                minRange: 2,
                maxRange: 2,
                aiId: AiCatalog.DefensiveId),
            new UnitSpec(
                ArmorId,
                nameKey: "tactics.unit.armor",
                visualId: "unit.armor",
                maxHealth: 28,
                move: 3,
                attack: 10,
                defense: 7,
                minRange: 1,
                maxRange: 1,
                aiId: AiCatalog.DefensiveId),
        });

        public UnitCatalog(IEnumerable<UnitSpec> kinds)
        {
            if (kinds == null)
            {
                throw new ArgumentNullException(nameof(kinds));
            }

            var list = new List<UnitSpec>();
            foreach (var kind in kinds)
            {
                if (kind == null)
                {
                    throw new ArgumentException("kinds must not contain null", nameof(kinds));
                }

                if (!_byId.TryAdd(kind.Id, kind))
                {
                    throw new ArgumentException("unit id '" + kind.Id + "' is used by more than one kind", nameof(kinds));
                }

                list.Add(kind);
            }

            Kinds = new ReadOnlyCollection<UnitSpec>(list);
        }

        public IReadOnlyList<UnitSpec> Kinds { get; }

        public bool Contains(string id)
        {
            return id != null && _byId.ContainsKey(id);
        }

        public UnitSpec Find(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (!_byId.TryGetValue(id, out var kind))
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "no unit kind with this id");
            }

            return kind;
        }
    }
}
