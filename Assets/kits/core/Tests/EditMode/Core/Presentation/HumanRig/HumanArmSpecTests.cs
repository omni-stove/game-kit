using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class HumanArmSpecTests
    {
        [Test]
        public void TheDefaultsAreTheTunedValues()
        {
            var spec = HumanArmSpec.Default;

            Assert.That(spec.PalmMeters, Is.EqualTo(0.08f));
            Assert.That(spec.StartFlexDegrees, Is.EqualTo(45f));
            Assert.That(spec.ForearmTwist, Is.EqualTo(0.6f));
            Assert.That(spec.FingerCurlDegrees, Is.EqualTo(40f));
            Assert.That(spec.MaxReach, Is.EqualTo(0.96f));
        }

        [Test]
        public void ValuesOutsideTheirRangeAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HumanArmSpec(palmMeters: -0.01f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HumanArmSpec(palmMeters: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HumanArmSpec(startFlexDegrees: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HumanArmSpec(startFlexDegrees: 91f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HumanArmSpec(forearmTwist: 1.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HumanArmSpec(fingerCurlDegrees: -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HumanArmSpec(maxReach: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HumanArmSpec(maxReach: 1.01f));
        }
    }
}
