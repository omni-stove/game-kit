using System.IO;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // サンプルの Resources/GameKitArena の JSON が読めて、コードの既定値と同じ中身かを確かめる。既定値はコードにだけ置き、JSON はその写しとして
    // ゲームが書き換える元にするので、両者がずれると「JSON を消したら動きが変わる」ことになるため。
    public sealed class ShippedDataTests
    {
        [Test]
        public void TheShippedTuningMatchesTheDefaults()
        {
            var spec = SpecJson.Parse(File.ReadAllText(PathOf("tuning.json")), "tuning.json");
            var expected = Spec.Default;

            Assert.That(spec.Gravity, Is.EqualTo(expected.Gravity));
            Assert.That(spec.LockOn.LockOnSeconds, Is.EqualTo(expected.LockOn.LockOnSeconds));
            Assert.That(spec.LockOn.ConeDegrees, Is.EqualTo(expected.LockOn.ConeDegrees));
            Assert.That(spec.LockOn.Range, Is.EqualTo(expected.LockOn.Range));
            Assert.That(spec.CameraDistance, Is.EqualTo(expected.CameraDistance));
            Assert.That(spec.CameraHeight, Is.EqualTo(expected.CameraHeight));
            Assert.That(spec.DownMax, Is.EqualTo(expected.DownMax));
            Assert.That(spec.DownDecayPerSecond, Is.EqualTo(expected.DownDecayPerSecond));
            Assert.That(spec.DownedSeconds, Is.EqualTo(expected.DownedSeconds));
            Assert.That(spec.GetUpInvulnerableSeconds, Is.EqualTo(expected.GetUpInvulnerableSeconds));
            Assert.That(spec.TimeLimitSeconds, Is.EqualTo(expected.TimeLimitSeconds));
            AssertSameStats(spec.BaseStats, expected.BaseStats);
            Assert.That(spec.RobotRadius, Is.EqualTo(expected.RobotRadius));
            Assert.That(spec.RobotHeight, Is.EqualTo(expected.RobotHeight));
            Assert.That(spec.AirDashSeconds, Is.EqualTo(expected.AirDashSeconds));
            Assert.That(spec.CameraFitMargin, Is.EqualTo(expected.CameraFitMargin));
            Assert.That(spec.FriendlyFire, Is.EqualTo(expected.FriendlyFire));
        }

        [Test]
        public void TheShippedPartsMatchTheDefaults()
        {
            var armory = ReadArmory();
            var expected = Armory.Default;

            Assert.That(armory, Is.Not.SameAs(expected), "the file was read, not replaced by the defaults");
            Assert.That(armory.Equipment.SourcePrefix, Is.EqualTo(expected.Equipment.SourcePrefix));
            Assert.That(armory.FireSlots, Is.EqualTo(expected.FireSlots));
            Assert.That(armory.Slots, Has.Count.EqualTo(expected.Slots.Count));
            for (var i = 0; i < expected.Slots.Count; i++)
            {
                Assert.That(armory.Slots[i].Id, Is.EqualTo(expected.Slots[i].Id));
                Assert.That(armory.Slots[i].NameKey, Is.EqualTo(expected.Slots[i].NameKey), expected.Slots[i].Id);
            }

            Assert.That(armory.Equipment.Items, Has.Count.EqualTo(expected.Equipment.Items.Count));
            for (var i = 0; i < expected.Equipment.Items.Count; i++)
            {
                var part = armory.Equipment.Items[i];
                var want = expected.Equipment.Items[i];
                var id = want.ItemId;
                Assert.That(part.ItemId, Is.EqualTo(id));
                Assert.That(part.Slots, Is.EqualTo(want.Slots), id);
                Assert.That(armory.FindItem(id).NameKey, Is.EqualTo(expected.FindItem(id).NameKey), id);
                Assert.That(armory.FindItem(id).IconId, Is.EqualTo(expected.FindItem(id).IconId), id);
                Assert.That(part.Modifiers, Has.Count.EqualTo(want.Modifiers.Count), id);
                for (var j = 0; j < want.Modifiers.Count; j++)
                {
                    Assert.That(part.Modifiers[j].StatId, Is.EqualTo(want.Modifiers[j].StatId), id);
                    Assert.That(part.Modifiers[j].Kind, Is.EqualTo(want.Modifiers[j].Kind), id);
                    Assert.That(part.Modifiers[j].Value, Is.EqualTo(want.Modifiers[j].Value), id);
                }

                AssertSameShot(armory.ShotOf(id), expected.ShotOf(id), id);
            }
        }

        [Test]
        public void TheShippedRobotsMatchTheDefaultsAndCanBeBuilt()
        {
            var armory = ReadArmory();
            var catalog = RobotsJson.Parse(File.ReadAllText(PathOf("robots.json")), "robots.json", armory);
            var expected = RobotCatalog.Default;

            Assert.That(catalog.Robots, Has.Count.EqualTo(expected.Robots.Count));
            for (var i = 0; i < expected.Robots.Count; i++)
            {
                var robot = catalog.Robots[i];
                var want = expected.Robots[i];
                Assert.That(robot.Id, Is.EqualTo(want.Id));
                Assert.That(robot.NameKey, Is.EqualTo(want.NameKey), want.Id);
                AssertSameEquipped(robot.Equipped, want.Equipped, want.Id);
                Assert.DoesNotThrow(() => new RobotBuild(armory, ArenaStats.DefaultBaseStats, robot.Equipped), want.Id);
            }
        }

        [Test]
        public void TheShippedStarterMatchesTheDefaultsAndCanBeBuilt()
        {
            var armory = ReadArmory();
            var starter = HoldingsJson.ParseStarter(File.ReadAllText(PathOf("starter.json")), "starter.json", armory);
            var expected = Holdings.Starter;

            Assert.That(starter.Carried, Is.EqualTo(expected.Carried));
            AssertSameEquipped(starter.Equipped, expected.Equipped, "starter");
            Assert.DoesNotThrow(() => new RobotBuild(armory, ArenaStats.DefaultBaseStats, starter.Equipped));
            Assert.That(starter.Owns(Armory.GlideLegsId), Is.False, "a part is left to obtain, so the screen shows a part the player cannot pick");
        }

        [Test]
        public void TheShippedDataHoldsTwoFramesAndLegsAndOneOfEachShooterAndTwoRobots()
        {
            var armory = ReadArmory();
            var robots = RobotsJson.Parse(File.ReadAllText(PathOf("robots.json")), "robots.json", armory);

            Assert.That(armory.ItemsFor(Armory.FrameSlotId), Has.Count.EqualTo(2));
            Assert.That(armory.ItemsFor(Armory.LegsSlotId), Has.Count.EqualTo(2));
            Assert.That(armory.ItemsFor(Armory.GunSlotId), Has.Count.EqualTo(1));
            Assert.That(armory.ItemsFor(Armory.BombSlotId), Has.Count.EqualTo(1));
            Assert.That(armory.ItemsFor(Armory.PodSlotId), Has.Count.EqualTo(1));
            Assert.That(robots.Robots, Has.Count.EqualTo(2));
        }

        [Test]
        public void TheShippedStagesMatchTheDefaults()
        {
            var stages = StageJson.Parse(File.ReadAllText(PathOf("stages.json")), "stages.json");
            var expected = StageSpec.Defaults;

            Assert.That(stages, Is.Not.SameAs(expected), "the file was read, not replaced by the defaults");
            Assert.That(stages, Has.Count.EqualTo(expected.Count));
            for (var i = 0; i < expected.Count; i++)
            {
                var stage = stages[i];
                var want = expected[i];
                Assert.That(stage.Id, Is.EqualTo(want.Id));
                Assert.That(stage.NameKey, Is.EqualTo(want.NameKey), want.Id);
                Assert.That(stage.Width, Is.EqualTo(want.Width), want.Id);
                Assert.That(stage.Depth, Is.EqualTo(want.Depth), want.Id);
                Assert.That(stage.WallHeight, Is.EqualTo(want.WallHeight), want.Id);
                Assert.That(stage.WallThickness, Is.EqualTo(want.WallThickness), want.Id);
                Assert.That(stage.Spawns, Is.EqualTo(want.Spawns), want.Id);
                Assert.That(stage.SpawnTeams, Is.EqualTo(want.SpawnTeams), want.Id);
                Assert.That(stage.Obstacles, Has.Count.EqualTo(want.Obstacles.Count), want.Id);
                for (var j = 0; j < want.Obstacles.Count; j++)
                {
                    Assert.That(stage.Obstacles[j].Center, Is.EqualTo(want.Obstacles[j].Center), want.Id);
                    Assert.That(stage.Obstacles[j].Size, Is.EqualTo(want.Obstacles[j].Size), want.Id);
                }
            }
        }

        [Test]
        public void TheShippedDataHoldsAStageWithoutObstaclesOneWithThemAndOneForTwoOnTwo()
        {
            var stages = StageJson.Parse(File.ReadAllText(PathOf("stages.json")), "stages.json");

            Assert.That(stages, Has.Count.EqualTo(3));
            Assert.That(stages[0].Obstacles, Is.Empty);
            Assert.That(stages[1].Obstacles, Is.Not.Empty);
            Assert.That(stages[2].Id, Is.EqualTo(StageSpec.CrossfireId));
            Assert.That(stages[2].CountSpawns(GameKit.Core.Team.Alpha), Is.EqualTo(2));
            Assert.That(stages[2].CountSpawns(GameKit.Core.Team.Bravo), Is.EqualTo(2));
        }

        [Test]
        public void TheShippedFilesFitTogether()
        {
            var problems = new System.Collections.Generic.List<string>();

            var content = ContentJson.Read(
                Read("tuning.json"), Read("parts.json"), Read("robots.json"), Read("stages.json"), Read("behaviors.json"), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default), "the files were read, not replaced by the defaults");
            Assert.That(content.Behaviors, Is.Not.SameAs(LockOnBrain.DefaultTrees), "the trees were read, not replaced by the defaults");
            foreach (var stage in content.Stages)
            {
                Assert.DoesNotThrow(
                    () =>
                    {
                        var game = new Game(content, RobotCatalog.BastionId, RobotCatalog.SwiftId, stage.Id);
                        _ = new Brain(game, DuelSeats.FirstId, 1);
                        _ = new Brain(game, DuelSeats.SecondId, 2);
                    },
                    stage.Id);
            }
        }

        [Test]
        public void TheTwoOnTwoRoundOfTheShippedTournamentPutsOneAllyAndTwoOpponentsAndTheTeamLeftStandingWins()
        {
            var content = ContentJson.Read(
                Read("tuning.json"), Read("parts.json"), Read("robots.json"), Read("stages.json"), Read("behaviors.json"), new System.Collections.Generic.List<string>());
            var tournament = ArenaTournamentJson.Parse(File.ReadAllText(PathOf("tournament.json")), "tournament.json", content);
            var index = -1;
            for (var i = 0; i < tournament.Rounds.Count; i++)
            {
                if (tournament.Rounds[i].OpponentIds.Count == 2)
                {
                    index = i;
                }
            }

            Assert.That(index, Is.GreaterThanOrEqualTo(0), "the tournament has a two on two round");
            var round = tournament.Rounds[index];
            Assert.That(round.AllyIds, Has.Count.EqualTo(1));

            var career = new Career(content, tournament, Career.FallbackOwned(content), new TournamentProgress(tournament, index));
            var game = career.StartRound(RobotCatalog.BastionId);
            game.Start();

            Assert.That(game.Robots, Has.Count.EqualTo(4), "the player, one ally and two opponents");
            Assert.That(game.SideOf(Career.PlayerRobotId), Is.EqualTo(GameKit.Core.Side.Alpha));
            Assert.That(game.SideOf(1), Is.EqualTo(GameKit.Core.Side.Alpha));
            Assert.That(game.RobotSpecOf(1).Id, Is.EqualTo(round.AllyIds[0]));
            Assert.That(game.SideOf(2), Is.EqualTo(GameKit.Core.Side.Bravo));
            Assert.That(game.SideOf(3), Is.EqualTo(GameKit.Core.Side.Bravo));
            Assert.That(game.RobotSpecOf(2).Id, Is.EqualTo(round.OpponentIds[0]));
            Assert.That(game.RobotSpecOf(3).Id, Is.EqualTo(round.OpponentIds[1]));

            // 片方の陣営を 1 機ずつ倒す。1 機目の後はまだ続き、2 機目で残った陣営の勝ちになる。
            var inputs = new InputFrame[game.Robots.Count];
            var first = game.RobotOf(2).Health;
            first.TakeDamage(first.Max);
            game.Step(inputs, 0.0625f);
            Assert.That(game.State, Is.EqualTo(GameKit.Core.GameModeState.Playing), "one opponent still stands");

            var second = game.RobotOf(3).Health;
            second.TakeDamage(second.Max);
            game.Step(inputs, 0.0625f);

            Assert.That(game.State, Is.EqualTo(GameKit.Core.GameModeState.Ended));
            Assert.That(game.Winner, Is.EqualTo(GameKit.Core.Side.Alpha));
            Assert.That(career.Finish(game.Winner).Outcome, Is.Not.EqualTo(TournamentOutcome.Retry));
        }

        [Test]
        public void TheShippedTournamentMatchesTheDefaultsAndFitsTheShippedFiles()
        {
            var content = ContentJson.Read(
                Read("tuning.json"), Read("parts.json"), Read("robots.json"), Read("stages.json"), Read("behaviors.json"), new System.Collections.Generic.List<string>());
            var tournament = ArenaTournamentJson.Parse(File.ReadAllText(PathOf("tournament.json")), "tournament.json", content);
            var expected = ArenaTournament.Default;

            Assert.That(tournament, Is.Not.SameAs(expected), "the file was read, not replaced by the defaults");
            Assert.That(tournament.Rounds, Has.Count.EqualTo(expected.Rounds.Count));
            for (var i = 0; i < expected.Rounds.Count; i++)
            {
                Assert.That(tournament.Rounds[i].OpponentIds, Is.EqualTo(expected.Rounds[i].OpponentIds), "round " + i);
                Assert.That(tournament.Rounds[i].AllyIds, Is.EqualTo(expected.Rounds[i].AllyIds), "round " + i);
                Assert.That(tournament.Rounds[i].StageId, Is.EqualTo(expected.Rounds[i].StageId), "round " + i);
                Assert.That(tournament.Rounds[i].RewardItemId, Is.EqualTo(expected.Rounds[i].RewardItemId), "round " + i);
            }
        }

        [Test]
        public void TheShippedRobotsPickTheDefaultTrees()
        {
            var catalog = RobotsJson.Parse(File.ReadAllText(PathOf("robots.json")), "robots.json", ReadArmory());

            for (var i = 0; i < RobotCatalog.Default.Robots.Count; i++)
            {
                Assert.That(catalog.Robots[i].BehaviorId, Is.EqualTo(RobotCatalog.Default.Robots[i].BehaviorId), catalog.Robots[i].Id);
            }
        }

        // 木は節の数が多く、写しを 1 つずつ比べると書き方の違い (1 と 1.0) まで拾うので、同じ形の木を同じ文字列にして比べる。
        [Test]
        public void TheShippedTreesMatchTheDefaults()
        {
            var trees = BehaviorTreeJson.ParseOr(File.ReadAllText(PathOf("behaviors.json")), "behaviors.json", LockOnBrain.DefaultTrees);
            var expected = LockOnBrain.DefaultTrees;

            Assert.That(trees, Is.Not.SameAs(expected), "the file was read, not replaced by the defaults");
            Assert.That(trees, Has.Count.EqualTo(expected.Count));
            for (var i = 0; i < expected.Count; i++)
            {
                Assert.That(trees[i].Id, Is.EqualTo(expected[i].Id));
                Assert.That(trees[i].TicksPerSecond, Is.EqualTo(expected[i].TicksPerSecond), expected[i].Id);
                Assert.That(Shape(trees[i].Root), Is.EqualTo(Shape(expected[i].Root)), expected[i].Id);
            }
        }

        private static string Shape(GameKit.Core.BehaviorNodeSpec node)
        {
            var text = new System.Text.StringBuilder();
            text.Append(node.Kind).Append(' ').Append(node.Key).Append(" {");
            foreach (var name in node.Args.Keys)
            {
                if (!node.Args.TryGet(name, out var value))
                {
                    continue;
                }

                text.Append(name).Append('=');
                text.Append(value.Kind == GameKit.Core.BlackboardValueKind.Text
                    ? value.AsText()
                    : value.AsFloat().ToString("R", System.Globalization.CultureInfo.InvariantCulture));
                text.Append(';');
            }

            text.Append("} [");
            foreach (var child in node.Children)
            {
                text.Append(Shape(child)).Append(',');
            }

            return text.Append(']').ToString();
        }

        private static ContentSource Read(string file)
        {
            return new ContentSource(File.ReadAllText(PathOf(file)), file);
        }

        private static Armory ReadArmory()
        {
            return ArmoryJson.Parse(File.ReadAllText(PathOf("parts.json")), "parts.json");
        }

        private static void AssertSameStats(StatSheetSpec actual, StatSheetSpec expected)
        {
            Assert.That(actual.Order, Is.EqualTo(expected.Order));
            Assert.That(actual.Stats, Has.Count.EqualTo(expected.Stats.Count));
            for (var i = 0; i < expected.Stats.Count; i++)
            {
                var want = expected.Stats[i];
                Assert.That(actual.Stats[i].Id, Is.EqualTo(want.Id));
                Assert.That(actual.Stats[i].BaseValue, Is.EqualTo(want.BaseValue), want.Id);
                Assert.That(actual.Stats[i].Min, Is.EqualTo(want.Min), want.Id);
                Assert.That(actual.Stats[i].Max, Is.EqualTo(want.Max), want.Id);
            }
        }

        private static void AssertSameEquipped(System.Collections.Generic.IReadOnlyList<EquippedItem> actual, System.Collections.Generic.IReadOnlyList<EquippedItem> expected, string owner)
        {
            Assert.That(actual, Has.Count.EqualTo(expected.Count), owner);
            for (var i = 0; i < expected.Count; i++)
            {
                Assert.That(actual[i].SlotId, Is.EqualTo(expected[i].SlotId), owner);
                Assert.That(actual[i].ItemId, Is.EqualTo(expected[i].ItemId), owner);
            }
        }

        private static void AssertSameShot(ShotPatternSpec actual, ShotPatternSpec expected, string owner)
        {
            if (expected == null)
            {
                Assert.That(actual, Is.Null, owner);
                return;
            }

            Assert.That(actual, Is.Not.Null, owner);
            Assert.That(actual.Kind, Is.EqualTo(expected.Kind), owner);
            Assert.That(actual.Count, Is.EqualTo(expected.Count), owner);
            Assert.That(actual.Spread, Is.EqualTo(expected.Spread), owner);
            Assert.That(actual.Speed, Is.EqualTo(expected.Speed), owner);
            Assert.That(actual.TurnRate, Is.EqualTo(expected.TurnRate), owner);
            Assert.That(actual.Gravity, Is.EqualTo(expected.Gravity), owner);
            Assert.That(actual.Delay, Is.EqualTo(expected.Delay), owner);
            Assert.That(actual.Lifetime, Is.EqualTo(expected.Lifetime), owner);
            Assert.That(actual.Damage, Is.EqualTo(expected.Damage), owner);
            Assert.That(actual.DownPower, Is.EqualTo(expected.DownPower), owner);
            Assert.That(actual.Cooldown, Is.EqualTo(expected.Cooldown), owner);
            Assert.That(actual.Radius, Is.EqualTo(expected.Radius), owner);
            Assert.That(actual.BurstRadius, Is.EqualTo(expected.BurstRadius), owner);
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string PathOf(string file)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "core", "Samples~", "Arena", "Resources", "GameKitArena", file);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/core/Samples~/Arena exists only in the game-kit repository, not in a project that imports the sample");
            return null;
        }
    }
}
