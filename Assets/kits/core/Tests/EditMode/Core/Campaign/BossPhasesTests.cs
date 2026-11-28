using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class BossPhasesTests
    {
        private static BossPhases<Phase> TwoPhases()
        {
            return new BossPhases<Phase>(new[]
            {
                new Phase("Guarded", null),
                new Phase("Exposed", BossPhaseTrigger.HealthAtOrBelow(0.5f), "core"),
            });
        }

        [Test]
        public void StartsInTheFirstPhase()
        {
            var phases = TwoPhases();

            Assert.That(phases.CurrentIndex, Is.Zero);
            Assert.That(phases.Current.Id, Is.EqualTo("Guarded"));
            Assert.That(phases.IsFinal, Is.False);
            Assert.That(phases.SecondsInPhase, Is.Zero);
            Assert.That(phases.Phases.Count, Is.EqualTo(2));
        }

        [Test]
        public void AdvancesWhenHealthReachesTheFraction()
        {
            var phases = TwoPhases();

            Assert.That(phases.Update(0.51f, 0f).HasValue, Is.False, "above half stays");

            var change = phases.Update(0.5f, 0f);

            Assert.That(change.HasValue, Is.True, "exactly half advances");
            Assert.That(change.Value.PreviousIndex, Is.Zero);
            Assert.That(change.Value.Index, Is.EqualTo(1));
            Assert.That(change.Value.Previous.Id, Is.EqualTo("Guarded"));
            Assert.That(change.Value.Current.Id, Is.EqualTo("Exposed"));
            Assert.That(change.Value.HealthFraction, Is.EqualTo(0.5f));
            Assert.That(change.Value.IsReset, Is.False);
            Assert.That(phases.Current.Payload, Is.EqualTo("core"), "the phase comes back as the game's own type");
            Assert.That(phases.IsFinal, Is.True);
        }

        [Test]
        public void NeverGoesBackWhenHealthRises()
        {
            var phases = TwoPhases();
            phases.Update(0.4f, 0f);

            Assert.That(phases.Update(1f, 0f).HasValue, Is.False);
            Assert.That(phases.CurrentIndex, Is.EqualTo(1));
        }

        [Test]
        public void SkipsPhasesWhoseTriggersAreAlreadyMetAndReportsOneChange()
        {
            var phases = new BossPhases<Phase>(new[]
            {
                new Phase("A", null),
                new Phase("B", BossPhaseTrigger.HealthAtOrBelow(0.75f)),
                new Phase("C", BossPhaseTrigger.HealthAtOrBelow(0.5f)),
                new Phase("D", BossPhaseTrigger.HealthAtOrBelow(0.25f)),
            });

            var change = phases.Update(0.3f, 0f);

            Assert.That(change.HasValue, Is.True);
            Assert.That(change.Value.PreviousIndex, Is.Zero);
            Assert.That(change.Value.Index, Is.EqualTo(2));
            Assert.That(change.Value.Current.Id, Is.EqualTo("C"));
        }

        [Test]
        public void CustomTriggerSeesTheSecondsInThePhase()
        {
            var phases = new BossPhases<Phase>(new[]
            {
                new Phase("Intro", null),
                new Phase("Fight", BossPhaseTrigger.When("after 3s", c => c.SecondsInPhase >= 3f)),
                new Phase("Late", BossPhaseTrigger.When("after 2s more", c => c.SecondsInPhase >= 2f)),
            });

            Assert.That(phases.Update(1f, 2f).HasValue, Is.False);
            Assert.That(phases.SecondsInPhase, Is.EqualTo(2f));

            var change = phases.Update(1f, 1.5f);

            Assert.That(change.HasValue, Is.True);
            Assert.That(change.Value.Current.Id, Is.EqualTo("Fight"));
            Assert.That(phases.SecondsInPhase, Is.Zero, "the clock restarts with each phase, so Late does not follow at once");
            Assert.That(phases.Update(1f, 1.5f).HasValue, Is.False);
            Assert.That(phases.Update(1f, 0.5f).Value.Current.Id, Is.EqualTo("Late"));
        }

        [Test]
        public void CustomTriggerGetsTheHealthAndThePhaseIndex()
        {
            BossPhaseContext seen = default;
            var phases = new BossPhases<Phase>(new[]
            {
                new Phase("A", null),
                new Phase("B", BossPhaseTrigger.When("record", c =>
                {
                    seen = c;
                    return false;
                })),
            });

            phases.Update(0.8f, 0.25f);

            Assert.That(seen.HealthFraction, Is.EqualTo(0.8f));
            Assert.That(seen.SecondsInPhase, Is.EqualTo(0.25f));
            Assert.That(seen.PhaseIndex, Is.Zero);
        }

        [Test]
        public void AdvanceMovesOnWithoutTheTriggerAndStopsAtTheLastPhase()
        {
            var phases = TwoPhases();

            var change = phases.Advance(0.9f);

            Assert.That(change.HasValue, Is.True);
            Assert.That(change.Value.Index, Is.EqualTo(1));
            Assert.That(change.Value.HealthFraction, Is.EqualTo(0.9f));
            Assert.That(phases.Advance(0.9f).HasValue, Is.False);
        }

        [Test]
        public void ResetGoesBackToTheFirstPhase()
        {
            var phases = TwoPhases();
            Assert.That(phases.Reset(1f).HasValue, Is.False, "nothing to report in the first phase");
            phases.Update(0.2f, 0f);

            var change = phases.Reset(1f);

            Assert.That(change.HasValue, Is.True);
            Assert.That(change.Value.IsReset, Is.True);
            Assert.That(change.Value.PreviousIndex, Is.EqualTo(1));
            Assert.That(change.Value.Index, Is.Zero);
            Assert.That(phases.CurrentIndex, Is.Zero);
            Assert.That(phases.SecondsInPhase, Is.Zero);
        }

        [Test]
        public void RefusesInvalidPhaseLists()
        {
            Assert.Throws<ArgumentNullException>(() => new BossPhases<Phase>(null));
            Assert.Throws<ArgumentException>(() => new BossPhases<Phase>(Array.Empty<Phase>()));
            Assert.Throws<ArgumentException>(() => new BossPhases<Phase>(new Phase[] { null }));

            // 最初の段階に条件・2 番目以降に条件が無い・Id の重なり・Id が無い。
            Assert.Throws<ArgumentException>(
                () => new BossPhases<Phase>(new[] { new Phase("A", BossPhaseTrigger.HealthAtOrBelow(0.5f)) }));
            Assert.Throws<ArgumentException>(
                () => new BossPhases<Phase>(new[] { new Phase("A", null), new Phase("B", null) }));
            Assert.Throws<ArgumentException>(
                () => new BossPhases<Phase>(new[] { new Phase("A", null), new Phase("A", BossPhaseTrigger.HealthAtOrBelow(0.5f)) }));
            Assert.Throws<ArgumentException>(
                () => new BossPhases<Phase>(new[] { new Phase(" ", null) }));
            Assert.Throws<ArgumentException>(
                () => new BossPhases<Phase>(new[] { new Phase(null, null) }));
        }

        [TestCase(-0.1f)]
        [TestCase(1.1f)]
        [TestCase(float.NaN)]
        public void RefusesHealthOutsideZeroToOne(float fraction)
        {
            var phases = TwoPhases();

            Assert.Throws<ArgumentOutOfRangeException>(() => phases.Update(fraction, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => phases.Advance(fraction));
            Assert.Throws<ArgumentOutOfRangeException>(() => phases.Reset(fraction));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void RefusesBadDeltaSeconds(float deltaSeconds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TwoPhases().Update(1f, deltaSeconds));
        }

        [TestCase(0f)]
        [TestCase(1.5f)]
        [TestCase(float.NaN)]
        public void HealthTriggerRefusesFractionsOutsideTheRange(float fraction)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BossPhaseTrigger.HealthAtOrBelow(fraction));
        }

        [Test]
        public void HealthTriggerDescribesItself()
        {
            var trigger = BossPhaseTrigger.HealthAtOrBelow(0.5f);

            Assert.That(trigger.HealthFraction, Is.EqualTo(0.5f));
            Assert.That(trigger.Description, Is.EqualTo("health<=0.5"));
        }

        [Test]
        public void CustomTriggerNeedsADescriptionAndACondition()
        {
            Assert.Throws<ArgumentException>(() => BossPhaseTrigger.When(" ", _ => true));
            Assert.Throws<ArgumentNullException>(() => BossPhaseTrigger.When("x", null));
            Assert.That(BossPhaseTrigger.When("x", _ => true).HealthFraction, Is.Null);
        }

        [Test]
        public void AChangeNeedsBothPhases()
        {
            var phase = new Phase("A", null);

            Assert.Throws<ArgumentNullException>(() => _ = new BossPhaseChange<Phase>(0, 1, null, phase, 1f));
            Assert.Throws<ArgumentNullException>(() => _ = new BossPhaseChange<Phase>(0, 1, phase, null, 1f));
        }

        [TestCase(0, 100, 0f)]
        [TestCase(-5, 100, 0f)]
        [TestCase(50, 100, 0.5f)]
        [TestCase(150, 100, 1f)]
        public void HealthFractionIsClampedToZeroToOne(int current, int max, float expected)
        {
            Assert.That(BossPhases.HealthFraction(current, max), Is.EqualTo(expected));
        }

        [Test]
        public void HealthFractionRefusesANonPositiveMax()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BossPhases.HealthFraction(1, 0));
        }

        private sealed class Phase : IBossPhase
        {
            public Phase(string id, BossPhaseTrigger trigger, string payload = null)
            {
                Id = id;
                Trigger = trigger;
                Payload = payload;
            }

            public string Id { get; }

            public BossPhaseTrigger Trigger { get; }

            public string Payload { get; }
        }
    }
}
