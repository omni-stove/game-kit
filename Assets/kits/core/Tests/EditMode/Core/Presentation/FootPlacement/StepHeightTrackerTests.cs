using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class StepHeightTrackerTests
    {
        [Test]
        public void TheDefaultsAreTheTunedValuesAndBadOnesAreRejected()
        {
            Assert.That(StepHeightSpec.Default.Frequency, Is.EqualTo(9f));
            Assert.That(StepHeightSpec.Default.MaxLag, Is.EqualTo(0.22f));
            Assert.That(StepHeightSpec.Default.SnapDistance, Is.EqualTo(1f));
            Assert.That(StepHeightSpec.Default.MaxStepSeconds, Is.EqualTo(0.05f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StepHeightSpec(frequency: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StepHeightSpec(maxLag: -0.1f));
            Assert.Throws<ArgumentNullException>(() => new StepHeightTracker(null));
        }

        [Test]
        public void TheFirstHeightIsTakenAsIs()
        {
            var tracker = new StepHeightTracker(StepHeightSpec.Default);

            Assert.That(tracker.Track(2f, 0.016f), Is.EqualTo(2f));
            Assert.That(tracker.IsTracking, Is.True);
        }

        [Test]
        public void AStepUpIsFollowedSmoothlyAndReached()
        {
            var tracker = new StepHeightTracker(StepHeightSpec.Default);
            tracker.Track(0f, 0.016f);

            var first = tracker.Track(0.18f, 0.016f);
            Assert.That(first, Is.GreaterThan(0f).And.LessThan(0.18f));

            for (var i = 0; i < 120; i++)
            {
                tracker.Track(0.18f, 0.016f);
            }

            Assert.That(tracker.Height, Is.EqualTo(0.18f).Within(1e-3f));
        }

        [Test]
        public void ItNeverFallsFartherBehindThanTheLag()
        {
            var spec = new StepHeightSpec(maxLag: 0.1f);
            var tracker = new StepHeightTracker(spec);
            tracker.Track(0f, 0.016f);

            var height = tracker.Track(0.5f, 0.016f);

            Assert.That(height, Is.EqualTo(0.4f).Within(1e-5f));
        }

        [Test]
        public void ClimbingStairsKeepsUpWithTheRiseRate()
        {
            var tracker = new StepHeightTracker(StepHeightSpec.Default);
            var target = 0f;
            tracker.Track(target, 0.016f);
            for (var i = 0; i < 300; i++)
            {
                target += 0.5f * 0.016f;
                tracker.Track(target, 0.016f);
            }

            Assert.That(target - tracker.Height, Is.LessThan(0.01f), "the velocity term removes the steady lag");
        }

        [Test]
        public void AJumpFartherThanTheSnapDistanceIsTakenAtOnce()
        {
            var tracker = new StepHeightTracker(StepHeightSpec.Default);
            tracker.Track(0f, 0.016f);

            Assert.That(tracker.Track(5f, 0.016f), Is.EqualTo(5f));
        }

        [Test]
        public void ResetTakesTheNextHeightAsIs()
        {
            var tracker = new StepHeightTracker(StepHeightSpec.Default);
            tracker.Track(0f, 0.016f);
            tracker.Reset();

            Assert.That(tracker.IsTracking, Is.False);
            Assert.That(tracker.Track(0.3f, 0.016f), Is.EqualTo(0.3f));
        }

        [Test]
        public void NoTimeOrABadTargetLeavesTheHeight()
        {
            var tracker = new StepHeightTracker(StepHeightSpec.Default);
            tracker.Track(0f, 0.016f);

            Assert.That(tracker.Track(0.2f, 0f), Is.EqualTo(0f));
            Assert.That(tracker.Track(float.NaN, 0.016f), Is.EqualTo(0f));
        }
    }
}
