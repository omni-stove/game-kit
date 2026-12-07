using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TournamentTests
    {
        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly TournamentOutcome[] _allWon = { TournamentOutcome.Advanced, TournamentOutcome.Advanced, TournamentOutcome.Champion };

        private static readonly string[] _keys = { TournamentResult.AdvancedKey, TournamentResult.RetryKey, TournamentResult.ChampionKey };

        private static readonly string[] _bastionAndSwift = { RobotCatalog.BastionId, RobotCatalog.SwiftId };

        private static readonly string[] _swift = { RobotCatalog.SwiftId };

        private static readonly string[] _bastion = { RobotCatalog.BastionId };

        private static readonly string[] _unknownAlly = { "robot.none" };

        private static readonly string[] _blankOpponent = { RobotCatalog.BastionId, " " };

        private static readonly string[] _nullAlly = { null };

        private static readonly Tournament _three = new Tournament(new[]
        {
            new TournamentRound(RobotCatalog.BastionId, StageSpec.OpenId, Armory.GlideLegsId),
            new TournamentRound(RobotCatalog.SwiftId, StageSpec.PillarsId),
            new TournamentRound(RobotCatalog.SwiftId, StageSpec.OpenId, Armory.NimbleFrameId),
        });

        [Test]
        public void ANewProgressFightsTheFirstRound()
        {
            var progress = new TournamentProgress(_three);

            Assert.That(progress.Cleared, Is.EqualTo(0));
            Assert.That(progress.IsChampion, Is.False);
            Assert.That(progress.Current, Is.SameAs(_three.Rounds[0]));
        }

        [Test]
        public void AWinMovesOnToTheNextOpponent()
        {
            var result = new TournamentProgress(_three).Win(Holdings.Starter);

            Assert.That(result.Outcome, Is.EqualTo(TournamentOutcome.Advanced));
            Assert.That(result.MessageKey, Is.EqualTo(TournamentResult.AdvancedKey));
            Assert.That(result.Progress.Cleared, Is.EqualTo(1));
            Assert.That(result.Progress.Current.Opponents[0], Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(result.Progress.Current.StageId, Is.EqualTo(StageSpec.PillarsId));
        }

        [Test]
        public void TheRewardOfTheWonRoundIsAddedToTheOwnedParts()
        {
            Assert.That(Holdings.Starter.Owns(Armory.GlideLegsId), Is.False);

            var result = new TournamentProgress(_three).Win(Holdings.Starter);

            Assert.That(result.RewardPartId, Is.EqualTo(Armory.GlideLegsId));
            Assert.That(result.RewardIsNew, Is.True);
            Assert.That(result.Owned.Owns(Armory.GlideLegsId), Is.True);
            Assert.That(result.Owned.Carried, Has.Count.EqualTo(Holdings.Starter.Carried.Count + 1));
            Assert.That(result.Owned.Carried[result.Owned.Carried.Count - 1], Is.EqualTo(Armory.GlideLegsId));
            Assert.That(result.Owned.Equipped, Is.EqualTo(Holdings.Starter.Equipped), "a reward is carried, not put into a slot");
        }

        [Test]
        public void ARoundWithoutARewardKeepsTheOwnedParts()
        {
            var owned = Holdings.Starter;

            var result = new TournamentProgress(_three, 1).Win(owned);

            Assert.That(result.RewardPartId, Is.Empty);
            Assert.That(result.RewardIsNew, Is.False);
            Assert.That(result.Owned, Is.SameAs(owned));
        }

        [Test]
        public void ARewardAlreadyOwnedIsNotNew()
        {
            var owned = Holdings.Starter;

            var result = new TournamentProgress(_three, 2).Win(owned);

            Assert.That(result.RewardPartId, Is.EqualTo(Armory.NimbleFrameId));
            Assert.That(result.RewardIsNew, Is.False);
            Assert.That(result.Owned, Is.SameAs(owned));
        }

        [Test]
        public void ALossRetriesTheSameRoundWithoutAReward()
        {
            var progress = new TournamentProgress(_three, 1);
            var owned = Holdings.Starter;

            var result = progress.Lose(owned);

            Assert.That(result.Outcome, Is.EqualTo(TournamentOutcome.Retry));
            Assert.That(result.MessageKey, Is.EqualTo(TournamentResult.RetryKey));
            Assert.That(result.Progress.Cleared, Is.EqualTo(1));
            Assert.That(result.Progress.Current, Is.SameAs(_three.Rounds[1]));
            Assert.That(result.RewardPartId, Is.Empty);
            Assert.That(result.Owned, Is.SameAs(owned));
        }

        [Test]
        public void ALossOnTheFirstRoundDoesNotGiveItsReward()
        {
            var result = new TournamentProgress(_three).Lose(Holdings.Starter);

            Assert.That(result.Owned.Owns(Armory.GlideLegsId), Is.False);
            Assert.That(result.Progress.Cleared, Is.EqualTo(0));
        }

        [Test]
        public void WinningEveryRoundIsTheChampionship()
        {
            var progress = new TournamentProgress(_three);
            var owned = Holdings.Starter;
            var outcomes = new TournamentOutcome[3];

            for (var i = 0; i < 3; i++)
            {
                var result = progress.Win(owned);
                outcomes[i] = result.Outcome;
                progress = result.Progress;
                owned = result.Owned;
            }

            Assert.That(outcomes, Is.EqualTo(_allWon));
            Assert.That(progress.IsChampion, Is.True);
            Assert.That(progress.Cleared, Is.EqualTo(3));
            Assert.That(progress.Current, Is.Null);
            Assert.That(owned.Owns(Armory.GlideLegsId), Is.True);
        }

        [Test]
        public void LosingThenWinningStillReachesTheChampionship()
        {
            var progress = new TournamentProgress(_three);
            var owned = Holdings.Starter;

            progress = progress.Win(owned).Progress;
            progress = progress.Lose(owned).Progress;
            progress = progress.Lose(owned).Progress;
            Assert.That(progress.Cleared, Is.EqualTo(1));

            progress = progress.Win(owned).Progress;
            var last = progress.Win(owned);

            Assert.That(last.Outcome, Is.EqualTo(TournamentOutcome.Champion));
            Assert.That(last.MessageKey, Is.EqualTo(TournamentResult.ChampionKey));
        }

        [Test]
        public void TheChampionHasNoRoundLeftToRecord()
        {
            var champion = new TournamentProgress(_three, 3);

            Assert.Throws<InvalidOperationException>(() => champion.Win(Holdings.Starter));
            Assert.Throws<InvalidOperationException>(() => champion.Lose(Holdings.Starter));
        }

        [Test]
        public void TheDefaultTournamentFitsTheDefaultContentAndRewardsAPartTheStarterLacks()
        {
            Assert.DoesNotThrow(() => Tournament.Default.Check(Content.Default));
            Assert.That(Tournament.Default.Rounds, Has.Count.EqualTo(3));
            Assert.That(Tournament.Default.Rounds[0].RewardPartId, Is.EqualTo(Armory.GlideLegsId));
            Assert.That(Holdings.Starter.Owns(Tournament.Default.Rounds[0].RewardPartId), Is.False);

            var twoOnTwo = Tournament.Default.Rounds[2];
            Assert.That(twoOnTwo.Opponents, Has.Count.EqualTo(2));
            Assert.That(twoOnTwo.Allies, Has.Count.EqualTo(1));
            Assert.That(twoOnTwo.StageId, Is.EqualTo(StageSpec.CrossfireId));
        }

        [Test]
        public void ARoundPutsThePlayerFirstThenTheAlliesThenTheOpponents()
        {
            var build = Content.Default.BuildOf(RobotCatalog.SwiftId);
            var round = new TournamentRound(_bastionAndSwift, StageSpec.CrossfireId, allies: _swift);

            var entrants = round.EntrantsWith(RobotCatalog.BastionId, build);

            Assert.That(entrants, Has.Count.EqualTo(4));
            Assert.That(entrants[0].RobotId, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(entrants[0].Team, Is.EqualTo(Team.Alpha));
            Assert.That(entrants[0].Build, Is.SameAs(build), "the player brings the owned parts");
            Assert.That(entrants[1].RobotId, Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(entrants[1].Team, Is.EqualTo(Team.Alpha));
            Assert.That(entrants[1].Build, Is.Null, "an ally uses its robots.json parts");
            Assert.That(entrants[2].Team, Is.EqualTo(Team.Bravo));
            Assert.That(entrants[3].Team, Is.EqualTo(Team.Bravo));
            Assert.That(entrants[3].RobotId, Is.EqualTo(RobotCatalog.SwiftId));
        }

        [Test]
        public void ARoundThatNeedsMoreSpawnsThanItsStageHasIsRefused()
        {
            var crowded = new Tournament(new[] { new TournamentRound(_bastionAndSwift, StageSpec.OpenId) });
            var badAlly = new Tournament(new[] { new TournamentRound(RobotCatalog.BastionId, StageSpec.CrossfireId, allies: _unknownAlly) });

            Assert.That(Assert.Throws<ArgumentException>(() => crowded.Check(Content.Default)).Message, Does.Contain(StageSpec.OpenId).And.Contain("Bravo"));
            Assert.That(Assert.Throws<ArgumentException>(() => badAlly.Check(Content.Default)).Message, Does.Contain("robot.none"));
        }

        [Test]
        public void RoundsThatDoNotFitTheContentAreRefused()
        {
            var badRobot = new Tournament(new[] { new TournamentRound("robot.none", StageSpec.OpenId) });
            var badStage = new Tournament(new[] { new TournamentRound(RobotCatalog.BastionId, "stage.none") });
            var badReward = new Tournament(new[] { new TournamentRound(RobotCatalog.BastionId, StageSpec.OpenId, "legs.none") });

            Assert.That(Assert.Throws<ArgumentException>(() => badRobot.Check(Content.Default)).Message, Does.Contain("robot.none"));
            Assert.That(Assert.Throws<ArgumentException>(() => badStage.Check(Content.Default)).Message, Does.Contain("stage.none"));
            Assert.That(Assert.Throws<ArgumentException>(() => badReward.Check(Content.Default)).Message, Does.Contain("legs.none"));
        }

        [Test]
        public void TheKeysAreDistinct()
        {
            Assert.That(_keys, Is.Unique);
            Assert.That(TournamentResult.KeyOf(TournamentOutcome.Champion), Is.EqualTo(TournamentResult.ChampionKey));
            Assert.Throws<ArgumentOutOfRangeException>(() => TournamentResult.KeyOf((TournamentOutcome)99));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var progress = new TournamentProgress(_three);

            Assert.Throws<ArgumentNullException>(() => new Tournament(null));
            Assert.Throws<ArgumentException>(() => new Tournament(Array.Empty<TournamentRound>()));
            Assert.Throws<ArgumentException>(() => new Tournament(new TournamentRound[] { null }));
            Assert.Throws<ArgumentException>(() => new TournamentRound(" ", StageSpec.OpenId));
            Assert.Throws<ArgumentException>(() => new TournamentRound(RobotCatalog.BastionId, null));
            Assert.Throws<ArgumentNullException>(() => new TournamentRound((IEnumerable<string>)null, StageSpec.OpenId));
            Assert.Throws<ArgumentException>(() => new TournamentRound(Array.Empty<string>(), StageSpec.OpenId));
            Assert.Throws<ArgumentException>(() => new TournamentRound(_blankOpponent, StageSpec.OpenId));
            Assert.Throws<ArgumentException>(() => new TournamentRound(RobotCatalog.BastionId, StageSpec.OpenId, allies: _nullAlly));
            Assert.Throws<ArgumentNullException>(() => new TournamentProgress(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TournamentProgress(_three, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TournamentProgress(_three, 4));
            Assert.Throws<ArgumentNullException>(() => progress.Win(null));
            Assert.Throws<ArgumentNullException>(() => progress.Lose(null));
            Assert.Throws<ArgumentNullException>(() => Tournament.Default.Check(null));
        }

        [Test]
        public void ARoundWithoutARewardHasAnEmptyRewardId()
        {
            var round = new TournamentRound(" robot.bastion ", " stage.open ", " ");

            Assert.That(round.Opponents, Is.EqualTo(_bastion));
            Assert.That(round.Allies, Is.Empty);
            Assert.That(round.StageId, Is.EqualTo(StageSpec.OpenId));
            Assert.That(round.RewardPartId, Is.Empty);
            Assert.That(round.HasReward, Is.False);
        }
    }
}
