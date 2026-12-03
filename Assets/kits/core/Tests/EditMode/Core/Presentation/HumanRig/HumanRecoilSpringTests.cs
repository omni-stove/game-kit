using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class HumanRecoilSpringTests
    {
        [Test]
        public void TheDefaultsAreTheTunedValuesAndBadOnesAreRejected()
        {
            Assert.That(HumanRecoilSpec.Default.Sharpness, Is.EqualTo(14f));
            Assert.That(HumanRecoilSpec.Default.MaxDegrees, Is.EqualTo(25f));
            Assert.That(HumanRecoilSpec.Default.MaxCameraDistance, Is.EqualTo(30f));
            Assert.That(HumanRecoilSpec.Default.SolvesAt(30.1f), Is.False);
            Assert.That(new HumanRecoilSpec(maxCameraDistance: 0f).SolvesAt(1000f), Is.True);
            Assert.Throws<ArgumentOutOfRangeException>(() => new HumanRecoilSpec(sharpness: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HumanRecoilSpec(maxDegrees: 91f));
            Assert.Throws<ArgumentNullException>(() => new HumanRecoilSpring(null));
        }

        [Test]
        public void APushPeaksAtItsDegreesTowardItsDirection()
        {
            var spring = new HumanRecoilSpring(new HumanRecoilSpec(sharpness: 10f));
            spring.Push(new Vector2(0f, -2f), 8f);

            spring.Step(0.1f);

            Assert.That(spring.Tilt.X, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(spring.Tilt.Y, Is.EqualTo(-8f).Within(1e-3f), "it peaks at 1 / sharpness seconds");
        }

        [Test]
        public void TheFrameRateDoesNotChangeTheTilt()
        {
            var once = new HumanRecoilSpring(HumanRecoilSpec.Default);
            var often = new HumanRecoilSpring(HumanRecoilSpec.Default);
            once.Push(Vector2.UnitX, 10f);
            often.Push(Vector2.UnitX, 10f);

            once.Step(0.12f);
            for (var i = 0; i < 12; i++)
            {
                often.Step(0.01f);
            }

            Assert.That(often.Tilt.X, Is.EqualTo(once.Tilt.X).Within(1e-3f));
        }

        [Test]
        public void ItComesBackToRestAndManyPushesStopAtTheLimit()
        {
            var spring = new HumanRecoilSpring(new HumanRecoilSpec(sharpness: 10f, maxDegrees: 20f));
            for (var i = 0; i < 10; i++)
            {
                spring.Push(Vector2.UnitX, 14f);
            }

            spring.Step(0.1f);
            Assert.That(spring.Tilt.X, Is.EqualTo(20f).Within(1e-3f));
            spring.Step(3f);
            Assert.That(spring.Tilt, Is.EqualTo(Vector2.Zero));
            spring.Push(Vector2.Zero, 10f);
            spring.Step(0.1f);
            Assert.That(spring.Tilt, Is.EqualTo(Vector2.Zero), "a push without a direction does nothing");
        }
    }
}
