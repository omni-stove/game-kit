using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class SpeedGaugeTests
    {
        private const float _tolerance = 1e-5f;

        private static Spec Spec => new Spec(gaugeMax: 1f, gaugeDrainPerSecond: 0.5f, gaugeRefillPerSecond: 0.25f, boostScale: 2f, brakeScale: 0.5f);

        [Test]
        public void TheGaugeStartsFull()
        {
            var gauge = new SpeedGauge(Spec);

            Assert.That(gauge.Value, Is.EqualTo(1f));
            Assert.That(gauge.Change, Is.EqualTo(SpeedChange.None));
            Assert.That(gauge.Scale, Is.EqualTo(1f));
        }

        [Test]
        public void BoostingDrainsTheGaugeAndSpeedsUp()
        {
            var gauge = new SpeedGauge(Spec);

            gauge.Step(true, false, 1f);

            Assert.That(gauge.Value, Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(gauge.Change, Is.EqualTo(SpeedChange.Boost));
            Assert.That(gauge.Scale, Is.EqualTo(2f));
        }

        [Test]
        public void BrakingDrainsTheSameGaugeAndSlowsDown()
        {
            var gauge = new SpeedGauge(Spec);

            gauge.Step(true, false, 1f);
            gauge.Step(false, true, 1f);

            Assert.That(gauge.Value, Is.EqualTo(0f).Within(_tolerance));
            Assert.That(gauge.Change, Is.EqualTo(SpeedChange.Brake));
            Assert.That(gauge.Scale, Is.EqualTo(0.5f));
        }

        [Test]
        public void AnEmptyGaugeCannotBeUsed()
        {
            var gauge = new SpeedGauge(Spec);
            gauge.Step(true, false, 3f);

            gauge.Step(true, false, 0.1f);

            Assert.That(gauge.Value, Is.EqualTo(0f));
            Assert.That(gauge.Change, Is.EqualTo(SpeedChange.None));
            Assert.That(gauge.Scale, Is.EqualTo(1f));
        }

        [Test]
        public void TheGaugeRefillsWhileNotUsedUpToItsMax()
        {
            var gauge = new SpeedGauge(Spec);
            gauge.Step(true, false, 2f);

            gauge.Step(false, false, 2f);
            Assert.That(gauge.Value, Is.EqualTo(0.5f).Within(_tolerance));

            gauge.Step(false, false, 10f);
            Assert.That(gauge.Value, Is.EqualTo(1f));
        }

        [Test]
        public void HoldingBothUsesNeither()
        {
            var gauge = new SpeedGauge(Spec);
            gauge.Step(true, false, 1f);

            gauge.Step(true, true, 1f);

            Assert.That(gauge.Change, Is.EqualTo(SpeedChange.None));
            Assert.That(gauge.Scale, Is.EqualTo(1f));
            Assert.That(gauge.Value, Is.EqualTo(0.75f).Within(_tolerance));
        }
    }
}
