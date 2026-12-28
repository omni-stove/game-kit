using System;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DownMeterTests
    {
        private static readonly DownMeterSpec _spec = new DownMeterSpec(downMax: 100f, decayPerSecond: 20f, downedSeconds: 2f, getUpInvulnerableSeconds: 1f);

        private static DownMeter Meter(float downResistance = 1f)
        {
            return new DownMeter(_spec, downResistance);
        }

        private static DownMeter DownedMeter()
        {
            var meter = Meter();
            Assert.That(meter.Hit(100f), Is.EqualTo(DownHit.KnockedDown));
            return meter;
        }

        [Test]
        public void TheDownTypesLiveInTheArenaAssembly()
        {
            var arena = typeof(Game).Assembly;

            Assert.That(typeof(DownMeter).Assembly, Is.SameAs(arena));
            Assert.That(typeof(DownMeterSpec).Assembly, Is.SameAs(arena));
            Assert.That(typeof(DownMeterJson).Assembly, Is.SameAs(arena));
            Assert.That(typeof(DownHit).Assembly, Is.SameAs(arena));
            Assert.That(typeof(DownState).Assembly, Is.SameAs(arena));
            Assert.That(typeof(DownMeter).Namespace, Is.EqualTo("GameKit.Samples.Arena.Core"));
        }

        [Test]
        public void TheDefaultsAreUsedWhenNothingIsGiven()
        {
            var spec = new DownMeterSpec();

            Assert.That(spec.DownMax, Is.EqualTo(100f));
            Assert.That(spec.DecayPerSecond, Is.EqualTo(25f));
            Assert.That(spec.DownedSeconds, Is.EqualTo(1.5f));
            Assert.That(spec.GetUpInvulnerableSeconds, Is.EqualTo(1f));
            Assert.That(new DownMeter(DownMeterSpec.Default).DownResistance, Is.EqualTo(1f));
        }

        [Test]
        public void TheGivenSpecIsKept()
        {
            Assert.That(Meter().Spec, Is.SameAs(_spec));
        }

        [Test]
        public void AFreshMeterStandsAtZero()
        {
            var meter = Meter();

            Assert.That(meter.Value, Is.EqualTo(0f));
            Assert.That(meter.Ratio, Is.EqualTo(0f));
            Assert.That(meter.State, Is.EqualTo(DownState.Standing));
            Assert.That(meter.StateSecondsLeft, Is.EqualTo(0f));
            Assert.That(meter.IsDowned, Is.False);
            Assert.That(meter.IsInvulnerable, Is.False);
        }

        [Test]
        public void DownPowerIsDividedByTheResistance()
        {
            var meter = Meter(downResistance: 2f);

            Assert.That(meter.Hit(30f), Is.EqualTo(DownHit.Taken));

            Assert.That(meter.Value, Is.EqualTo(15f));
            Assert.That(meter.Ratio, Is.EqualTo(0.15f).Within(1e-6f));
        }

        [Test]
        public void HitsAddUp()
        {
            var meter = Meter();

            meter.Hit(30f);
            meter.Hit(40f);

            Assert.That(meter.Value, Is.EqualTo(70f));
            Assert.That(meter.State, Is.EqualTo(DownState.Standing));
        }

        [Test]
        public void JustUnderTheMaxStaysStanding()
        {
            var meter = Meter();

            Assert.That(meter.Hit(99.5f), Is.EqualTo(DownHit.Taken));

            Assert.That(meter.State, Is.EqualTo(DownState.Standing));
            Assert.That(meter.Value, Is.EqualTo(99.5f));
        }

        [Test]
        public void ReachingTheMaxKnocksDownAndEmptiesTheMeter()
        {
            var meter = Meter();
            meter.Hit(60f);

            Assert.That(meter.Hit(40f), Is.EqualTo(DownHit.KnockedDown));

            Assert.That(meter.State, Is.EqualTo(DownState.Downed));
            Assert.That(meter.IsDowned, Is.True);
            Assert.That(meter.Value, Is.EqualTo(0f));
            Assert.That(meter.StateSecondsLeft, Is.EqualTo(2f));
        }

        [Test]
        public void TheMaxIsReadFromTheSpec()
        {
            var meter = new DownMeter(new DownMeterSpec(downMax: 50f), 1f);

            Assert.That(meter.Hit(49f), Is.EqualTo(DownHit.Taken));
            Assert.That(meter.Ratio, Is.EqualTo(0.98f).Within(1e-6f));
            Assert.That(meter.Hit(1f), Is.EqualTo(DownHit.KnockedDown));
            Assert.That(meter.StateSecondsLeft, Is.EqualTo(DownMeterSpec.DefaultDownedSeconds));
        }

        [Test]
        public void AHigherResistanceNeedsMorePowerToKnockDown()
        {
            var meter = Meter(downResistance: 2f);

            Assert.That(meter.Hit(100f), Is.EqualTo(DownHit.Taken), "100 / 2 = 50 is under the max");
            Assert.That(meter.Hit(100f), Is.EqualTo(DownHit.KnockedDown), "50 + 50 reaches the max");
        }

        [Test]
        public void ZeroPowerChangesNothing()
        {
            var meter = Meter();

            Assert.That(meter.Hit(0f), Is.EqualTo(DownHit.Taken));

            Assert.That(meter.Value, Is.EqualTo(0f));
        }

        [Test]
        public void TheMeterDecaysOverTime()
        {
            var meter = Meter();
            meter.Hit(50f);

            meter.Tick(1f);

            Assert.That(meter.Value, Is.EqualTo(30f));
        }

        [Test]
        public void DecayStopsAtZero()
        {
            var meter = Meter();
            meter.Hit(10f);

            meter.Tick(1f);

            Assert.That(meter.Value, Is.EqualTo(0f));
        }

        [Test]
        public void DecayKeepsAMeterFromReachingTheMax()
        {
            var meter = Meter();
            meter.Hit(60f);
            meter.Tick(0.5f);

            Assert.That(meter.Hit(40f), Is.EqualTo(DownHit.Taken), "60 - 10 + 40 = 90 is under the max");
            Assert.That(meter.Value, Is.EqualTo(90f));
        }

        [Test]
        public void ZeroDecayKeepsTheMeter()
        {
            var meter = new DownMeter(new DownMeterSpec(decayPerSecond: 0f), 1f);
            meter.Hit(40f);

            meter.Tick(10f);

            Assert.That(meter.Value, Is.EqualTo(40f));
        }

        [Test]
        public void HitsWhileDownedLandButDoNotAddUp()
        {
            var meter = DownedMeter();

            Assert.That(meter.Hit(500f), Is.EqualTo(DownHit.Taken));

            Assert.That(meter.Value, Is.EqualTo(0f));
            Assert.That(meter.State, Is.EqualTo(DownState.Downed));
            Assert.That(meter.StateSecondsLeft, Is.EqualTo(2f), "a hit does not lengthen the down");
        }

        [Test]
        public void JustBeforeTheDownedSecondsItIsStillDown()
        {
            var meter = DownedMeter();

            meter.Tick(1.75f);

            Assert.That(meter.State, Is.EqualTo(DownState.Downed));
            Assert.That(meter.StateSecondsLeft, Is.EqualTo(0.25f));
        }

        [Test]
        public void AtTheDownedSecondsItGetsUpInvulnerable()
        {
            var meter = DownedMeter();

            meter.Tick(2f);

            Assert.That(meter.State, Is.EqualTo(DownState.GettingUp));
            Assert.That(meter.IsInvulnerable, Is.True);
            Assert.That(meter.StateSecondsLeft, Is.EqualTo(1f));
        }

        [Test]
        public void HitsMissWhileInvulnerable()
        {
            var meter = DownedMeter();
            meter.Tick(2f);

            Assert.That(meter.Hit(500f), Is.EqualTo(DownHit.Missed));

            Assert.That(meter.Value, Is.EqualTo(0f));
            Assert.That(meter.State, Is.EqualTo(DownState.GettingUp));
        }

        [Test]
        public void JustBeforeTheInvulnerableSecondsHitsStillMiss()
        {
            var meter = DownedMeter();
            meter.Tick(2f);
            meter.Tick(0.75f);

            Assert.That(meter.Hit(10f), Is.EqualTo(DownHit.Missed));
            Assert.That(meter.StateSecondsLeft, Is.EqualTo(0.25f));
        }

        [Test]
        public void AtTheInvulnerableSecondsHitsLandAgain()
        {
            var meter = DownedMeter();
            meter.Tick(2f);
            meter.Tick(1f);

            Assert.That(meter.State, Is.EqualTo(DownState.Standing));
            Assert.That(meter.StateSecondsLeft, Is.EqualTo(0f));
            Assert.That(meter.Hit(10f), Is.EqualTo(DownHit.Taken));
            Assert.That(meter.Value, Is.EqualTo(10f));
        }

        [Test]
        public void ALongTickCarriesTheLeftoverIntoTheNextState()
        {
            var meter = DownedMeter();

            meter.Tick(2.5f);

            Assert.That(meter.State, Is.EqualTo(DownState.GettingUp));
            Assert.That(meter.StateSecondsLeft, Is.EqualTo(0.5f));

            meter = DownedMeter();

            meter.Tick(5f);

            Assert.That(meter.State, Is.EqualTo(DownState.Standing));
        }

        [Test]
        public void ZeroInvulnerableSecondsStandsUpRightAway()
        {
            var meter = new DownMeter(new DownMeterSpec(downMax: 100f, downedSeconds: 1f, getUpInvulnerableSeconds: 0f), 1f);
            meter.Hit(100f);

            meter.Tick(1f);

            Assert.That(meter.State, Is.EqualTo(DownState.Standing));
            Assert.That(meter.Hit(10f), Is.EqualTo(DownHit.Taken));
        }

        [Test]
        public void ZeroDownedSecondsGetsUpOnTheNextTick()
        {
            var meter = new DownMeter(new DownMeterSpec(downMax: 100f, downedSeconds: 0f, getUpInvulnerableSeconds: 1f), 1f);
            meter.Hit(100f);

            meter.Tick(0f);

            Assert.That(meter.State, Is.EqualTo(DownState.GettingUp));
            Assert.That(meter.StateSecondsLeft, Is.EqualTo(1f));
        }

        [Test]
        public void ResetStandsUpAtZero()
        {
            var meter = DownedMeter();
            meter.Tick(2f);

            meter.Reset();

            Assert.That(meter.State, Is.EqualTo(DownState.Standing));
            Assert.That(meter.Value, Is.EqualTo(0f));
            Assert.That(meter.StateSecondsLeft, Is.EqualTo(0f));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void ABadResistanceIsRefused(float downResistance)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DownMeter(_spec, downResistance));
        }

        [Test]
        public void AMissingSpecIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new DownMeter(null, 1f));
        }

        [Test]
        public void ABadSpecIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DownMeterSpec(downMax: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DownMeterSpec(decayPerSecond: -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DownMeterSpec(downedSeconds: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DownMeterSpec(getUpInvulnerableSeconds: float.PositiveInfinity));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void ABadDownPowerIsRefused(float downPower)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Meter().Hit(downPower));
        }

        [TestCase(-0.1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void ABadTickIsRefused(float deltaSeconds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Meter().Tick(deltaSeconds));
        }
    }
}
