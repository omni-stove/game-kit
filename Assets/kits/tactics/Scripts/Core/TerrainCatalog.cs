using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Tactics.Core
{
    public sealed class TerrainCatalog
    {
        public const string PlainId = "plain";
        public const string ForestId = "forest";
        public const string MountainId = "mountain";
        public const string WaterId = "water";
        public const string WallId = "wall";

        private readonly IdTable<TerrainSpec> _table;

        public static readonly TerrainCatalog Default = new TerrainCatalog(new[]
        {
            new TerrainSpec(PlainId, moveCost: 1, passable: true, defense: 0, visualId: "terrain.plain"),
            new TerrainSpec(ForestId, moveCost: 2, passable: true, defense: 1, visualId: "terrain.forest"),
            new TerrainSpec(MountainId, moveCost: 3, passable: true, defense: 2, visualId: "terrain.mountain"),
            new TerrainSpec(WaterId, moveCost: 1, passable: false, defense: 0, visualId: "terrain.water"),
            new TerrainSpec(WallId, moveCost: 1, passable: false, defense: 0, visualId: "terrain.wall"),
        });

        // 空の一覧も受ける。地図が使う地形が無いことは、ファイルをまたいで Content が断る。
        public TerrainCatalog(IEnumerable<TerrainSpec> terrain)
        {
            if (terrain == null)
            {
                throw new ArgumentNullException(nameof(terrain));
            }

            _table = new IdTable<TerrainSpec>(new List<TerrainSpec>(terrain), kind => kind.Id, "terrain", allowEmpty: true);
        }

        public IReadOnlyList<TerrainSpec> Terrain => _table.Items;

        public bool Contains(string id)
        {
            return _table.Contains(id);
        }

        public TerrainSpec Find(string id)
        {
            return _table.Find(id);
        }
    }
}
