using System;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TournamentTests
    {
        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly TournamentOutcome[] _allWon = { TournamentOutcome.Advanced, TournamentOutcome.Advanced, TournamentOutcome.Champion };

        private static readonly string[] _keys = { TournamentResult.AdvancedKey, TournamentResult.RetryKey, TournamentResult.ChampionKey };

        private static readonly Tournament _three = new Tournament(new[]
        {
            new TournamentRound(RobotCatalog.BastionId, StageSpec.OpenId, PartCatalog.GlideLegsId),
            new TournamentRound(RobotCatalog.SwiftId, StageSpec.PillarsId),
            new TournamentRound(RobotCatalog.SwiftId, StageSpec.OpenId, PartCatalog.NimbleFrameId),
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
            var result = new TournamentProgress(_three).Win(OwnedParts.Starter);

            Assert.That(result.Outcome, Is.EqualTo(TournamentOutcome.Advanced));
            Assert.That(result.MessageKey, Is.EqualTo(TournamentResult.AdvancedKey));
            Assert.That(result.Progress.Cleared, Is.EqualTo(1));
            Assert.That(result.Progress.Current.RobotId, Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(result.Progress.Current.StageId, Is.EqualTo(StageSpec.PillarsId));
        }

        [Test]
        public void TheRewardOfTheWonRoundIsAddedToTheOwnedParts()
        {
            Assert.That(OwnedParts.Starter.Owns(PartCatalog.GlideLegsId), Is.False);

            var result = new TournamentProgress(_three).Win(OwnedParts.Starter);

            Assert.That(result.RewardPartId, Is.EqualTo(PartCatalog.GlideLegsId));
            Assert.That(result.RewardIsNew, Is.True);
            Assert.That(result.Owned.Owns(PartCatalog.GlideLegsId), Is.True);
            Assert.That(result.Owned.PartIds, Has.Count.EqualTo(OwnedParts.Starter.PartIds.Count + 1));
            Assert.That(result.Owned.Loadout, Is.SameAs(OwnedParts.Starter.Loadout), "a reward is owned, not put into the loadout");
        }

        [Test]
        public void ARoundWithoutARewardKeepsTheOwnedParts()
        {
            var owned = OwnedParts.Starter;

            var result = new TournamentProgress(_three, 1).Win(owned);

            Assert.That(result.RewardPartId, Is.Empty);
            Assert.That(result.RewardIsNew, Is.False);
            Assert.That(result.Owned, Is.SameAs(owned));
        }

        [Test]
        public void ARewardAlreadyOwnedIsNotNew()
        {
            var owned = OwnedParts.Starter;

            var result = new TournamentProgress(_three, 2).Win(owned);

            Assert.That(result.RewardPartId, Is.EqualTo(PartCatalog.NimbleFrameId));
            Assert.That(result.RewardIsNew, Is.False);
            Assert.That(result.Owned, Is.SameAs(owned));
        }

        [Test]
        public void ALossRetriesTheSameRoundWithoutAReward()
        {
            var progress = new TournamentProgress(_three, 1);
            var owned = OwnedParts.Starter;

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
            var result = new TournamentProgress(_three).Lose(OwnedParts.Starter);

            Assert.That(result.Owned.Owns(PartCatalog.GlideLegsId), Is.False);
            Assert.That(result.Progress.Cleared, Is.EqualTo(0));
        }

        [Test]
        public void WinningEveryRoundIsTheChampionship()
        {
            var progress = new TournamentProgress(_three);
            var owned = OwnedParts.Starter;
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
            Assert.That(owned.Owns(PartCatalog.GlideLegsId), Is.True);
        }

        [Test]
        public void LosingThenWinningStillReachesTheChampionship()
        {
            var progress = new TournamentProgress(_three);
            var owned = OwnedParts.Starter;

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

            Assert.Throws<InvalidOperationException>(() => champion.Win(OwnedParts.Starter));
            Assert.Throws<InvalidOperationException>(() => champion.Lose(OwnedParts.Starter));
        }

        [Test]
        public void TheDefaultTournamentFitsTheDefaultContentAndRewardsAPartTheStarterLacks()
        {
            Assert.DoesNotThrow(() => Tournament.Default.Check(Content.Default));
            Assert.That(Tournament.Default.Rounds, Has.Count.EqualTo(2));
            Assert.That(Tournament.Default.Rounds[0].RewardPartId, Is.EqualTo(PartCatalog.GlideLegsId));
            Assert.That(OwnedParts.Starter.Owns(Tournament.Default.Rounds[0].RewardPartId), Is.False);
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

            Assert.That(round.RobotId, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(round.StageId, Is.EqualTo(StageSpec.OpenId));
            Assert.That(round.RewardPartId, Is.Empty);
            Assert.That(round.HasReward, Is.False);
        }
    }
}
