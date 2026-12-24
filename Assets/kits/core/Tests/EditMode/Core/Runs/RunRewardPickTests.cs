using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class RunRewardPickTests
    {
        private static readonly string[] _plusAndCharm = { "blade-plus", "charm" };
        private static readonly string[] _plusCharmAndCrown = { "blade-plus", "charm", "crown" };
        private static readonly string[] _charm = { "charm" };
        private static readonly string[] _openAtTheStart = { "blade", "shield", "boots", "charm" };
        private static readonly string[] _needsMissing = { "missing" };
        private static readonly string[] _needsA = { "a" };
        private static readonly string[] _needsB = { "b" };

        [Test]
        public void TheSameSeedAndDrawGiveTheSameOffer()
        {
            var spec = RunFixture.Spec().Rewards;
            var none = RunFixture.Counts(new Dictionary<string, int>());
            for (var seed = 0; seed < 100; seed++)
            {
                for (var draw = 0; draw < 5; draw++)
                {
                    var first = RunRewardPick.Offer(spec, seed, draw, none, RunUnlockSet.Empty);
                    var second = RunRewardPick.Offer(RunFixture.Spec().Rewards, seed, draw, none, RunUnlockSet.Empty);

                    Assert.That(second, Is.EqualTo(first), "seed " + seed + " draw " + draw);
                }
            }
        }

        [Test]
        public void AnOfferHasTheConfiguredCountWithoutRepeats()
        {
            var spec = RunFixture.Spec().Rewards;
            var none = RunFixture.Counts(new Dictionary<string, int>());
            for (var seed = 0; seed < 500; seed++)
            {
                var offer = RunRewardPick.Offer(spec, seed, 0, none, RunUnlockSet.Empty);

                Assert.That(offer.Count, Is.EqualTo(RunRewardSpec.DefaultOfferCount), "seed " + seed);
                Assert.That(offer, Is.Unique, "seed " + seed);
                Assert.That(offer, Is.SubsetOf(_openAtTheStart), "seed " + seed);
            }
        }

        [Test]
        public void TheOfferChangesWithTheDraw()
        {
            var spec = RunFixture.Spec().Rewards;
            var none = RunFixture.Counts(new Dictionary<string, int>());
            var offers = Enumerable.Range(0, 50)
                .Select(draw => string.Join(",", RunRewardPick.Offer(spec, 1, draw, none, RunUnlockSet.Empty)))
                .Distinct()
                .Count();

            Assert.That(offers, Is.GreaterThan(1));
        }

        [Test]
        public void WhenFewerCandidatesAreOpenOnlyThoseAreOffered()
        {
            var spec = RunFixture.Spec().Rewards;
            var counts = RunFixture.Counts(new Dictionary<string, int> { ["blade"] = 2, ["shield"] = 1, ["boots"] = 1 });
            for (var seed = 0; seed < 50; seed++)
            {
                Assert.That(RunRewardPick.Offer(spec, seed, 3, counts, RunUnlockSet.Empty), Is.EquivalentTo(_plusAndCharm), "seed " + seed);
                Assert.That(
                    RunRewardPick.Offer(spec, seed, 3, counts, RunFixture.Unlocked(RunFixture.Merchant, RunFixture.Relics)),
                    Is.EquivalentTo(_plusCharmAndCrown),
                    "seed " + seed);
            }
        }

        [Test]
        public void TheOnlyOpenCandidateIsTheOffer()
        {
            var spec = RunFixture.Spec().Rewards;
            var counts = RunFixture.Counts(new Dictionary<string, int> { ["blade"] = 2, ["shield"] = 1, ["boots"] = 1, ["blade-plus"] = 1 });

            Assert.That(RunRewardPick.Offer(spec, 8, 0, counts, RunUnlockSet.Empty), Is.EqualTo(_charm));
        }

        [Test]
        public void NothingOpenMakesAnEmptyOffer()
        {
            var spec = RunFixture.Spec().Rewards;
            var counts = RunFixture.Counts(new Dictionary<string, int> { ["blade"] = 2, ["shield"] = 1, ["boots"] = 1, ["blade-plus"] = 1, ["charm"] = 1 });

            Assert.That(RunRewardPick.Offer(spec, 8, 0, counts, RunUnlockSet.Empty), Is.Empty);
        }

        [Test]
        public void LimitsPrerequisitesUnlocksAndZeroWeightsAreFollowed()
        {
            var spec = RunFixture.Spec().Rewards;
            var oneBlade = RunFixture.Counts(new Dictionary<string, int> { ["blade"] = 1 });
            var twoBlades = RunFixture.Counts(new Dictionary<string, int> { ["blade"] = 2 });
            var none = RunFixture.Counts(new Dictionary<string, int>());
            var seen = new HashSet<string>();
            for (var seed = 0; seed < 300; seed++)
            {
                var start = RunRewardPick.Offer(spec, seed, 0, none, RunUnlockSet.Empty);
                Assert.That(start, Has.None.EqualTo("blade-plus"), "a reward is not offered before its prerequisite");
                Assert.That(start, Has.None.EqualTo("crown"), "a reward is not offered before its unlock");
                Assert.That(start, Has.None.EqualTo("cursed"), "a zero weight is never offered");

                Assert.That(RunRewardPick.Offer(spec, seed, 0, twoBlades, RunUnlockSet.Empty), Has.None.EqualTo("blade"), "a reward at its limit");
                foreach (var id in RunRewardPick.Offer(spec, seed, 0, oneBlade, RunFixture.Unlocked(RunFixture.Merchant, RunFixture.Relics)))
                {
                    seen.Add(id);
                }
            }

            Assert.That(seen, Does.Contain("blade"), "a reward below its limit is offered again");
            Assert.That(seen, Does.Contain("blade-plus"));
            Assert.That(seen, Does.Contain("crown"));
            Assert.That(seen, Does.Not.Contain("cursed"));
        }

        [Test]
        public void TheOfferCountCanBeChosen()
        {
            var spec = new RunRewardSpec(
                new[] { new RunRewardCandidate("a"), new RunRewardCandidate("b"), new RunRewardCandidate("c"), new RunRewardCandidate("d") },
                offerCount: 2);
            var none = RunFixture.Counts(new Dictionary<string, int>());

            Assert.That(RunRewardPick.Offer(spec, 5, 0, none, RunUnlockSet.Empty).Count, Is.EqualTo(2));
            Assert.That(RunRewardPick.Offer(spec, 4, 5, 0, none, RunUnlockSet.Empty).Count, Is.EqualTo(4));
            Assert.That(RunRewardPick.Offer(spec, 9, 5, 0, none, RunUnlockSet.Empty).Count, Is.EqualTo(4));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var spec = RunFixture.Spec().Rewards;
            var none = RunFixture.Counts(new Dictionary<string, int>());

            Assert.Throws<ArgumentNullException>(() => RunRewardPick.Offer(null, 0, 0, none, RunUnlockSet.Empty));
            Assert.Throws<ArgumentNullException>(() => RunRewardPick.Offer(spec, 0, 0, null, RunUnlockSet.Empty));
            Assert.Throws<ArgumentNullException>(() => RunRewardPick.Offer(spec, 0, 0, none, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => RunRewardPick.Offer(spec, 0, -1, none, RunUnlockSet.Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => RunRewardPick.Offer(spec, 0, 0, 0, none, RunUnlockSet.Empty));
        }

        [Test]
        public void AnUnknownPrerequisiteOrACycleIsRefusedInCode()
        {
            var unknown = Assert.Throws<ArgumentException>(() => new RunRewardSpec(new[] { new RunRewardCandidate("a", requires: _needsMissing) }));
            var cycle = Assert.Throws<ArgumentException>(() => new RunRewardSpec(new[]
            {
                new RunRewardCandidate("a", requires: _needsB),
                new RunRewardCandidate("b", requires: _needsA),
            }));

            Assert.That(unknown.ParamName, Is.EqualTo("candidates"));
            Assert.That(unknown.Message, Does.Contain("candidates[0].requires"));
            Assert.That(unknown.Message, Does.Contain("missing"));
            Assert.That(cycle.ParamName, Is.EqualTo("candidates"));
            Assert.That(cycle.Message, Does.Contain("a -> b -> a"));
        }
    }
}
