using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    // キットの Resources/Tactics の JSON が読めて、コードの既定値と同じ中身かを確かめる。既定値はコードにだけ置き、JSON はその写しとして
    // ゲームが書き換える元にするので、両者がずれると「JSON を消したら遊びが変わる」ことになるため。
    public sealed class ShippedDataTests
    {
        [Test]
        public void TheShippedFilesReadWithoutProblems()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(Source("rules.json"), Source("terrain.json"), Source("units.json"), Source("ai.json"), Source("map.json"), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default), "the files were read, not replaced by the defaults");
        }

        [Test]
        public void TheShippedRulesMatchTheDefaults()
        {
            var rules = RulesJson.Parse(File.ReadAllText(PathOf("rules.json")), "rules.json");
            var expected = RulesSpec.Default;

            Assert.That(rules.MinDamage, Is.EqualTo(expected.MinDamage));
            Assert.That(rules.AttackRatio, Is.EqualTo(expected.AttackRatio));
            Assert.That(rules.DefenseRatio, Is.EqualTo(expected.DefenseRatio));
            Assert.That(rules.DamageRounding, Is.EqualTo(expected.DamageRounding));
            Assert.That(rules.CounterAttack, Is.EqualTo(expected.CounterAttack));
            Assert.That(rules.CounterMultiplier, Is.EqualTo(expected.CounterMultiplier));
            Assert.That(rules.TurnLimit, Is.EqualTo(expected.TurnLimit));
            Assert.That(rules.AutoEndTurn, Is.EqualTo(expected.AutoEndTurn));
            Assert.That(rules.EnemyStepSeconds, Is.EqualTo(expected.EnemyStepSeconds));
            Assert.That(rules.UnitMoveSpeed, Is.EqualTo(expected.UnitMoveSpeed));
            Assert.That(rules.CursorRepeatDelaySeconds, Is.EqualTo(expected.CursorRepeatDelaySeconds));
            Assert.That(rules.CursorRepeatIntervalSeconds, Is.EqualTo(expected.CursorRepeatIntervalSeconds));
            Assert.That(rules.CellSize, Is.EqualTo(expected.CellSize));
            Assert.That(rules.CellThickness, Is.EqualTo(expected.CellThickness));
            Assert.That(rules.UnitRadius, Is.EqualTo(expected.UnitRadius));
            Assert.That(rules.UnitHeight, Is.EqualTo(expected.UnitHeight));
            Assert.That(rules.CameraOffset, Is.EqualTo(expected.CameraOffset));
            Assert.That(rules.MoveHighlightLift, Is.EqualTo(expected.MoveHighlightLift));
            Assert.That(rules.AttackHighlightLift, Is.EqualTo(expected.AttackHighlightLift));
            Assert.That(rules.CursorLift, Is.EqualTo(expected.CursorLift));
        }

        [Test]
        public void TheShippedTerrainMatchesTheDefaults()
        {
            var catalog = TerrainJson.Parse(File.ReadAllText(PathOf("terrain.json")), "terrain.json");
            var expected = TerrainCatalog.Default;

            Assert.That(catalog.Terrain, Has.Count.EqualTo(expected.Terrain.Count));
            for (var i = 0; i < expected.Terrain.Count; i++)
            {
                var kind = catalog.Terrain[i];
                var want = expected.Terrain[i];
                Assert.That(kind.Id, Is.EqualTo(want.Id));
                Assert.That(kind.MoveCost, Is.EqualTo(want.MoveCost), want.Id);
                Assert.That(kind.Passable, Is.EqualTo(want.Passable), want.Id);
                Assert.That(kind.Defense, Is.EqualTo(want.Defense), want.Id);
                Assert.That(kind.VisualId, Is.EqualTo(want.VisualId), want.Id);
            }
        }

        [Test]
        public void TheShippedUnitsMatchTheDefaults()
        {
            var catalog = UnitJson.Parse(File.ReadAllText(PathOf("units.json")), "units.json");
            var expected = UnitCatalog.Default;

            Assert.That(catalog.Kinds, Has.Count.EqualTo(expected.Kinds.Count));
            for (var i = 0; i < expected.Kinds.Count; i++)
            {
                var kind = catalog.Kinds[i];
                var want = expected.Kinds[i];
                Assert.That(kind.Id, Is.EqualTo(want.Id));
                Assert.That(kind.NameKey, Is.EqualTo(want.NameKey), want.Id);
                Assert.That(kind.VisualId, Is.EqualTo(want.VisualId), want.Id);
                Assert.That(kind.MaxHealth, Is.EqualTo(want.MaxHealth), want.Id);
                Assert.That(kind.Move, Is.EqualTo(want.Move), want.Id);
                Assert.That(kind.Attack, Is.EqualTo(want.Attack), want.Id);
                Assert.That(kind.Defense, Is.EqualTo(want.Defense), want.Id);
                Assert.That(kind.MinRange, Is.EqualTo(want.MinRange), want.Id);
                Assert.That(kind.MaxRange, Is.EqualTo(want.MaxRange), want.Id);
                Assert.That(kind.AiId, Is.EqualTo(want.AiId), want.Id);
            }
        }

        [Test]
        public void TheShippedAiMatchesTheDefaults()
        {
            var catalog = AiJson.Parse(File.ReadAllText(PathOf("ai.json")), "ai.json");
            var expected = AiCatalog.Default;

            Assert.That(catalog.Profiles, Has.Count.EqualTo(expected.Profiles.Count));
            for (var i = 0; i < expected.Profiles.Count; i++)
            {
                var profile = catalog.Profiles[i];
                var want = expected.Profiles[i];
                Assert.That(profile.Id, Is.EqualTo(want.Id));
                Assert.That(profile.DamageWeight, Is.EqualTo(want.DamageWeight), want.Id);
                Assert.That(profile.KillWeight, Is.EqualTo(want.KillWeight), want.Id);
                Assert.That(profile.DangerWeight, Is.EqualTo(want.DangerWeight), want.Id);
                Assert.That(profile.ApproachWeight, Is.EqualTo(want.ApproachWeight), want.Id);
                Assert.That(profile.WaitUntilInRange, Is.EqualTo(want.WaitUntilInRange), want.Id);
            }
        }

        [Test]
        public void TheShippedMapMatchesTheDefaults()
        {
            var map = MapJson.Parse(File.ReadAllText(PathOf("map.json")), "map.json");
            var expected = MapSpec.Default;

            Assert.That(map.Rows, Is.EqualTo(expected.Rows));
            Assert.That(map.Legend, Is.EquivalentTo(expected.Legend));
            Assert.That(map.Units, Has.Count.EqualTo(expected.Units.Count));
            for (var i = 0; i < expected.Units.Count; i++)
            {
                var placement = map.Units[i];
                var want = expected.Units[i];
                Assert.That(placement.UnitId, Is.EqualTo(want.UnitId), "units[" + i + "]");
                Assert.That(placement.Team, Is.EqualTo(want.Team), "units[" + i + "]");
                Assert.That(placement.Cell, Is.EqualTo(want.Cell), "units[" + i + "]");
            }
        }

        private static ContentSource Source(string file)
        {
            return new ContentSource(File.ReadAllText(PathOf(file)), file);
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string PathOf(string file)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "tactics", "Resources", "Tactics", file);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/tactics exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
