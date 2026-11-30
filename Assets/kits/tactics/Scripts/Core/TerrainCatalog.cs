using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Tactics.Core
{
    public sealed class TerrainCatalog
    {
        public const string PlainId = "plain";
        public const string ForestId = "forest";
        public const string MountainId = "mountain";
        public const string WaterId = "water";
        public const string WallId = "wall";

        private readonly Dictionary<string, TerrainSpec> _byId = new Dictionary<string, TerrainSpec>(StringComparer.Ordinal);

        public static readonly TerrainCatalog Default = new TerrainCatalog(new[]
        {
            new TerrainSpec(PlainId, moveCost: 1, passable: true, defense: 0, visualId: "terrain.plain"),
            new TerrainSpec(ForestId, moveCost: 2, passable: true, defense: 1, visualId: "terrain.forest"),
            new TerrainSpec(MountainId, moveCost: 3, passable: true, defense: 2, visualId: "terrain.mountain"),
            new TerrainSpec(WaterId, moveCost: 1, passable: false, defense: 0, visualId: "terrain.water"),
            new TerrainSpec(WallId, moveCost: 1, passable: false, defense: 0, visualId: "terrain.wall"),
        });

        public TerrainCatalog(IEnumerable<TerrainSpec> terrain)
        {
            if (terrain == null)
            {
                throw new ArgumentNullException(nameof(terrain));
            }

            var list = new List<TerrainSpec>();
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

            Terrain = new ReadOnlyCollection<TerrainSpec>(list);
        }

        public IReadOnlyList<TerrainSpec> Terrain { get; }

        public bool Contains(string id)
        {
            return id != null && _byId.ContainsKey(id);
        }

        public TerrainSpec Find(string id)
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
