using System.IO;
using GameKit.Core;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    // キットの Resources/Arena の JSON が読めて、コードの既定値と同じ中身かを確かめる。既定値はコードにだけ置き、JSON はその写しとして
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
            AssertSameBody(spec.BaseStats, expected.BaseStats, "baseStats");
            Assert.That(spec.RobotRadius, Is.EqualTo(expected.RobotRadius));
            Assert.That(spec.RobotHeight, Is.EqualTo(expected.RobotHeight));
            Assert.That(spec.AirDashSeconds, Is.EqualTo(expected.AirDashSeconds));
            Assert.That(spec.CameraFitMargin, Is.EqualTo(expected.CameraFitMargin));
            Assert.That(spec.FriendlyFire, Is.EqualTo(expected.FriendlyFire));
        }

        [Test]
        public void TheShippedPartsMatchTheDefaults()
        {
            var catalog = PartsJson.Parse(File.ReadAllText(PathOf("parts.json")), "parts.json");
            var expected = PartCatalog.Default;

            Assert.That(catalog, Is.Not.SameAs(expected), "the file was read, not replaced by the defaults");
            Assert.That(catalog.Parts, Has.Count.EqualTo(expected.Parts.Count));
            for (var i = 0; i < expected.Parts.Count; i++)
            {
                var part = catalog.Parts[i];
                var want = expected.Parts[i];
                Assert.That(part.Slot, Is.EqualTo(want.Slot), want.Id);
                Assert.That(part.Id, Is.EqualTo(want.Id));
                Assert.That(part.NameKey, Is.EqualTo(want.NameKey), want.Id);
                Assert.That(part.VisualId, Is.EqualTo(want.VisualId), want.Id);
                AssertSameModifiers(part.Modifiers, want.Modifiers, want.Id);
                AssertSameShot(part.Shot, want.Shot, want.Id);
            }
        }

        [Test]
        public void TheShippedRobotsMatchTheDefaultsAndCanBeBuilt()
        {
            var parts = PartsJson.Parse(File.ReadAllText(PathOf("parts.json")), "parts.json");
            var catalog = RobotsJson.Parse(File.ReadAllText(PathOf("robots.json")), "robots.json", parts);
            var expected = RobotCatalog.Default;

            Assert.That(catalog.Robots, Has.Count.EqualTo(expected.Robots.Count));
            for (var i = 0; i < expected.Robots.Count; i++)
            {
                var robot = catalog.Robots[i];
                var want = expected.Robots[i];
                Assert.That(robot.Id, Is.EqualTo(want.Id));
                Assert.That(robot.NameKey, Is.EqualTo(want.NameKey), want.Id);
                foreach (var slot in PartSlots.All)
                {
                    Assert.That(robot.Loadout.IdOf(slot), Is.EqualTo(want.Loadout.IdOf(slot)), want.Id + " " + slot);
                }

                Assert.DoesNotThrow(() => RobotStatsComposer.Compose(robot.Loadout, parts), want.Id);
            }
        }

        [Test]
        public void TheShippedStarterMatchesTheDefaultsAndCanBeBuilt()
        {
            var parts = PartsJson.Parse(File.ReadAllText(PathOf("parts.json")), "parts.json");
            var starter = OwnedPartsJson.ParseStarter(File.ReadAllText(PathOf("starter.json")), "starter.json", parts);
            var expected = OwnedParts.Starter;

            Assert.That(starter.PartIds, Is.EqualTo(expected.PartIds));
            foreach (var slot in PartSlots.All)
            {
                Assert.That(starter.Loadout.IdOf(slot), Is.EqualTo(expected.Loadout.IdOf(slot)), slot.ToString());
            }

            Assert.DoesNotThrow(() => RobotStatsComposer.Compose(starter.Loadout, parts));
            Assert.That(starter.Owns(PartCatalog.GlideLegsId), Is.False, "a part is left to obtain, so the screen shows a part the player cannot pick");
        }

        [Test]
        public void TheShippedDataHoldsTwoFramesAndLegsAndOneOfEachShooterAndTwoRobots()
        {
            var parts = PartsJson.Parse(File.ReadAllText(PathOf("parts.json")), "parts.json");
            var robots = RobotsJson.Parse(File.ReadAllText(PathOf("robots.json")), "robots.json", parts);

            Assert.That(parts.InSlot(PartSlot.Frame), Has.Count.EqualTo(2));
            Assert.That(parts.InSlot(PartSlot.Legs), Has.Count.EqualTo(2));
            Assert.That(parts.InSlot(PartSlot.Gun), Has.Count.EqualTo(1));
            Assert.That(parts.InSlot(PartSlot.Bomb), Has.Count.EqualTo(1));
            Assert.That(parts.InSlot(PartSlot.Pod), Has.Count.EqualTo(1));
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
            var tournament = TournamentJson.Parse(File.ReadAllText(PathOf("tournament.json")), "tournament.json", content);
            var index = -1;
            for (var i = 0; i < tournament.Rounds.Count; i++)
            {
                if (tournament.Rounds[i].Opponents.Count == 2)
                {
                    index = i;
                }
            }

            Assert.That(index, Is.GreaterThanOrEqualTo(0), "the tournament has a two on two round");
            var round = tournament.Rounds[index];
            Assert.That(round.Allies, Has.Count.EqualTo(1));

            var career = new Career(content, tournament, Career.FallbackOwned(content), new TournamentProgress(tournament, index));
            var game = career.StartRound(RobotCatalog.BastionId);
            game.Start();

            Assert.That(game.Robots, Has.Count.EqualTo(4), "the player, one ally and two opponents");
            Assert.That(game.SideOf(Career.PlayerRobotId), Is.EqualTo(GameKit.Core.Side.Alpha));
            Assert.That(game.SideOf(1), Is.EqualTo(GameKit.Core.Side.Alpha));
            Assert.That(game.RobotSpecOf(1).Id, Is.EqualTo(round.Allies[0]));
            Assert.That(game.SideOf(2), Is.EqualTo(GameKit.Core.Side.Bravo));
            Assert.That(game.SideOf(3), Is.EqualTo(GameKit.Core.Side.Bravo));
            Assert.That(game.RobotSpecOf(2).Id, Is.EqualTo(round.Opponents[0]));
            Assert.That(game.RobotSpecOf(3).Id, Is.EqualTo(round.Opponents[1]));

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
            var tournament = TournamentJson.Parse(File.ReadAllText(PathOf("tournament.json")), "tournament.json", content);
            var expected = Tournament.Default;

            Assert.That(tournament, Is.Not.SameAs(expected), "the file was read, not replaced by the defaults");
            Assert.That(tournament.Rounds, Has.Count.EqualTo(expected.Rounds.Count));
            for (var i = 0; i < expected.Rounds.Count; i++)
            {
                Assert.That(tournament.Rounds[i].Opponents, Is.EqualTo(expected.Rounds[i].Opponents), "round " + i);
                Assert.That(tournament.Rounds[i].Allies, Is.EqualTo(expected.Rounds[i].Allies), "round " + i);
                Assert.That(tournament.Rounds[i].StageId, Is.EqualTo(expected.Rounds[i].StageId), "round " + i);
                Assert.That(tournament.Rounds[i].RewardPartId, Is.EqualTo(expected.Rounds[i].RewardPartId), "round " + i);
            }
        }

        [Test]
        public void TheShippedRobotsPickTheDefaultTrees()
        {
            var parts = PartsJson.Parse(File.ReadAllText(PathOf("parts.json")), "parts.json");
            var catalog = RobotsJson.Parse(File.ReadAllText(PathOf("robots.json")), "robots.json", parts);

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

        private static void AssertSameBody(BodyStats actual, BodyStats expected, string owner)
        {
            Assert.That(actual.MaxHealth, Is.EqualTo(expected.MaxHealth), owner);
            Assert.That(actual.Weight, Is.EqualTo(expected.Weight), owner);
            Assert.That(actual.DownResistance, Is.EqualTo(expected.DownResistance), owner);
            Assert.That(actual.WalkSpeed, Is.EqualTo(expected.WalkSpeed), owner);
            Assert.That(actual.JumpCount, Is.EqualTo(expected.JumpCount), owner);
            Assert.That(actual.JumpPower, Is.EqualTo(expected.JumpPower), owner);
            Assert.That(actual.AirDashSpeed, Is.EqualTo(expected.AirDashSpeed), owner);
            Assert.That(actual.AirDashCount, Is.EqualTo(expected.AirDashCount), owner);
            Assert.That(actual.LandingLagSeconds, Is.EqualTo(expected.LandingLagSeconds), owner);
        }

        private static void AssertSameModifiers(StatModifiers actual, StatModifiers expected, string owner)
        {
            Assert.That(actual.MaxHealth, Is.EqualTo(expected.MaxHealth), owner);
            Assert.That(actual.Weight, Is.EqualTo(expected.Weight), owner);
            Assert.That(actual.DownResistance, Is.EqualTo(expected.DownResistance), owner);
            Assert.That(actual.WalkSpeed, Is.EqualTo(expected.WalkSpeed), owner);
            Assert.That(actual.JumpCount, Is.EqualTo(expected.JumpCount), owner);
            Assert.That(actual.JumpPower, Is.EqualTo(expected.JumpPower), owner);
            Assert.That(actual.AirDashSpeed, Is.EqualTo(expected.AirDashSpeed), owner);
            Assert.That(actual.AirDashCount, Is.EqualTo(expected.AirDashCount), owner);
            Assert.That(actual.LandingLagSeconds, Is.EqualTo(expected.LandingLagSeconds), owner);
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
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "arena", "Resources", "Arena", file);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/arena exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
