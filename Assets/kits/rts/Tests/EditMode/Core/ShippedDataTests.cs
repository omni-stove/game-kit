using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    // キットの Resources/Rts の JSON が読めて、コードの既定値と同じ中身かを確かめる。既定値はコードにだけ置き、JSON はその写しとして
    // ゲームが書き換える元にするので、両者がずれると「JSON を消したら動きが変わる」ことになるため。
    public sealed class ShippedDataTests
    {
        [Test]
        public void TheShippedFilesReadWithoutProblems()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(
                Shipped("rules"), Shipped("factions"), Shipped("terrain"), Shipped("resources"), Shipped("units"), Shipped("buildings"), Shipped("maps"),
                DefeatKinds.Standard(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default));
        }

        [Test]
        public void TheShippedRulesMatchTheDefaults()
        {
            var rules = RulesJson.Parse(
                Text("rules"), "rules.json", ResourceSpec.Defaults, UnitSpec.Defaults, BuildingSpec.Defaults, DefeatKinds.Standard());
            var expected = RulesSpec.Default;

            Assert.That(rules, Is.Not.SameAs(expected));
            Assert.That(rules.TicksPerSecond, Is.EqualTo(expected.TicksPerSecond));
            Assert.That(rules.MaxCatchUpTicks, Is.EqualTo(expected.MaxCatchUpTicks));
            Assert.That(rules.StartingStock, Is.EquivalentTo(expected.StartingStock));
            Assert.That(rules.Defeat.Select(spec => spec.Kind), Is.EqualTo(expected.Defeat.Select(spec => spec.Kind)));
            Assert.That(rules.Defeat.Select(spec => string.Join(",", spec.Ids)), Is.EqualTo(expected.Defeat.Select(spec => string.Join(",", spec.Ids))));
        }

        [Test]
        public void TheShippedCatalogsMatchTheDefaults()
        {
            var factions = FactionsJson.Parse(Text("factions"), "factions.json");
            Assert.That(factions, Is.Not.SameAs(FactionSpec.Defaults));
            Assert.That(
                factions.Items.Select(f => (f.Id, f.NameKey, f.VisualId)),
                Is.EqualTo(FactionSpec.Defaults.Items.Select(f => (f.Id, f.NameKey, f.VisualId))));

            var resources = ResourcesJson.Parse(Text("resources"), "resources.json");
            Assert.That(resources, Is.Not.SameAs(ResourceSpec.Defaults));
            Assert.That(
                resources.Items.Select(r => (r.Id, r.NameKey, r.VisualId)),
                Is.EqualTo(ResourceSpec.Defaults.Items.Select(r => (r.Id, r.NameKey, r.VisualId))));

            var terrain = TerrainJson.Parse(Text("terrain"), "terrain.json");
            Assert.That(terrain, Is.Not.SameAs(TerrainSpec.Defaults));
            Assert.That(
                terrain.Items.Select(t => (t.Id, t.NameKey, t.VisualId, t.Passable, t.Buildable)),
                Is.EqualTo(TerrainSpec.Defaults.Items.Select(t => (t.Id, t.NameKey, t.VisualId, t.Passable, t.Buildable))));

            var units = UnitsJson.Parse(Text("units"), "units.json");
            Assert.That(units, Is.Not.SameAs(UnitSpec.Defaults));
            Assert.That(
                units.Items.Select(u => (u.Id, u.NameKey, u.VisualId, u.MaxHealth, u.Speed, u.Radius)),
                Is.EqualTo(UnitSpec.Defaults.Items.Select(u => (u.Id, u.NameKey, u.VisualId, u.MaxHealth, u.Speed, u.Radius))));

            var buildings = BuildingsJson.Parse(Text("buildings"), "buildings.json");
            Assert.That(buildings, Is.Not.SameAs(BuildingSpec.Defaults));
            Assert.That(
                buildings.Items.Select(b => (b.Id, b.NameKey, b.VisualId, b.MaxHealth, b.Width, b.Height, b.IsBase)),
                Is.EqualTo(BuildingSpec.Defaults.Items.Select(b => (b.Id, b.NameKey, b.VisualId, b.MaxHealth, b.Width, b.Height, b.IsBase))));
        }

        [Test]
        public void TheShippedMapsMatchTheDefaults()
        {
            var maps = MapsJson.Parse(
                Text("maps"), "maps.json", TerrainSpec.Defaults, FactionSpec.Defaults, ResourceSpec.Defaults, UnitSpec.Defaults, BuildingSpec.Defaults);

            Assert.That(maps.Select(m => m.Id), Is.EqualTo(new[] { MapSpec.DefaultId, MapSpec.FrontierId }));
            Assert.That(MapsJson.Defaults.Select(m => m.Id), Is.EqualTo(new[] { MapSpec.DefaultId, MapSpec.FrontierId }));
            for (var i = 0; i < maps.Count; i++)
            {
                AssertSameMap(maps[i], MapsJson.Defaults[i]);
            }
        }

        private static void AssertSameMap(MapSpec map, MapSpec expected)
        {
            Assert.That(map, Is.Not.SameAs(expected));
            Assert.That(map.Id, Is.EqualTo(expected.Id));
            Assert.That(map.NameKey, Is.EqualTo(expected.NameKey));
            Assert.That(map.Rows, Is.EqualTo(expected.Rows));
            Assert.That(map.Legend, Is.EquivalentTo(expected.Legend));
            Assert.That(
                map.Sites.Select(s => (s.ResourceId, s.Cell, s.Amount)),
                Is.EqualTo(expected.Sites.Select(s => (s.ResourceId, s.Cell, s.Amount))));
            Assert.That(map.Starts.Select(Describe), Is.EqualTo(expected.Starts.Select(Describe)));
            // 目印の読みは言語ごとの言葉なので JSON にだけ置き、コードの既定と比べない。
            Assert.That(
                map.Landmarks.Select(l => (l.Id, l.NameKey, l.Cell)),
                Is.EqualTo(expected.Landmarks.Select(l => (l.Id, l.NameKey, l.Cell))));
            Assert.That(map.Landmarks.Select(l => l.Reading), Has.None.Empty, map.Id);
            Assert.That(expected.Landmarks.Select(l => l.Reading), Has.All.Empty, expected.Id);
        }

        private static string Describe(StartSpec start)
        {
            return start.FactionId
                + " | " + string.Join(" ", start.Buildings.Select(p => p.TypeId + p.Cell))
                + " | " + string.Join(" ", start.Units.Select(p => p.TypeId + p.Cell));
        }

        private static ContentSource Shipped(string file)
        {
            return new ContentSource(Text(file), "Rts/" + file);
        }

        private static string Text(string file)
        {
            return File.ReadAllText(PathOf(file + ".json"));
        }

        private static string PathOf(string file)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "rts", "Resources", "Rts", file);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            throw new FileNotFoundException("the shipped " + file + " was not found above the test directory", file);
        }
    }
}
