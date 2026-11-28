using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StatusEffectsTests
    {
        private const string _burn = "burn";
        private const string _blind = "blind";
        private const string _itemId = "78afe32d-bf3f-459c-98b8-8c238290913f";

        private readonly List<StatusEffectTick> _ticks = new List<StatusEffectTick>();
        private readonly List<string> _ended = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _ticks.Clear();
            _ended.Clear();
        }

        [Test]
        public void ItDealsTheDamageOncePerTickForTheWholeDuration()
        {
            var effects = new StatusEffects();
            effects.Afflict(new StatusEffectSpec(_burn, 3f, 1f, 7), 2, _itemId);

            Step(effects, 0.9f, 1f / 60f);
            Assert.That(_ticks, Is.Empty, "the first damage comes after one interval");

            Step(effects, 3f, 1f / 60f);

            Assert.That(_ticks, Has.Count.EqualTo(3));
            foreach (var tick in _ticks)
            {
                Assert.That(tick.Damage, Is.EqualTo(7));
                Assert.That(tick.KindId, Is.EqualTo(_burn));
                Assert.That(tick.SourceId, Is.EqualTo(2));
                Assert.That(tick.SourceItemId, Is.EqualTo(_itemId));
            }
        }

        [Test]
        public void AnIntervalTooShortToAdvanceIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatusEffectSpec(_burn, 1f, 5e-10f, 1));
            Assert.That(new StatusEffectSpec(_burn, 1f, StatusEffectSpec.MinTickSeconds, 1).TickSeconds, Is.EqualTo(StatusEffectSpec.MinTickSeconds));
        }

        [Test]
        public void TheShortestIntervalStillFinishesTheStep()
        {
            var effects = new StatusEffects();
            effects.Afflict(new StatusEffectSpec(_burn, 1f, StatusEffectSpec.MinTickSeconds, 1), null, null);

            effects.Tick(0.05f, _ticks, _ended);

            Assert.That(_ticks.Count, Is.InRange(4, 5));
            Assert.That(effects.Has(_burn), Is.True);
        }

        [Test]
        public void ItEndsWhenTheTimeRunsOut()
        {
            var effects = new StatusEffects();
            effects.Afflict(new StatusEffectSpec(_burn, 2f, 0.5f, 1), null, null);

            effects.Tick(1.5f, _ticks, _ended);
            Assert.That(effects.Has(_burn), Is.True);
            Assert.That(effects.RemainingSeconds(_burn), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(_ended, Is.Empty);

            effects.Tick(1f, _ticks, _ended);

            Assert.That(effects.Has(_burn), Is.False);
            Assert.That(effects.Count, Is.Zero);
            Assert.That(_ended, Is.EqualTo(new[] { _burn }));
            Assert.That(_ticks, Has.Count.EqualTo(4), "a long step past the end still deals only the ticks inside the duration");
        }

        [Test]
        public void AfflictingTheSameKindAgainExtendsItInsteadOfStacking()
        {
            var effects = new StatusEffects();
            effects.Afflict(new StatusEffectSpec(_burn, 3f, 1f, 5), 1, _itemId);
            effects.Tick(2.5f, _ticks, _ended);

            var again = effects.Afflict(new StatusEffectSpec(_burn, 3f, 1f, 5), 1, _itemId);

            Assert.That(effects.Count, Is.EqualTo(1));
            Assert.That(again.RemainingSeconds, Is.EqualTo(3f));
            _ticks.Clear();
            effects.Tick(0.5f, _ticks, _ended);
            Assert.That(_ticks, Has.Count.EqualTo(1), "the time toward the next tick carries over, so repeated hits keep it burning");
        }

        [Test]
        public void ExtendingNeverShortensALongerBurn()
        {
            var effects = new StatusEffects();
            effects.Afflict(new StatusEffectSpec(_burn, 10f, 1f, 1), 1, _itemId);

            effects.Afflict(new StatusEffectSpec(_burn, 2f, 1f, 1), 1, _itemId);

            Assert.That(effects.RemainingSeconds(_burn), Is.EqualTo(10f));
        }

        [Test]
        public void TheLatestAfflictionTakesTheCreditAndTheDamage()
        {
            var effects = new StatusEffects();
            effects.Afflict(new StatusEffectSpec(_burn, 3f, 1f, 2), 1, "a");
            effects.Afflict(new StatusEffectSpec(_burn, 3f, 1f, 9), 4, "b");

            effects.Tick(1f, _ticks, _ended);

            Assert.That(_ticks, Has.Count.EqualTo(1));
            Assert.That(_ticks[0].SourceId, Is.EqualTo(4));
            Assert.That(_ticks[0].SourceItemId, Is.EqualTo("b"));
            Assert.That(_ticks[0].Damage, Is.EqualTo(9));
        }

        [Test]
        public void AnAfflictionWithoutAnItemKeepsAnEmptyItemId()
        {
            var effects = new StatusEffects();

            var effect = effects.Afflict(new StatusEffectSpec(_burn, 3f, 1f, 2), null, null);
            effects.Tick(1f, _ticks, _ended);

            Assert.That(effect.SourceItemId, Is.Empty);
            Assert.That(effect.SourceId, Is.Null);
            Assert.That(_ticks[0].SourceItemId, Is.Empty);
        }

        [Test]
        public void DifferentKindsRunSideBySide()
        {
            var effects = new StatusEffects();
            effects.Afflict(new StatusEffectSpec(_burn, 1f, 1f, 1), 1, _itemId);
            effects.Afflict(new StatusEffectSpec(_blind, 3f, 1f, 0), 1, _itemId);

            effects.Tick(1f, _ticks, _ended);

            Assert.That(_ended, Is.EqualTo(new[] { _burn }));
            Assert.That(effects.Has(_blind), Is.True);
            Assert.That(_ticks, Has.Count.EqualTo(1), "a kind without damage deals none");
        }

        [Test]
        public void ClearingEndsEveryKind()
        {
            var effects = new StatusEffects();
            effects.Afflict(new StatusEffectSpec(_burn, 3f, 1f, 1), 1, _itemId);
            effects.Afflict(new StatusEffectSpec(_blind, 3f, 1f, 1), 1, _itemId);

            effects.Clear(_ended);

            Assert.That(effects.Count, Is.Zero);
            Assert.That(_ended, Is.EquivalentTo(new[] { _burn, _blind }));
        }

        [Test]
        public void TheKindIsTheTrimmedKeyTheGameGave()
        {
            Assert.That(new StatusEffectSpec(" poison ", 1f, 1f, 1).KindId, Is.EqualTo("poison"));
            Assert.That(new StatusEffectSpec(_blind, 1f, 1f, 1).KindId, Is.EqualTo(_blind));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void AnEmptyKindIsRefused(string kindId)
        {
            Assert.Throws<ArgumentException>(() => new StatusEffectSpec(kindId, 1f, 1f, 1));
        }

        [Test]
        public void AnAfflictionWithoutASpecIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new StatusEffects().Afflict(null, 1, _itemId));
        }

        private void Step(StatusEffects effects, float seconds, float step)
        {
            for (var elapsed = 0f; elapsed < seconds - 1e-6f; elapsed += step)
            {
                effects.Tick(step, _ticks, _ended);
            }
        }
    }
}
