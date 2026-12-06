using System;
using System.Collections.Generic;

namespace Rts.Core
{
    // マップが他のファイルの一覧と合うか (Id が一覧にあるか、置いた場所の地形に置けるか、建物どうしが重ならないか) を確かめる。
    // MapsJson はこれを読んだ時点でファイル名と場所を添えて断るのに使い、Content はコードで組んだ内容を同じ決まりで確かめるのに使う。
    public static class MapCheck
    {
        // 合わなければ、マップの中の項目のパスと誤りを返す。合えば null。
        public static Problem Find(
            MapSpec map,
            Catalog<TerrainSpec> terrain,
            Catalog<FactionSpec> factions,
            Catalog<ResourceSpec> resources,
            Catalog<UnitSpec> units,
            Catalog<BuildingSpec> buildings)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            _ = terrain ?? throw new ArgumentNullException(nameof(terrain));
            _ = factions ?? throw new ArgumentNullException(nameof(factions));
            _ = resources ?? throw new ArgumentNullException(nameof(resources));
            _ = units ?? throw new ArgumentNullException(nameof(units));
            _ = buildings ?? throw new ArgumentNullException(nameof(buildings));

            foreach (var entry in map.Legend)
            {
                if (!terrain.Contains(entry.Value))
                {
                    return new Problem(MapSpec.LegendPath(entry.Key), Unknown(entry.Value, terrain));
                }
            }

            var footprints = new List<(Cell Origin, BuildingSpec Spec, string Path)>();
            for (var s = 0; s < map.Starts.Count; s++)
            {
                var start = map.Starts[s];
                var startPath = MapSpec.ElementPath(MapsJson.StartsItem, s);
                if (!factions.Contains(start.FactionId))
                {
                    return new Problem(startPath + "." + MapsJson.FactionIdItem, Unknown(start.FactionId, factions));
                }

                for (var i = 0; i < start.Buildings.Count; i++)
                {
                    var placement = start.Buildings[i];
                    var path = startPath + "." + MapSpec.ElementPath(MapsJson.BuildingsItem, i);
                    if (!buildings.TryFind(placement.TypeId, out var spec))
                    {
                        return new Problem(path + "." + MapsJson.BuildingIdItem, Unknown(placement.TypeId, buildings));
                    }

                    var problem = CheckFootprint(map, terrain, placement.Cell, spec, path + "." + RtsJson.CellItem);
                    if (problem != null)
                    {
                        return problem;
                    }

                    foreach (var other in footprints)
                    {
                        if (Overlaps(other.Origin, other.Spec, placement.Cell, spec))
                        {
                            return new Problem(path + "." + RtsJson.CellItem, "the building overlaps the one at " + other.Path);
                        }
                    }

                    footprints.Add((placement.Cell, spec, path));
                }
            }

            for (var s = 0; s < map.Starts.Count; s++)
            {
                var start = map.Starts[s];
                var startPath = MapSpec.ElementPath(MapsJson.StartsItem, s);
                for (var i = 0; i < start.Units.Count; i++)
                {
                    var placement = start.Units[i];
                    var path = startPath + "." + MapSpec.ElementPath(MapsJson.UnitsItem, i);
                    if (!units.Contains(placement.TypeId))
                    {
                        return new Problem(path + "." + MapsJson.UnitIdItem, Unknown(placement.TypeId, units));
                    }

                    var ground = terrain.Find(map.TerrainIdAt(placement.Cell));
                    if (!ground.Passable)
                    {
                        return new Problem(path + "." + RtsJson.CellItem, "the unit stands at " + placement.Cell + " on terrain '" + ground.Id + "', which cannot be passed");
                    }

                    var covering = Covering(footprints, placement.Cell);
                    if (covering != null)
                    {
                        return new Problem(path + "." + RtsJson.CellItem, "the unit stands at " + placement.Cell + " inside the building at " + covering);
                    }
                }
            }

            for (var i = 0; i < map.Sites.Count; i++)
            {
                var site = map.Sites[i];
                var path = MapSpec.ElementPath(MapsJson.SitesItem, i);
                if (!resources.Contains(site.ResourceId))
                {
                    return new Problem(path + "." + MapsJson.ResourceIdItem, Unknown(site.ResourceId, resources));
                }

                var covering = Covering(footprints, site.Cell);
                if (covering != null)
                {
                    return new Problem(path + "." + RtsJson.CellItem, "the site at " + site.Cell + " is inside the building at " + covering);
                }
            }

            return null;
        }

        private static Problem CheckFootprint(MapSpec map, Catalog<TerrainSpec> terrain, Cell origin, BuildingSpec spec, string path)
        {
            for (var y = origin.Y; y < origin.Y + spec.Height; y++)
            {
                for (var x = origin.X; x < origin.X + spec.Width; x++)
                {
                    var cell = new Cell(x, y);
                    if (!map.Contains(cell))
                    {
                        return new Problem(path, "the building '" + spec.Id + "' at " + origin + " reaches " + cell + ", outside the map");
                    }

                    var ground = terrain.Find(map.TerrainIdAt(cell));
                    if (!ground.Buildable)
                    {
                        return new Problem(path, "the building '" + spec.Id + "' at " + origin + " covers " + cell + " on terrain '" + ground.Id + "', which cannot be built on");
                    }
                }
            }

            return null;
        }

        private static bool Overlaps(Cell a, BuildingSpec aSpec, Cell b, BuildingSpec bSpec)
        {
            return a.X < b.X + bSpec.Width && b.X < a.X + aSpec.Width && a.Y < b.Y + bSpec.Height && b.Y < a.Y + aSpec.Height;
        }

        private static string Covering(List<(Cell Origin, BuildingSpec Spec, string Path)> footprints, Cell cell)
        {
            foreach (var footprint in footprints)
            {
                if (footprint.Spec.Covers(footprint.Origin, cell))
                {
                    return footprint.Path;
                }
            }

            return null;
        }

        private static string Unknown<T>(string id, Catalog<T> catalog)
            where T : class
        {
            return "'" + id + "' is not in the " + catalog.What + " (known: " + string.Join(", ", RtsJson.IdsOf(catalog)) + ")";
        }

        public sealed class Problem
        {
            public Problem(string path, string message)
            {
                Path = path;
                Message = message;
            }

            // マップの要素の中の項目のパス (starts[0].units[1].cell など)。
            public string Path { get; }

            public string Message { get; }
        }
    }
}
