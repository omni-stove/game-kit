using System;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class RailRunnerTests
    {
        private const float _tolerance = 1e-4f;
        private const float _step = 1f / 60f;

        [Test]
        public void TheRunnerReachesTheEndAfterTheLengthOverTheSpeed()
        {
            var runner = new RailRunner(RailPathTests.Straight(20f, 5f, 5f));

            runner.Advance(3.9f);
            Assert.That(runner.IsFinished, Is.False);
            Assert.That(runner.Distance, Is.EqualTo(19.5f).Within(_tolerance));

            runner.Advance(0.2f);
            Assert.That(runner.IsFinished, Is.True);
            Assert.That(runner.Distance, Is.EqualTo(runner.Path.Length));
            Assert.That(runner.Seconds, Is.EqualTo(4f).Within(_tolerance), "the time stops at the end, not at the last step");
        }

        [Test]
        public void SteppingAtSixtyASecondArrivesAtTheDuration()
        {
            var runner = new RailRunner(RailPathTests.Straight(20f, 5f, 5f));
            var steps = 0;

            while (!runner.IsFinished && steps < 1000)
            {
                runner.Advance(_step);
                steps++;
            }

            Assert.That(steps, Is.InRange(240, 241));
            Assert.That(runner.Seconds, Is.EqualTo(4f).Within(1e-3f));
        }

        [Test]
        public void EachSegmentIsCrossedAtItsOwnSpeed()
        {
            var runner = new RailRunner(RailPathTests.Straight(20f, 5f, 10f));

            runner.Advance(1f);
            Assert.That(runner.Distance, Is.EqualTo(5f).Within(_tolerance));
            Assert.That(runner.Speed, Is.EqualTo(5f));

            runner.Advance(1.5f);
            Assert.That(runner.Distance, Is.EqualTo(15f).Within(_tolerance), "1 s to the boundary at speed 5, then 0.5 s at speed 10");
            Assert.That(runner.Speed, Is.EqualTo(10f));

            runner.Advance(1f);
            Assert.That(runner.IsFinished, Is.True);
            Assert.That(runner.Seconds, Is.EqualTo(3f).Within(_tolerance));
        }

        [Test]
        public void AScaleMultipliesTheSegmentSpeed()
        {
            var runner = new RailRunner(RailPathTests.Straight(20f, 5f, 5f));

            Assert.That(runner.Advance(1f, 2f), Is.EqualTo(10f).Within(_tolerance));
            Assert.That(runner.Advance(1f, 0.5f), Is.EqualTo(2.5f).Within(_tolerance));
        }

        [Test]
        public void AFinishedRunnerStaysAtTheEnd()
        {
            var runner = new RailRunner(RailPathTests.Straight(20f, 5f, 5f));
            runner.Advance(10f);

            Assert.That(runner.Advance(1f), Is.EqualTo(0f));
            Assert.That(runner.Distance, Is.EqualTo(runner.Path.Length));
            Assert.That(runner.Seconds, Is.EqualTo(4f).Within(_tolerance));
        }

        [Test]
        public void TheShippedPathEndsAtItsDuration()
        {
            var path = PathCatalog.Default.Find(PathCatalog.OpeningId);
            var runner = new RailRunner(path);

            runner.Advance(path.Duration - 0.1f);
            Assert.That(runner.IsFinished, Is.False);

            runner.Advance(0.2f);
            Assert.That(runner.IsFinished, Is.True);
            Assert.That(runner.Seconds, Is.EqualTo(path.Duration).Within(1e-3f));
        }

        [Test]
        public void ABackwardOrBrokenStepIsRefused()
        {
            var runner = new RailRunner(RailPathTests.Straight(20f, 5f, 5f));

            Assert.Throws<ArgumentOutOfRangeException>(() => runner.Advance(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => runner.Advance(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => runner.Advance(1f, 0f));
            Assert.That(runner.Distance, Is.EqualTo(0f));
        }
    }
}
