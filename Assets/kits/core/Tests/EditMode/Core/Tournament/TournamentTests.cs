using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TournamentTests
    {
        private const string _bastion = "robot.bastion";
        private const string _swift = "robot.swift";
        private const string _wingman = "robot.wingman";
        private const string _open = "stage.open";
        private const string _pillars = "stage.pillars";
        private const string _glideLegs = "legs.glide";
        private const string _nimbleFrame = "frame.nimble";

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly TournamentOutcome[] _allWon = { TournamentOutcome.Advanced, TournamentOutcome.Advanced, TournamentOutcome.Champion };

        private static readonly TournamentOutcome[] _winLoseWinWin =
        {
            TournamentOutcome.Advanced, TournamentOutcome.Retry, TournamentOutcome.Advanced, TournamentOutcome.Champion,
        };

        private static readonly int[] _clearedAfterWinLoseWinWin = { 1, 1, 2, 3 };

        private static readonly string[] _keys = { TournamentResult.AdvancedKey, TournamentResult.RetryKey, TournamentResult.ChampionKey };

        private static readonly string[] _bastionOnly = { _bastion };

        private static readonly string[] _swiftOnly = { _swift };

        private static readonly string[] _twoOpponents = { _swift, _swift };

        private static readonly string[] _wingmanOnly = { _wingman };

        private static readonly string[] _rewards = { _glideLegs, _nimbleFrame };

        private static readonly string[] _nimbleFrameOnly = { _nimbleFrame };

        private static readonly string[] _askedOpponents = { _bastion, _swift, _swift, _swift };

        private static readonly string[] _askedStages = { _open, _pillars, _open };

        private static readonly string[] _paddedBastion = { " robot.bastion " };

        private static readonly string[] _blank = { " " };

        private static readonly string[] _missing = { null };

        private static readonly bool[] _winLoseWinWinMatches = { true, false, true, true };

        private static readonly Func<string, bool> _any = _ => true;

        private static readonly Tournament _three = new Tournament(new[]
        {
            new TournamentRound(_bastionOnly, null, _open, _glideLegs),
            new TournamentRound(_twoOpponents, _wingmanOnly, _pillars),
            new TournamentRound(_swiftOnly, null, _open, _nimbleFrame),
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
        public void AWinMovesOnToTheNextRound()
        {
            var result = new TournamentProgress(_three).Win(Owns());

            Assert.That(result.Outcome, Is.EqualTo(TournamentOutcome.Advanced));
            Assert.That(result.MessageKey, Is.EqualTo(TournamentResult.AdvancedKey));
            Assert.That(result.Progress.Cleared, Is.EqualTo(1));
            Assert.That(result.Progress.Current.OpponentIds, Is.EqualTo(_twoOpponents));
            Assert.That(result.Progress.Current.AllyIds, Is.EqualTo(_wingmanOnly));
            Assert.That(result.Progress.Current.StageId, Is.EqualTo(_pillars));
        }

        [Test]
        public void TheRewardOfTheWonRoundIsReturnedAsAnItemId()
        {
            var result = new TournamentProgress(_three).Win(Owns());

            Assert.That(result.RewardItemId, Is.EqualTo(_glideLegs));
            Assert.That(result.HasReward, Is.True);
            Assert.That(result.RewardIsNew, Is.True);
        }

        [Test]
        public void ARoundWithoutARewardReturnsNoItemAndDoesNotAskWhatIsOwned()
        {
            var asked = new List<string>();

            var result = new TournamentProgress(_three, 1).Win(id =>
            {
                asked.Add(id);
                return false;
            });

            Assert.That(result.RewardItemId, Is.Empty);
            Assert.That(result.HasReward, Is.False);
            Assert.That(result.RewardIsNew, Is.False);
            Assert.That(asked, Is.Empty);
        }

        [Test]
        public void ARewardAlreadyOwnedIsNotNew()
        {
            var asked = new List<string>();

            var result = new TournamentProgress(_three, 2).Win(id =>
            {
                asked.Add(id);
                return id == _nimbleFrame;
            });

            Assert.That(result.RewardItemId, Is.EqualTo(_nimbleFrame));
            Assert.That(result.RewardIsNew, Is.False);
            Assert.That(asked, Is.EqualTo(_nimbleFrameOnly));
        }

        [Test]
        public void ALossRetriesTheSameRoundWithoutAReward()
        {
            var progress = new TournamentProgress(_three, 1);

            var result = progress.Lose();

            Assert.That(result.Outcome, Is.EqualTo(TournamentOutcome.Retry));
            Assert.That(result.MessageKey, Is.EqualTo(TournamentResult.RetryKey));
            Assert.That(result.Progress.Cleared, Is.EqualTo(1));
            Assert.That(result.Progress.Current, Is.SameAs(_three.Rounds[1]));
            Assert.That(result.RewardItemId, Is.Empty);
            Assert.That(result.RewardIsNew, Is.False);
        }

        [Test]
        public void ADrawRetriesTheSameRoundWithoutAReward()
        {
            var result = new TournamentProgress(_three).Draw();

            Assert.That(result.Outcome, Is.EqualTo(TournamentOutcome.Retry));
            Assert.That(result.MessageKey, Is.EqualTo(TournamentResult.RetryKey));
            Assert.That(result.Progress.Cleared, Is.EqualTo(0));
            Assert.That(result.Progress.Current, Is.SameAs(_three.Rounds[0]));
            Assert.That(result.RewardItemId, Is.Empty);
        }

        [Test]
        public void WinningEveryRoundIsTheChampionship()
        {
            var progress = new TournamentProgress(_three);
            var outcomes = new TournamentOutcome[3];

            for (var i = 0; i < 3; i++)
            {
                var result = progress.Win(Owns());
                outcomes[i] = result.Outcome;
                progress = result.Progress;
            }

            Assert.That(outcomes, Is.EqualTo(_allWon));
            Assert.That(progress.IsChampion, Is.True);
            Assert.That(progress.Cleared, Is.EqualTo(3));
            Assert.That(progress.Current, Is.Null);
        }

        [Test]
        public void WinLoseWinWinInAThreeRoundTournamentIsTheChampionship()
        {
            var progress = new TournamentProgress(_three);
            var outcomes = new List<TournamentOutcome>();
            var cleared = new List<int>();
            var keys = new List<string>();

            foreach (var won in _winLoseWinWinMatches)
            {
                var result = won ? progress.Win(Owns()) : progress.Lose();
                outcomes.Add(result.Outcome);
                cleared.Add(result.Progress.Cleared);
                keys.Add(result.MessageKey);
                progress = result.Progress;
            }

            Assert.That(outcomes, Is.EqualTo(_winLoseWinWin));
            Assert.That(cleared, Is.EqualTo(_clearedAfterWinLoseWinWin));
            Assert.That(keys[3], Is.EqualTo(TournamentResult.ChampionKey));
            Assert.That(progress.IsChampion, Is.True);
        }

        [Test]
        public void TheRewardsOfAWholeRunAreTheRoundsWithARewardInOrder()
        {
            var progress = new TournamentProgress(_three);
            var owned = new HashSet<string>(StringComparer.Ordinal);
            var newRewards = new List<string>();

            while (!progress.IsChampion)
            {
                var result = progress.Win(owned.Contains);
                if (result.RewardIsNew)
                {
                    newRewards.Add(result.RewardItemId);
                }

                if (result.HasReward)
                {
                    owned.Add(result.RewardItemId);
                }

                progress = result.Progress;
            }

            Assert.That(newRewards, Is.EqualTo(_rewards));
            Assert.That(new TournamentProgress(_three).Win(owned.Contains).RewardIsNew, Is.False, "a second run does not show the same reward as new");
        }

        [Test]
        public void TheChampionHasNoRoundLeftToRecord()
        {
            var champion = new TournamentProgress(_three, 3);

            Assert.Throws<InvalidOperationException>(() => champion.Win(Owns()));
            Assert.Throws<InvalidOperationException>(() => champion.Lose());
            Assert.Throws<InvalidOperationException>(() => champion.Draw());
        }

        [Test]
        public void RoundsThatFitTheLookupPassTheCheck()
        {
            Assert.DoesNotThrow(() => _three.Check(Lookup()));
        }

        [TestCase("robot.none", null, _open, null, "robot.none", "opponentIds[0]")]
        [TestCase(_bastion, "robot.none", _open, null, "robot.none", "allyIds[0]")]
        [TestCase(_bastion, null, "stage.none", null, "stage.none", "stageId")]
        [TestCase(_bastion, null, _open, "legs.none", "legs.none", "rewardItemId")]
        public void RoundsThatDoNotFitTheLookupAreRefused(string opponentId, string allyId, string stageId, string rewardItemId, string id, string item)
        {
            var allies = allyId == null ? null : new[] { allyId };
            var tournament = new Tournament(new[] { new TournamentRound(new[] { opponentId }, allies, stageId, rewardItemId) });

            var e = Assert.Throws<ArgumentException>(() => tournament.Check(Lookup()));

            Assert.That(e.Message, Does.Contain(id));
            Assert.That(e.Message, Does.Contain(item));
            Assert.That(e.Message, Does.Contain("round 0"));
        }

        [Test]
        public void TheLookupIsAskedWithTheIdOfEachKind()
        {
            var opponents = new List<string>();
            var allies = new List<string>();
            var stages = new List<string>();
            var items = new List<string>();
            var lookup = new TournamentLookup(
                id => Record(opponents, id), id => Record(allies, id), id => Record(stages, id), id => Record(items, id));

            _three.Check(lookup);

            Assert.That(opponents, Is.EqualTo(_askedOpponents));
            Assert.That(allies, Is.EqualTo(_wingmanOnly));
            Assert.That(stages, Is.EqualTo(_askedStages));
            Assert.That(items, Is.EqualTo(_rewards));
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
            Assert.Throws<ArgumentNullException>(() => new TournamentRound(null, null, _open));
            Assert.Throws<ArgumentException>(() => new TournamentRound(Array.Empty<string>(), null, _open));
            Assert.Throws<ArgumentException>(() => new TournamentRound(_blank, null, _open));
            Assert.Throws<ArgumentException>(() => new TournamentRound(_bastionOnly, _missing, _open));
            Assert.Throws<ArgumentException>(() => new TournamentRound(_bastionOnly, null, null));
            Assert.Throws<ArgumentNullException>(() => new TournamentProgress(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TournamentProgress(_three, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TournamentProgress(_three, 4));
            Assert.Throws<ArgumentNullException>(() => progress.Win(null));
            Assert.Throws<ArgumentNullException>(() => _three.Check(null));
            Assert.Throws<ArgumentNullException>(() => new TournamentLookup(null, _any, _any, _any));
            Assert.Throws<ArgumentNullException>(() => new TournamentLookup(_any, null, _any, _any));
            Assert.Throws<ArgumentNullException>(() => new TournamentLookup(_any, _any, null, _any));
            Assert.Throws<ArgumentNullException>(() => new TournamentLookup(_any, _any, _any, null));
            Assert.Throws<ArgumentNullException>(() => new TournamentResult(TournamentOutcome.Retry, null, null, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TournamentResult((TournamentOutcome)99, progress, null, false));
        }

        [Test]
        public void IdsAreTrimmedAndARoundWithoutARewardHasAnEmptyRewardId()
        {
            var round = new TournamentRound(_paddedBastion, null, " stage.open ", " ");

            Assert.That(round.OpponentIds, Is.EqualTo(_bastionOnly));
            Assert.That(round.AllyIds, Is.Empty);
            Assert.That(round.StageId, Is.EqualTo(_open));
            Assert.That(round.RewardItemId, Is.Empty);
            Assert.That(round.HasReward, Is.False);
        }

        [Test]
        public void ARewardIsNewOnlyWhenThereIsAReward()
        {
            var progress = new TournamentProgress(_three);

            Assert.That(new TournamentResult(TournamentOutcome.Advanced, progress, " ", true).RewardIsNew, Is.False);
            Assert.That(new TournamentResult(TournamentOutcome.Advanced, progress, _glideLegs, true).RewardIsNew, Is.True);
        }

        internal static TournamentLookup Lookup()
        {
            var opponents = new HashSet<string>(StringComparer.Ordinal) { _bastion, _swift };
            var allies = new HashSet<string>(StringComparer.Ordinal) { _wingman };
            var stages = new HashSet<string>(StringComparer.Ordinal) { _open, _pillars };
            var items = new HashSet<string>(StringComparer.Ordinal) { _glideLegs, _nimbleFrame };
            return new TournamentLookup(opponents.Contains, allies.Contains, stages.Contains, items.Contains);
        }

        private static Func<string, bool> Owns(params string[] ids)
        {
            var owned = new HashSet<string>(ids, StringComparer.Ordinal);
            return owned.Contains;
        }

        private static bool Record(List<string> asked, string id)
        {
            asked.Add(id);
            return true;
        }
    }
}
