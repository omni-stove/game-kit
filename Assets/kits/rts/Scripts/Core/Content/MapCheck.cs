using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Navigation;

namespace Rts.Core
{
    // マップが他のファイルの一覧と合うか (Id が一覧にあるか、置いた場所の地形に置けるか、建物どうしが重ならないか) を確かめる。
    // MapsJson はこれを読んだ時点でファイル名と場所を添えて断るのに使い、Content はコードで組んだ内容を同じ決まりで確かめるのに使う。
    public static class MapCheck
    {
        // 誤りの File に入れる、マップの呼び名。
        public const string File = "maps";

        // 合わなければ、マップの中の項目のパス (Item。starts[0].units[1].cell など) と誤り (Problem) を返す。合えば null。
        public static ContentReferenceProblem Find(
            MapSpec map,
            IdTable<TerrainSpec> terrain,
            IdTable<FactionSpec> factions,
            IdTable<ResourceSpec> resources,
            IdTable<UnitSpec> units,
            IdTable<BuildingSpec> buildings)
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
                    return Problem(MapSpec.LegendPath(entry.Key), RtsJson.Unknown(entry.Value, terrain));
                }
            }

            var footprints = new List<(Cell Origin, BuildingSpec Spec, string Path)>();
            for (var s = 0; s < map.Starts.Count; s++)
            {
                var start = map.Starts[s];
                var startPath = MapSpec.ElementPath(MapsJson.StartsItem, s);
                if (!factions.Contains(start.FactionId))
                {
                    return Problem(startPath + "." + MapsJson.FactionIdItem, RtsJson.Unknown(start.FactionId, factions));
                }

                for (var i = 0; i < start.Buildings.Count; i++)
                {
                    var placement = start.Buildings[i];
                    var path = startPath + "." + MapSpec.ElementPath(MapsJson.BuildingsItem, i);
                    if (!buildings.TryFind(placement.TypeId, out var spec))
                    {
                        return Problem(path + "." + MapsJson.BuildingIdItem, RtsJson.Unknown(placement.TypeId, buildings));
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
                            return Problem(path + "." + RtsJson.CellItem, "the building overlaps the one at " + other.Path);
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
                        return Problem(path + "." + MapsJson.UnitIdItem, RtsJson.Unknown(placement.TypeId, units));
                    }

                    var ground = terrain.Find(map.TerrainIdAt(placement.Cell));
                    if (!ground.Passable)
                    {
                        return Problem(path + "." + RtsJson.CellItem, "the unit stands at " + placement.Cell + " on terrain '" + ground.Id + "', which cannot be passed");
                    }

                    var covering = Covering(footprints, placement.Cell);
                    if (covering != null)
                    {
                        return Problem(path + "." + RtsJson.CellItem, "the unit stands at " + placement.Cell + " inside the building at " + covering);
                    }
                }
            }

            for (var i = 0; i < map.Sites.Count; i++)
            {
                var site = map.Sites[i];
                var path = MapSpec.ElementPath(MapsJson.SitesItem, i);
                if (!resources.Contains(site.ResourceId))
                {
                    return Problem(path + "." + MapsJson.ResourceIdItem, RtsJson.Unknown(site.ResourceId, resources));
                }

                var covering = Covering(footprints, site.Cell);
                if (covering != null)
                {
                    return Problem(path + "." + RtsJson.CellItem, "the site at " + site.Cell + " is inside the building at " + covering);
                }
            }

            return null;
        }

        private static ContentReferenceProblem CheckFootprint(MapSpec map, IdTable<TerrainSpec> terrain, Cell origin, BuildingSpec spec, string path)
        {
            for (var y = origin.Y; y < origin.Y + spec.Height; y++)
            {
                for (var x = origin.X; x < origin.X + spec.Width; x++)
                {
                    var cell = new Cell(x, y);
                    if (!map.Contains(cell))
                    {
                        return Problem(path, "the building '" + spec.Id + "' at " + origin + " reaches " + cell + ", outside the map");
                    }

                    var ground = terrain.Find(map.TerrainIdAt(cell));
                    if (!ground.Buildable)
                    {
                        return Problem(path, "the building '" + spec.Id + "' at " + origin + " covers " + cell + " on terrain '" + ground.Id + "', which cannot be built on");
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

        private static ContentReferenceProblem Problem(string path, string message)
        {
            return new ContentReferenceProblem(File, path, message);
        }
    }
}
