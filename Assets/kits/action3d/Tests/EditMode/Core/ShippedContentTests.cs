using System.Collections.Generic;
using System.IO;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    // キットの Resources/Action3D の stages.json と enemies.json が読めて、コードの既定値と同じ中身かを確かめ、同梱のハブの扉が星の数で開くかを確かめる。
    // 既定値はコードにだけ置き、JSON はその写しとしてゲームが書き換える元にするので、両者がずれると「JSON を消したら遊びが変わる」ことになるため。
    public sealed class ShippedContentTests
    {
        private static readonly string[] _twoStars = { "meadow.star.box", "meadow.star.far" };
        private static readonly string[] _towerDoor = { "door.tower" };

        [Test]
        public void TheShippedFilesReadWithoutProblems()
        {
            var problems = new List<string>();

            var content = Read(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default), "the files were read, not replaced by the defaults");
            Assert.DoesNotThrow(() => _ = new Game(content));
        }

        [Test]
        public void TheShippedEnemiesMatchTheDefaults()
        {
            var catalog = EnemyJson.Parse(File.ReadAllText(PathOf("enemies.json")), "enemies.json");
            var expected = EnemyCatalog.Default;

            Assert.That(catalog.Kinds, Has.Count.EqualTo(expected.Kinds.Count));
            for (var i = 0; i < expected.Kinds.Count; i++)
            {
                var kind = catalog.Kinds[i];
                var want = expected.Kinds[i];
                Assert.That(kind.Id, Is.EqualTo(want.Id));
                Assert.That(kind.NameKey, Is.EqualTo(want.NameKey), want.Id);
                Assert.That(kind.VisualId, Is.EqualTo(want.VisualId), want.Id);
                Assert.That(kind.Radius, Is.EqualTo(want.Radius), want.Id);
                Assert.That(kind.Height, Is.EqualTo(want.Height), want.Id);
                Assert.That(kind.PatrolSpeed, Is.EqualTo(want.PatrolSpeed), want.Id);
                Assert.That(kind.ChaseSpeed, Is.EqualTo(want.ChaseSpeed), want.Id);
                Assert.That(kind.SightRange, Is.EqualTo(want.SightRange), want.Id);
                Assert.That(kind.Stompable, Is.EqualTo(want.Stompable), want.Id);
                Assert.That(kind.Damage, Is.EqualTo(want.Damage), want.Id);
            }
        }

        [Test]
        public void TheShippedStagesMatchTheDefaults()
        {
            var world = WorldJson.Parse(File.ReadAllText(PathOf("stages.json")), "stages.json");
            var expected = WorldSpec.Default;

            Assert.That(world.Hub.Id, Is.EqualTo(expected.Hub.Id));
            Assert.That(world.Stages, Has.Count.EqualTo(expected.Stages.Count));
            for (var i = 0; i < expected.Stages.Count; i++)
            {
                var stage = world.Stages[i];
                var want = expected.Stages[i];
                var where = want.Id;
                Assert.That(stage.Id, Is.EqualTo(want.Id));
                Assert.That(stage.NameKey, Is.EqualTo(want.NameKey), where);
                Assert.That(stage.VisualId, Is.EqualTo(want.VisualId), where);
                Assert.That(stage.Start, Is.EqualTo(want.Start), where);
                Assert.That(stage.FallLimit, Is.EqualTo(want.FallLimit), where);
                Assert.That(stage.Blocks, Is.EqualTo(want.Blocks), where);

                Assert.That(stage.Platforms, Has.Count.EqualTo(want.Platforms.Count), where);
                for (var j = 0; j < want.Platforms.Count; j++)
                {
                    Assert.That(stage.Platforms[j].Id, Is.EqualTo(want.Platforms[j].Id), where);
                    Assert.That(stage.Platforms[j].Size, Is.EqualTo(want.Platforms[j].Size), where);
                    Assert.That(stage.Platforms[j].Path, Is.EqualTo(want.Platforms[j].Path), where);
                    Assert.That(stage.Platforms[j].Speed, Is.EqualTo(want.Platforms[j].Speed), where);
                }

                Assert.That(stage.Checkpoints, Has.Count.EqualTo(want.Checkpoints.Count), where);
                for (var j = 0; j < want.Checkpoints.Count; j++)
                {
                    Assert.That(stage.Checkpoints[j].Id, Is.EqualTo(want.Checkpoints[j].Id), where);
                    Assert.That(stage.Checkpoints[j].Area, Is.EqualTo(want.Checkpoints[j].Area), where);
                    Assert.That(stage.Checkpoints[j].Respawn, Is.EqualTo(want.Checkpoints[j].Respawn), where);
                }

                AssertSamePickups(stage.Stars, want.Stars, where + " stars");
                AssertSamePickups(stage.Coins, want.Coins, where + " coins");

                Assert.That(stage.Enemies, Has.Count.EqualTo(want.Enemies.Count), where);
                for (var j = 0; j < want.Enemies.Count; j++)
                {
                    Assert.That(stage.Enemies[j].Id, Is.EqualTo(want.Enemies[j].Id), where);
                    Assert.That(stage.Enemies[j].Kind, Is.EqualTo(want.Enemies[j].Kind), where);
                    Assert.That(stage.Enemies[j].Route, Is.EqualTo(want.Enemies[j].Route), where);
                }

                Assert.That(stage.Doors, Has.Count.EqualTo(want.Doors.Count), where);
                for (var j = 0; j < want.Doors.Count; j++)
                {
                    Assert.That(stage.Doors[j].Id, Is.EqualTo(want.Doors[j].Id), where);
                    Assert.That(stage.Doors[j].To, Is.EqualTo(want.Doors[j].To), where);
                    Assert.That(stage.Doors[j].StarsNeeded, Is.EqualTo(want.Doors[j].StarsNeeded), where);
                    Assert.That(stage.Doors[j].Area, Is.EqualTo(want.Doors[j].Area), where);
                }
            }
        }

        // stages.json の door.tower の starsNeeded を書き換えると、このテストが期待と違って落ちる。扉が JSON から読んだ数で開くことが分かる。
        [Test]
        public void TheTowerDoorOfTheShippedHubStaysClosedAtTwoStarsAndOpensAtTheThird()
        {
            var problems = new List<string>();
            var storage = new MemoryStorage();
            storage.Slots[Game.DefaultSaveSlot] = ProgressJson.Write(
                new Progress(_twoStars, new Dictionary<string, int>()));
            var game = new Game(Read(problems), storage);
            Assert.That(problems, Is.Empty);
            var opened = new List<string>();
            game.DoorOpened += (stage, door) => opened.Add(door.Id);
            var hub = game.World.Hub;
            var tower = hub.FindDoor("door.tower");
            var cavern = hub.FindDoor("door.cavern");

            Assert.That(game.StarCount, Is.EqualTo(2));
            Assert.That(game.IsOpen(cavern), Is.True);
            Assert.That(game.IsOpen(tower), Is.False);

            // 開いた洞窟の扉に入り、手前の星を取る。
            TestWorld.PlaceAndStep(game, cavern.Area.Feet);
            Assert.That(game.Current.Id, Is.EqualTo(WorldSpec.CavernId));
            var star = game.Current.FindStar("cavern.star.near");
            TestWorld.PlaceAndStep(game, new Vector3(star.At.X, 0f, star.At.Z));

            Assert.That(game.Current.Id, Is.EqualTo(WorldSpec.HubId));
            Assert.That(game.StarCount, Is.EqualTo(3));
            Assert.That(game.IsOpen(tower), Is.True);
            Assert.That(opened, Is.EqualTo(_towerDoor));
        }

        private static void AssertSamePickups(IReadOnlyList<PickupSpec> actual, IReadOnlyList<PickupSpec> expected, string where)
        {
            Assert.That(actual, Has.Count.EqualTo(expected.Count), where);
            for (var i = 0; i < expected.Count; i++)
            {
                Assert.That(actual[i].Id, Is.EqualTo(expected[i].Id), where);
                Assert.That(actual[i].At, Is.EqualTo(expected[i].At), where);
            }
        }

        private static Content Read(List<string> problems)
        {
            return ContentJson.Read(Source("tuning.json"), Source("enemies.json"), Source("stages.json"), problems);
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
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "action3d", "Resources", "Action3D", file);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/action3d exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
