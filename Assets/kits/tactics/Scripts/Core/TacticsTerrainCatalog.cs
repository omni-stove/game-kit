using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Tactics.Core
{
    public sealed class TacticsTerrainCatalog
    {
        public const string PlainId = "plain";
        public const string ForestId = "forest";
        public const string MountainId = "mountain";
        public const string WaterId = "water";
        public const string WallId = "wall";

        private readonly Dictionary<string, TacticsTerrainSpec> _byId = new Dictionary<string, TacticsTerrainSpec>(StringComparer.Ordinal);

        public static readonly TacticsTerrainCatalog Default = new TacticsTerrainCatalog(new[]
        {
            new TacticsTerrainSpec(PlainId, moveCost: 1, passable: true, defense: 0, visualId: "terrain.plain"),
            new TacticsTerrainSpec(ForestId, moveCost: 2, passable: true, defense: 1, visualId: "terrain.forest"),
            new TacticsTerrainSpec(MountainId, moveCost: 3, passable: true, defense: 2, visualId: "terrain.mountain"),
            new TacticsTerrainSpec(WaterId, moveCost: 1, passable: false, defense: 0, visualId: "terrain.water"),
            new TacticsTerrainSpec(WallId, moveCost: 1, passable: false, defense: 0, visualId: "terrain.wall"),
        });

        public TacticsTerrainCatalog(IEnumerable<TacticsTerrainSpec> terrain)
        {
            if (terrain == null)
            {
                throw new ArgumentNullException(nameof(terrain));
            }

            var list = new List<TacticsTerrainSpec>();
            foreach (var kind in terrain)
            {
                if (kind == null)
                {
                    throw new ArgumentException("terrain must not contain null", nameof(terrain));
                }

                if (!_byId.TryAdd(kind.Id, kind))
                {
                    throw new ArgumentException("terrain id '" + kind.Id + "' is used by more than one kind", nameof(terrain));
                }

                list.Add(kind);
            }

            Terrain = new ReadOnlyCollection<TacticsTerrainSpec>(list);
        }

        public IReadOnlyList<TacticsTerrainSpec> Terrain { get; }

        public bool Contains(string id)
        {
            return id != null && _byId.ContainsKey(id);
        }

        public TacticsTerrainSpec Find(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (!_byId.TryGetValue(id, out var kind))
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "no terrain with this id");
            }

            return kind;
        }
    }
}
