using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class RunStateTests
    {
        private static readonly int[] _startOnly = { 0 };
        private static readonly string[] _merchant = { RunFixture.Merchant };

        [Test]
        public void ARunStartsAtTheStartRoomWithNothingTaken()
        {
            var state = RunState.Start(RunFixture.Spec(), 3, RunUnlockSet.Empty);

            Assert.That(state.Seed, Is.EqualTo(3));
            Assert.That(state.Current.Id, Is.EqualTo(state.Map.Start.Id));
            Assert.That(state.Path, Is.EqualTo(_startOnly));
            Assert.That(state.IsFinished, Is.False);
            Assert.That(state.Rewards, Is.Empty);
            Assert.That(state.Offer, Is.Empty);
            Assert.That(state.OffersDrawn, Is.Zero);
        }

        [Test]
        public void MovingFollowsTheLinksUntilTheEnd()
        {
            var state = RunState.Start(RunFixture.Spec(), 21, RunUnlockSet.Empty);

            Assert.That(state.MoveTo(state.Map.End.Id), Is.EqualTo(RunRefusal.NotLinked));
            Assert.That(state.MoveTo(state.Current.Id), Is.EqualTo(RunRefusal.NotLinked));
            while (!state.IsFinished)
            {
                var next = state.Current.Next[state.Current.Next.Count - 1];
                Assert.That(state.MoveTo(next), Is.EqualTo(RunRefusal.None));
                Assert.That(state.Current.Id, Is.EqualTo(next));
            }

            Assert.That(state.Path.Count, Is.EqualTo(state.Map.LayerCount));
            Assert.That(state.MoveTo(0), Is.EqualTo(RunRefusal.Finished));
        }

        [Test]
        public void TheOfferStaysUntilItIsTakenOrDeclined()
        {
            var state = RunState.Start(RunFixture.Spec(), 5, RunUnlockSet.Empty);

            var first = state.DrawOffer();
            Assert.That(first.Count, Is.EqualTo(3));
            Assert.That(state.DrawOffer(), Is.EqualTo(first));
            Assert.That(state.OffersDrawn, Is.EqualTo(1));

            state.DeclineOffer();
            Assert.That(state.Offer, Is.Empty);
            state.DrawOffer();
            Assert.That(state.OffersDrawn, Is.EqualTo(2));

            var picked = state.Offer[1];
            Assert.That(state.Take(picked), Is.EqualTo(RunRefusal.None));
            Assert.That(state.CountOf(picked), Is.EqualTo(1));
            Assert.That(state.Rewards, Is.EqualTo(new[] { picked }));
            Assert.That(state.Offer, Is.Empty);
        }

        [Test]
        public void OnlyAnOfferedRewardCanBeTaken()
        {
            var state = RunState.Start(RunFixture.Spec(), 5, RunUnlockSet.Empty);

            Assert.That(state.Take("charm"), Is.EqualTo(RunRefusal.NotOffered));
            Assert.That(state.Take("nothing"), Is.EqualTo(RunRefusal.UnknownReward));
            Assert.That(state.Take(null), Is.EqualTo(RunRefusal.UnknownReward));
            Assert.That(state.Rewards, Is.Empty);
        }

        [Test]
        public void AGrantFollowsTheLimitThePrerequisitesAndTheUnlocks()
        {
            var locked = RunState.Start(RunFixture.Spec(), 5, RunUnlockSet.Empty);
            var open = RunState.Start(RunFixture.Spec(), 5, RunFixture.Unlocked(RunFixture.Merchant, RunFixture.Relics));

            Assert.That(locked.Grant("blade-plus"), Is.EqualTo(RunRefusal.MissingPrerequisite));
            Assert.That(locked.Grant("blade"), Is.EqualTo(RunRefusal.None));
            Assert.That(locked.Grant("blade-plus"), Is.EqualTo(RunRefusal.None));
            Assert.That(locked.Grant("blade"), Is.EqualTo(RunRefusal.None));
            Assert.That(locked.Grant("blade"), Is.EqualTo(RunRefusal.AtLimit));
            Assert.That(locked.CountOf("blade"), Is.EqualTo(2));
            Assert.That(locked.Grant("crown"), Is.EqualTo(RunRefusal.Locked));
            Assert.That(locked.Grant("ghost"), Is.EqualTo(RunRefusal.UnknownReward));
            Assert.That(open.Grant("crown"), Is.EqualTo(RunRefusal.None));
        }

        [Test]
        public void ARewardGrantedWhileOfferedCannotBeTakenPastItsLimit()
        {
            var spec = new RunSpec(rewards: new RunRewardSpec(new[] { new RunRewardCandidate("only") }));
            var state = RunState.Start(spec, 1, RunUnlockSet.Empty);

            state.DrawOffer();
            Assert.That(state.Grant("only"), Is.EqualTo(RunRefusal.None));
            Assert.That(state.Take("only"), Is.EqualTo(RunRefusal.AtLimit));
            Assert.That(state.CountOf("only"), Is.EqualTo(1));
        }

        [Test]
        public void TheUnlocksAreTakenFromTheMetaProgress()
        {
            var spec = RunFixture.Spec();
            var meta = new RunMetaProgress(spec, 0, _merchant);

            var state = RunState.Start(spec, 2, meta);

            Assert.That(state.Unlocked.Contains(RunFixture.Merchant), Is.True);
            Assert.That(state.Unlocked.Contains(RunFixture.Relics), Is.False);
        }

        [Test]
        public void AnUnknownUnlockIsRefused()
        {
            var e = Assert.Throws<ArgumentException>(() => RunState.Start(RunFixture.Spec(), 0, RunFixture.Unlocked("ghost")));

            Assert.That(e.ParamName, Is.EqualTo("unlocked"));
        }
    }
}
