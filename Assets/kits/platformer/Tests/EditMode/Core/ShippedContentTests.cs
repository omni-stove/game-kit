using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using GameKit.World;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    // キットの Resources/Platformer の JSON が読めて、コードの既定値と同じ中身かを確かめ、同梱のマップを能力を取る順に進めばゴールに着くかを確かめる。
    // 既定値はコードにだけ置き、JSON はその写しとしてゲームが書き換える元にするので、両者がずれると「JSON を消したら動きが変わる」ことになるため。
    public sealed class ShippedContentTests
    {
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
        public void TheShippedInputHasTheActionsTheGameReads()
        {
            var text = File.ReadAllText(PathOf("input.json"));

            Assert.That(text, Does.Contain("\"name\": \"" + InputActions.MapName + "\""));
            foreach (var action in InputActions.All)
            {
                Assert.That(text, Does.Contain("\"name\": \"" + action + "\""));
            }
        }

        [Test]
        public void TheShippedAbilitiesMatchTheDefaults()
        {
            var catalog = AbilityJson.Parse(File.ReadAllText(PathOf("abilities.json")), "abilities.json");
            var expected = AbilityCatalog.Default;

            Assert.That(catalog.Abilities, Has.Count.EqualTo(expected.Abilities.Count));
            for (var i = 0; i < expected.Abilities.Count; i++)
            {
                Assert.That(catalog.Abilities[i].Id, Is.EqualTo(expected.Abilities[i].Id));
                Assert.That(catalog.Abilities[i].NameKey, Is.EqualTo(expected.Abilities[i].NameKey));
                Assert.That(catalog.Abilities[i].VisualId, Is.EqualTo(expected.Abilities[i].VisualId));
            }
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
                Assert.That(kind.BehaviorId, Is.EqualTo(want.BehaviorId), want.Id);
                Assert.That(kind.NameKey, Is.EqualTo(want.NameKey), want.Id);
                Assert.That(kind.VisualId, Is.EqualTo(want.VisualId), want.Id);
                Assert.That(kind.MaxHealth, Is.EqualTo(want.MaxHealth), want.Id);
                Assert.That(kind.Width, Is.EqualTo(want.Width), want.Id);
                Assert.That(kind.Height, Is.EqualTo(want.Height), want.Id);
                Assert.That(kind.MoveSpeed, Is.EqualTo(want.MoveSpeed), want.Id);
                Assert.That(kind.ContactDamage, Is.EqualTo(want.ContactDamage), want.Id);
                Assert.That(kind.ShotSpeed, Is.EqualTo(want.ShotSpeed), want.Id);
                Assert.That(kind.ShotDamage, Is.EqualTo(want.ShotDamage), want.Id);
                Assert.That(kind.ShotCooldownSeconds, Is.EqualTo(want.ShotCooldownSeconds), want.Id);
                Assert.That(kind.ShotRange, Is.EqualTo(want.ShotRange), want.Id);
                Assert.That(kind.ShotSize, Is.EqualTo(want.ShotSize), want.Id);
            }
        }

        [Test]
        public void TheShippedBehaviorsMatchTheDefaults()
        {
            var trees = BehaviorTreeJson.Parse(File.ReadAllText(PathOf("behaviors.json")), "behaviors.json");
            var expected = Brain.DefaultTrees;

            Assert.That(trees, Has.Count.EqualTo(expected.Count));
            for (var i = 0; i < expected.Count; i++)
            {
                Assert.That(trees[i].Id, Is.EqualTo(expected[i].Id));
                Assert.That(trees[i].TicksPerSecond, Is.EqualTo(expected[i].TicksPerSecond));
                AssertSameNode(trees[i].Root, expected[i].Root, expected[i].Id);
            }
        }

        [Test]
        public void TheShippedRoomsMatchTheDefaults()
        {
            var map = MapJson.Parse(File.ReadAllText(PathOf("rooms.json")), "rooms.json");
            var expected = MapSpec.Default;

            Assert.That(map.TileSize, Is.EqualTo(expected.TileSize));
            Assert.That(map.StartRoom, Is.EqualTo(expected.StartRoom));
            Assert.That(map.Start, Is.EqualTo(expected.Start));
            Assert.That(map.Goal, Is.EqualTo(expected.Goal));
            Assert.That(map.Rooms, Has.Count.EqualTo(expected.Rooms.Count));
            for (var i = 0; i < expected.Rooms.Count; i++)
            {
                var room = map.Rooms[i];
                var want = expected.Rooms[i];
                Assert.That(room.Id, Is.EqualTo(want.Id));
                Assert.That(room.NameKey, Is.EqualTo(want.NameKey), want.Id);
                Assert.That(room.VisualId, Is.EqualTo(want.VisualId), want.Id);
                Assert.That(room.Tiles, Is.EqualTo(want.Tiles), want.Id);

                Assert.That(room.Exits, Has.Count.EqualTo(want.Exits.Count), want.Id);
                for (var j = 0; j < want.Exits.Count; j++)
                {
                    var exit = room.Exits[j];
                    var wantExit = want.Exits[j];
                    Assert.That(exit.Id, Is.EqualTo(wantExit.Id), want.Id);
                    Assert.That(exit.Side, Is.EqualTo(wantExit.Side), want.Id + "." + wantExit.Id);
                    Assert.That(exit.Start, Is.EqualTo(wantExit.Start), want.Id + "." + wantExit.Id);
                    Assert.That(exit.Length, Is.EqualTo(wantExit.Length), want.Id + "." + wantExit.Id);
                    Assert.That(exit.To, Is.EqualTo(wantExit.To), want.Id + "." + wantExit.Id);
                    Assert.That(exit.ToExit, Is.EqualTo(wantExit.ToExit), want.Id + "." + wantExit.Id);
                }

                Assert.That(room.Pickups, Has.Count.EqualTo(want.Pickups.Count), want.Id);
                for (var j = 0; j < want.Pickups.Count; j++)
                {
                    Assert.That(room.Pickups[j].Id, Is.EqualTo(want.Pickups[j].Id), want.Id);
                    Assert.That(room.Pickups[j].Ability, Is.EqualTo(want.Pickups[j].Ability), want.Id);
                    Assert.That(room.Pickups[j].At, Is.EqualTo(want.Pickups[j].At), want.Id);
                }

                Assert.That(room.SavePoints, Has.Count.EqualTo(want.SavePoints.Count), want.Id);
                for (var j = 0; j < want.SavePoints.Count; j++)
                {
                    Assert.That(room.SavePoints[j].Id, Is.EqualTo(want.SavePoints[j].Id), want.Id);
                    Assert.That(room.SavePoints[j].At, Is.EqualTo(want.SavePoints[j].At), want.Id);
                }

                Assert.That(room.Enemies, Has.Count.EqualTo(want.Enemies.Count), want.Id);
                for (var j = 0; j < want.Enemies.Count; j++)
                {
                    Assert.That(room.Enemies[j].Kind, Is.EqualTo(want.Enemies[j].Kind), want.Id);
                    Assert.That(room.Enemies[j].At, Is.EqualTo(want.Enemies[j].At), want.Id);
                }
            }
        }

        // 敵は部屋に入るたびに倒しておき、能力で越える所だけを確かめる。敵とのやり取りは GameTests が確かめる。
        [Test]
        public void TakingTheAbilitiesInOrderReachesTheGoal()
        {
            var problems = new List<string>();
            var content = Read(problems);
            Assert.That(problems, Is.Empty);
            var lines = new List<string>();
            var game = new Game(content, log: lines.Add);
            var gained = new List<string>();
            game.AbilityGained += (ability, pickup) => gained.Add(ability.Id);
            Quiet(game);

            // 始まりの部屋: 右へ走り、ダッシュを拾って穴の部屋へ。
            TestContent.Drive(game, MapSpec.PitId, g => new InputFrame(1f, false, false, false), Quiet);
            Assert.That(gained, Is.EqualTo(TestContent.Of(AbilityCatalog.DashId)));

            // 穴の部屋: 足場の端で跳び、上がりきったところでダッシュして 9 マスの穴を越え、二段ジャンプを拾う。
            TestContent.Drive(game, MapSpec.TowerId, TestContent.JumpThePit(9.8f), Quiet);
            Assert.That(gained, Is.EqualTo(TestContent.Of(AbilityCatalog.DashId, AbilityCatalog.DoubleJumpId)));

            // 塔の部屋: 高さ 4 マスの段差の手前で跳び、上がりきったところで二段ジャンプして上に乗り、壁ジャンプを拾う。
            TestContent.Drive(game, MapSpec.ShaftId, ClimbTheLedge(8.5f), Quiet);
            Assert.That(gained, Is.EqualTo(TestContent.Of(AbilityCatalog.DashId, AbilityCatalog.DoubleJumpId, AbilityCatalog.WallJumpId)));

            // 縦穴の部屋: 右の壁で跳び、左右の壁を壁ジャンプで交互に蹴って上の出口からゴールへ。
            TestContent.Drive(game, MapSpec.GoalId, ClimbTheShaft(), Quiet);

            Assert.That(game.Room.Id, Is.EqualTo(MapSpec.GoalId));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(game.LastSave, Is.Not.Null);
            Assert.That(game.LastSave.Room, Is.EqualTo(MapSpec.TowerId));
            Assert.That(game.LastSave.Abilities, Is.EquivalentTo(TestContent.Of(AbilityCatalog.DashId, AbilityCatalog.DoubleJumpId, AbilityCatalog.WallJumpId)));
            Assert.That(lines[lines.Count - 1], Does.StartWith("[Platformer] Won in "));
        }

        [Test]
        public void TheLongPitOfTheShippedMapNeedsTheDash()
        {
            var problems = new List<string>();
            var game = new Game(Read(problems));
            Quiet(game);

            // 始まりの部屋の通り道にダッシュがあるので、穴の部屋に入ったところで外し、ダッシュの無いまま同じ跳び方をさせる。
            TestContent.Drive(game, MapSpec.PitId, g => new InputFrame(1f, false, false, false), Quiet);
            Assert.That(game.Player.Abilities.Remove(AbilityCatalog.DashId), Is.True);
            TestContent.Drive(game, MapSpec.TowerId, TestContent.JumpThePit(9.8f), Quiet);

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
            Assert.That(game.Room.Id, Is.EqualTo(MapSpec.PitId));
        }

        // 段差の手前で跳び、上がりきったところで二段ジャンプを押す。
        internal static Func<Game, InputFrame> ClimbTheLedge(float jumpAtX)
        {
            var jumped = false;
            var doubled = false;
            return game =>
            {
                var player = game.Player;
                var press = false;
                if (!jumped && player.Grounded && player.Body.Feet.X >= jumpAtX)
                {
                    press = true;
                    jumped = true;
                }
                else if (jumped && !doubled && !player.Grounded && player.Body.Velocity.Y <= 0f)
                {
                    press = true;
                    doubled = true;
                }

                return new InputFrame(1f, press, true, false);
            };
        }

        // 右の壁まで歩いて跳び、上がりきったところで右の壁を蹴る。その後は向かう壁に当たるたびに蹴って向きを変える。
        internal static Func<Game, InputFrame> ClimbTheShaft()
        {
            var phase = 0;
            var toward = 1;
            return game =>
            {
                var player = game.Player;
                var press = false;
                if (phase == 0)
                {
                    if (player.Grounded && player.Body.Touches(BoxContacts.Right))
                    {
                        press = true;
                        phase = 1;
                    }
                }
                else if (phase == 1)
                {
                    if (!player.Grounded && player.Body.Velocity.Y <= 0f)
                    {
                        press = true;
                        toward = -1;
                        phase = 2;
                    }
                }
                else if (player.Body.Touches(toward > 0 ? BoxContacts.Right : BoxContacts.Left))
                {
                    press = true;
                    toward = -toward;
                }

                return new InputFrame(toward, press, true, false);
            };
        }

        private static void Quiet(Game game)
        {
            foreach (var enemy in game.Enemies)
            {
                enemy.Health.TakeDamage(enemy.Health.Current);
            }
        }

        internal static Content Read(List<string> problems)
        {
            return ContentJson.Read(
                Source("tuning.json"), Source("abilities.json"), Source("enemies.json"), Source("behaviors.json"), Source("rooms.json"), problems);
        }

        private static ContentSource Source(string file)
        {
            return new ContentSource(File.ReadAllText(PathOf(file)), file);
        }

        private static void AssertSameNode(BehaviorNodeSpec actual, BehaviorNodeSpec expected, string where)
        {
            Assert.That(actual.Kind, Is.EqualTo(expected.Kind), where);
            Assert.That(actual.Key, Is.EqualTo(expected.Key), where);
            Assert.That(actual.Seconds, Is.EqualTo(expected.Seconds), where);
            Assert.That(actual.Args.Count, Is.EqualTo(expected.Args.Count), where + " " + expected.Key);
            foreach (var key in expected.Args.Keys)
            {
                Assert.That(actual.Args.GetFloat(key, float.NaN), Is.EqualTo(expected.Args.GetFloat(key, float.NaN)), where + " " + expected.Key + "." + key);
            }

            Assert.That(actual.Children, Has.Count.EqualTo(expected.Children.Count), where);
            for (var i = 0; i < expected.Children.Count; i++)
            {
                AssertSameNode(actual.Children[i], expected.Children[i], where + "/" + i);
            }
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string PathOf(string file)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "platformer", "Resources", "Platformer", file);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/platformer exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
