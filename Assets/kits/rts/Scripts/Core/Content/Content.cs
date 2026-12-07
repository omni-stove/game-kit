using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Rts.Core
{
    // 別々の JSON から読んだルール・陣営・地形・資源・ユニット・建物・マップを 1 つにまとめ、ファイルをまたぐ参照を遊び始める前に確かめる。
    // JSON から読んだものは各 *Json が場所を添えて断り済みで、ここではコードで組んだ内容を同じ決まりで確かめる。
    public sealed class Content
    {
        private readonly Dictionary<string, MapSpec> _maps = new Dictionary<string, MapSpec>(StringComparer.Ordinal);

        public Content(
            RulesSpec rules,
            IdTable<FactionSpec> factions,
            IdTable<TerrainSpec> terrain,
            IdTable<ResourceSpec> resources,
            IdTable<UnitSpec> units,
            IdTable<BuildingSpec> buildings,
            IReadOnlyList<MapSpec> maps)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            Factions = factions ?? throw new ArgumentNullException(nameof(factions));
            Terrain = terrain ?? throw new ArgumentNullException(nameof(terrain));
            Resources = resources ?? throw new ArgumentNullException(nameof(resources));
            Units = units ?? throw new ArgumentNullException(nameof(units));
            Buildings = buildings ?? throw new ArgumentNullException(nameof(buildings));
            if (maps == null)
            {
                throw new ArgumentNullException(nameof(maps));
            }

            foreach (var entry in rules.StartingStock)
            {
                if (!resources.Contains(entry.Key))
                {
                    throw new ArgumentException("rules startingStock names the resource '" + entry.Key + "', which is not in the resources", nameof(rules));
                }
            }

            foreach (var condition in rules.Defeat)
            {
                foreach (var id in condition.Ids)
                {
                    if (!units.Contains(id) && !buildings.Contains(id))
                    {
                        throw new ArgumentException(
                            "rules defeat '" + condition.Kind + "' names '" + id + "', which is in neither the units nor the buildings", nameof(rules));
                    }
                }
            }

            if (maps.Count == 0)
            {
                throw new ArgumentException("maps must list at least one map", nameof(maps));
            }

            var list = new List<MapSpec>(maps.Count);
            foreach (var map in maps)
            {
                if (map == null)
                {
                    throw new ArgumentException("maps must not contain null", nameof(maps));
                }

                if (!_maps.TryAdd(map.Id, map))
                {
                    throw new ArgumentException("map id '" + map.Id + "' is used by more than one map", nameof(maps));
                }

                var problem = MapCheck.Find(map, terrain, factions, resources, units, buildings);
                if (problem != null)
                {
                    throw new ArgumentException("map '" + map.Id + "' " + problem.Item + ": " + problem.Problem, nameof(maps));
                }

                list.Add(map);
            }

            Maps = new ReadOnlyCollection<MapSpec>(list);
        }

        public static Content Default { get; } = new Content(
            RulesSpec.Default,
            FactionSpec.Defaults,
            TerrainSpec.Defaults,
            ResourceSpec.Defaults,
            UnitSpec.Defaults,
            BuildingSpec.Defaults,
            MapsJson.Defaults);

        public RulesSpec Rules { get; }

        public IdTable<FactionSpec> Factions { get; }

        public IdTable<TerrainSpec> Terrain { get; }

        public IdTable<ResourceSpec> Resources { get; }

        public IdTable<UnitSpec> Units { get; }

        public IdTable<BuildingSpec> Buildings { get; }

        public IReadOnlyList<MapSpec> Maps { get; }

        public bool HasMap(string id)
        {
            return id != null && _maps.ContainsKey(id);
        }

        public MapSpec FindMap(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (!_maps.TryGetValue(id, out var map))
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "no map with this id");
            }

            return map;
        }
    }
}
