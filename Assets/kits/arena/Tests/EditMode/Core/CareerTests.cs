using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CareerTests
    {
        private const float _step = 0.0625f;

        private static readonly Loadout _nimble = new Loadout(
            PartCatalog.NimbleFrameId, PartCatalog.SpringLegsId, PartCatalog.NeedleGunId, PartCatalog.LobBombId, PartCatalog.DrifterPodId);

        [Test]
        public void ANewCareerFightsTheFirstRoundWithTheOwnedLoadout()
        {
            var career = new Career(Content.Default, Tournament.Default, OwnedParts.Starter.WithLoadout(_nimble));

            var game = career.StartRound(RobotCatalog.BastionId);

            Assert.That(career.IsPlaying, Is.True);
            Assert.That(career.Progress.Cleared, Is.Zero);
            Assert.That(game.Robots, Has.Count.EqualTo(2), "the first round is one on one");
            Assert.That(game.RobotSpecOf(Career.PlayerRobotId).Id, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(game.RobotSpecOf(DuelSeats.SecondId).Id, Is.EqualTo(Tournament.Default.Rounds[0].Opponents[0]));
            Assert.That(game.SideOf(Career.PlayerRobotId), Is.EqualTo(Career.PlayerSide));
            Assert.That(game.Stage.Spec.Id, Is.EqualTo(Tournament.Default.Rounds[0].StageId));
            Assert.That(game.First().Health.Max, Is.EqualTo(500), "the owned nimble frame, not the sturdy frame of the bastion");
            Assert.That(game.Second().Health.Max, Is.EqualTo(800), "the opponent uses its robots.json loadout");
            Assert.That(career.PlayerStats.MaxHealth, Is.EqualTo(500));
        }

        [Test]
        public void AWinAddsTheRewardAndTheNextRoundUsesTheNextOpponent()
        {
            var career = new Career(Content.Default, Tournament.Default, OwnedParts.Starter);
            var game = Started(career);

            Defeat(game, DuelSeats.SecondId);
            var result = career.Finish(game.Winner);

            Assert.That(result.Outcome, Is.EqualTo(TournamentOutcome.Advanced));
            Assert.That(career.IsPlaying, Is.False);
            Assert.That(career.Owned.Owns(PartCatalog.GlideLegsId), Is.True);
            Assert.That(career.OpenLoadout().ChoicesIn(PartSlot.Legs), Has.Count.EqualTo(2));
            Assert.That(career.NextRound, Is.SameAs(Tournament.Default.Rounds[1]));

            var next = career.StartRound(RobotCatalog.BastionId);

            Assert.That(next.RobotSpecOf(DuelSeats.SecondId).Id, Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(next.Stage.Spec.Id, Is.EqualTo(StageSpec.PillarsId));
        }

        [Test]
        public void ALossOrADrawRetriesTheSameRound()
        {
            var career = new Career(Content.Default, Tournament.Default, OwnedParts.Starter);
            var lost = Started(career);
            Defeat(lost, Career.PlayerRobotId);

            Assert.That(career.Finish(lost.Winner).Outcome, Is.EqualTo(TournamentOutcome.Retry));
            Assert.Throws<InvalidOperationException>(() => career.Finish(null), "the round is already finished");
            Assert.That(career.Progress.Cleared, Is.Zero);

            Started(career);
            Assert.That(career.Finish(null).Outcome, Is.EqualTo(TournamentOutcome.Retry), "a draw");
            Assert.That(career.Progress.Cleared, Is.Zero);
            Assert.That(career.Owned, Is.SameAs(OwnedParts.Starter));
        }

        [Test]
        public void AfterTheChampionshipTheNextRoundStartsOver()
        {
            var tournament = Tournament.Default;
            var career = new Career(Content.Default, tournament, OwnedParts.Starter, new TournamentProgress(tournament, tournament.Rounds.Count - 1));

            Started(career);
            var result = career.Finish(Side.Alpha);

            Assert.That(result.Outcome, Is.EqualTo(TournamentOutcome.Champion));
            Assert.That(career.Progress.IsChampion, Is.True);
            Assert.That(career.NextRound, Is.SameAs(tournament.Rounds[0]));

            career.StartRound(RobotCatalog.BastionId);

            Assert.That(career.Progress.Cleared, Is.Zero);
        }

        [Test]
        public void ATwoOnTwoRoundIsWonByThePlayerTeamEvenAfterThePlayerFalls()
        {
            var tournament = Tournament.Default;
            var last = tournament.Rounds.Count - 1;
            var career = new Career(Content.Default, tournament, OwnedParts.Starter, new TournamentProgress(tournament, last));

            var game = Started(career);

            Assert.That(game.Robots, Has.Count.EqualTo(4));
            Assert.That(game.SideOf(Career.PlayerRobotId), Is.EqualTo(Side.Alpha));
            Assert.That(game.SideOf(1), Is.EqualTo(Side.Alpha), "the ally comes right after the player");
            Assert.That(game.RobotSpecOf(1).Id, Is.EqualTo(tournament.Rounds[last].Allies[0]));
            Assert.That(game.SideOf(2), Is.EqualTo(Side.Bravo));
            Assert.That(game.SideOf(3), Is.EqualTo(Side.Bravo));

            Fell(game, Career.PlayerRobotId);
            Assert.That(game.State, Is.EqualTo(GameModeState.Playing), "the ally still stands");
            Fell(game, 2);
            Fell(game, 3);

            Assert.That(game.Winner, Is.EqualTo(Side.Alpha));
            Assert.That(career.Finish(game.Winner).Outcome, Is.EqualTo(TournamentOutcome.Champion));
        }

        [Test]
        public void TheOwnedPartsChangeOnlyBetweenRounds()
        {
            var career = new Career(Content.Default, Tournament.Default, OwnedParts.Starter);
            var editor = career.OpenLoadout();
            Assert.That(editor.Cycle(1), Is.True);
            editor.Confirm();

            career.Equip(editor.Owned);
            Assert.That(career.Owned.Loadout.Frame, Is.EqualTo(PartCatalog.NimbleFrameId));

            career.StartRound(RobotCatalog.BastionId);
            Assert.Throws<InvalidOperationException>(() => career.Equip(OwnedParts.Starter));
            Assert.Throws<InvalidOperationException>(() => career.StartRound(RobotCatalog.BastionId));

            career.Abandon();
            Assert.That(career.IsPlaying, Is.False);
            Assert.That(career.Progress.Cleared, Is.Zero, "leaving is not counted");
            career.Equip(OwnedParts.Starter);
            Assert.Throws<ArgumentNullException>(() => career.Equip(null));
        }

        [Test]
        public void RefusesWhatDoesNotFitTheContent()
        {
            var content = Content.Default;
            var other = new Tournament(new[] { new TournamentRound(RobotCatalog.SwiftId, StageSpec.OpenId) });
            var unknown = new OwnedParts(
                new[] { "frame.unknown", PartCatalog.SpringLegsId, PartCatalog.NeedleGunId, PartCatalog.LobBombId, PartCatalog.DrifterPodId },
                OwnedParts.Starter.Loadout.With(PartSlot.Frame, "frame.unknown"));
            var missingRound = new Tournament(new[] { new TournamentRound("robot.gone", StageSpec.OpenId) });

            Assert.Throws<ArgumentNullException>(() => new Career(null, Tournament.Default, OwnedParts.Starter));
            Assert.Throws<ArgumentNullException>(() => new Career(content, null, OwnedParts.Starter));
            Assert.Throws<ArgumentNullException>(() => new Career(content, Tournament.Default, null));
            Assert.Throws<ArgumentException>(() => new Career(content, Tournament.Default, unknown));
            Assert.Throws<ArgumentException>(() => new Career(content, missingRound, OwnedParts.Starter));
            Assert.Throws<ArgumentException>(() => new Career(content, Tournament.Default, OwnedParts.Starter, new TournamentProgress(other)));
        }

        [Test]
        public void TheTournamentAndTheStarterAreReadFromTheirJson()
        {
            var problems = new List<string>();

            var tournament = Career.ReadTournament(
                new ContentSource("{ \"rounds\": [ { \"robotId\": \"robot.swift\", \"stageId\": \"stage.open\", \"rewardPartId\": \"legs.glide\" } ] }", "tournament.json"),
                Content.Default,
                problems);
            var starter = Career.ReadStarter(
                new ContentSource("{ \"parts\": [\"frame.nimble\", \"legs.spring\", \"gun.needle\", \"bomb.lob\", \"pod.drifter\"], "
                    + "\"loadout\": { \"frame\": \"frame.nimble\", \"legs\": \"legs.spring\", \"gun\": \"gun.needle\", \"bomb\": \"bomb.lob\", \"pod\": \"pod.drifter\" } }",
                    "starter.json"),
                Content.Default,
                problems);

            Assert.That(problems, Is.Empty);
            Assert.That(tournament.Rounds, Has.Count.EqualTo(1));
            Assert.That(tournament.Rounds[0].RewardPartId, Is.EqualTo(PartCatalog.GlideLegsId));
            Assert.That(starter.PartIds, Has.Count.EqualTo(5));
            Assert.That(starter.Loadout.Frame, Is.EqualTo(PartCatalog.NimbleFrameId));
        }

        [Test]
        public void AMissingOrBrokenFileIsReportedAndTheBuiltInIsUsed()
        {
            var problems = new List<string>();

            var missing = Career.ReadTournament(new ContentSource(null, "Resources/Arena/tournament.json"), Content.Default, problems);
            var broken = Career.ReadStarter(new ContentSource("{ not json", "starter.json"), Content.Default, problems);

            Assert.That(missing, Is.SameAs(Tournament.Default));
            Assert.That(broken, Is.SameAs(OwnedParts.Starter));
            Assert.That(problems, Has.Count.EqualTo(2));
            Assert.That(problems[0], Is.EqualTo("[Arena] no 'Resources/Arena/tournament.json' was found; using the built-in defaults"));
            Assert.That(problems[1], Does.StartWith(Log.Tag + " ").And.Contain("starter.json").And.EndWith("; using the built-in defaults"));
        }

        [Test]
        public void TheBuiltInsThatDoNotFitTheGameJsonFallBackToItsRobots()
        {
            var parts = new PartCatalog(new[]
            {
                PartCatalog.Default.Find(PartCatalog.NimbleFrameId),
                PartCatalog.Default.Find(PartCatalog.GlideLegsId),
                PartCatalog.Default.Find(PartCatalog.NeedleGunId),
                PartCatalog.Default.Find(PartCatalog.LobBombId),
                PartCatalog.Default.Find(PartCatalog.DrifterPodId),
            });
            var only = new RobotSpec("robot.only", "game.robot.only", new Loadout(
                PartCatalog.NimbleFrameId, PartCatalog.GlideLegsId, PartCatalog.NeedleGunId, PartCatalog.LobBombId, PartCatalog.DrifterPodId));
            var content = new Content(Spec.Default, parts, new RobotCatalog(new[] { only }), StageSpec.Defaults);

            var tournament = Career.FallbackTournament(content);
            var owned = Career.FallbackOwned(content);

            Assert.That(tournament.Rounds, Has.Count.EqualTo(1));
            Assert.That(tournament.Rounds[0].Opponents, Has.Count.EqualTo(1));
            Assert.That(tournament.Rounds[0].Opponents[0], Is.EqualTo("robot.only"));
            Assert.That(tournament.Rounds[0].StageId, Is.EqualTo(StageSpec.Defaults[0].Id));
            Assert.That(tournament.Rounds[0].HasReward, Is.False);
            Assert.That(owned.PartIds, Is.EqualTo(new[]
            {
                PartCatalog.NimbleFrameId, PartCatalog.GlideLegsId, PartCatalog.NeedleGunId, PartCatalog.LobBombId, PartCatalog.DrifterPodId,
            }));
            Assert.That(owned.Loadout, Is.SameAs(only.Loadout));
            Assert.DoesNotThrow(() => new Career(content, tournament, owned).StartRound("robot.only"));
        }

        private static Game Started(Career career)
        {
            var game = career.StartRound(RobotCatalog.BastionId);
            game.Start();
            return game;
        }

        // 決着は体力からしか決まらないので、負かす機体の体力を空にして 1 刻み進める。
        private static void Defeat(Game game, int robotId)
        {
            var health = game.RobotOf(robotId).Health;
            health.TakeDamage(health.Max);
            game.Step(new InputFrame[game.Robots.Count], _step);
            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
        }

        private static void Fell(Game game, int robotId)
        {
            var health = game.RobotOf(robotId).Health;
            health.TakeDamage(health.Max);
            game.Step(new InputFrame[game.Robots.Count], _step);
        }
    }
}
