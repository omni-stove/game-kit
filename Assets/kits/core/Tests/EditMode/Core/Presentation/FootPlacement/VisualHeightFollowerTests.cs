using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class VisualHeightFollowerTests
    {
        private const float _tolerance = 1e-5f;

        private static readonly FootPlacementSpec _spec = new FootPlacementSpec(heightFollowSpeed: 10f, snapHeightDifference: 1f);

        [Test]
        public void TheFirstStepTakesTheBodyHeight()
        {
            var follower = new VisualHeightFollower(_spec);

            Assert.That(follower.HasHeight, Is.False);
            Assert.That(follower.Step(3f, true, 0.1f), Is.EqualTo(3f));
            Assert.That(follower.HasHeight, Is.True);
            Assert.That(follower.Offset, Is.Zero);
        }

        [Test]
        public void AStepUpIsFollowedSmoothly()
        {
            var follower = new VisualHeightFollower(_spec);
            follower.Step(0f, true, 0.1f);

            // 0.3 + (0 - 0.3) * e^-1
            Assert.That(follower.Step(0.3f, true, 0.1f), Is.EqualTo(0.189636f).Within(_tolerance));
            Assert.That(follower.Offset, Is.EqualTo(-0.110364f).Within(_tolerance));

            // 0.3 + (0.189636 - 0.3) * e^-1
            Assert.That(follower.Step(0.3f, true, 0.1f), Is.EqualTo(0.259399f).Within(_tolerance));
        }

        [Test]
        public void AStepDownIsFollowedSmoothly()
        {
            var follower = new VisualHeightFollower(_spec);
            follower.Step(1f, true, 0.1f);

            // 0.7 + (1 - 0.7) * e^-0.5
            Assert.That(follower.Step(0.7f, true, 0.05f), Is.EqualTo(0.881959f).Within(_tolerance));
        }

        [Test]
        public void TheCurveIsTheSameForAnyFrameLength()
        {
            var coarse = new VisualHeightFollower(_spec);
            var fine = new VisualHeightFollower(_spec);
            coarse.Step(0f, true, 0f);
            fine.Step(0f, true, 0f);

            coarse.Step(0.3f, true, 0.06f);
            for (var i = 0; i < 6; i++)
            {
                fine.Step(0.3f, true, 0.01f);
            }

            Assert.That(fine.Height, Is.EqualTo(coarse.Height).Within(_tolerance));

            // 0.3 - 0.3 * e^-0.6
            Assert.That(coarse.Height, Is.EqualTo(0.135357f).Within(_tolerance));
        }

        [Test]
        public void AZeroLengthFrameDoesNotMove()
        {
            var follower = new VisualHeightFollower(_spec);
            follower.Step(0f, true, 0.1f);

            Assert.That(follower.Step(0.3f, true, 0f), Is.Zero);
        }

        [Test]
        public void ADifferenceAboveTheLimitIsMatchedAtOnce()
        {
            var follower = new VisualHeightFollower(_spec);
            follower.Step(0f, true, 0.1f);

            Assert.That(follower.Step(5f, true, 0.1f), Is.EqualTo(5f), "a teleport");
            Assert.That(follower.Step(3.5f, true, 0.1f), Is.EqualTo(3.5f), "a fall");
            Assert.That(follower.Offset, Is.Zero);
        }

        [Test]
        public void ADifferenceAtTheLimitIsStillFollowed()
        {
            var follower = new VisualHeightFollower(_spec);
            follower.Step(0f, true, 0.1f);

            // 1 - 1 * e^-1
            Assert.That(follower.Step(1f, true, 0.1f), Is.EqualTo(0.632121f).Within(_tolerance));
        }

        [Test]
        public void TheHeightIsMatchedWhileNotGrounded()
        {
            var follower = new VisualHeightFollower(_spec);
            follower.Step(0f, true, 0.1f);

            Assert.That(follower.Step(0.3f, false, 0.1f), Is.EqualTo(0.3f));
            Assert.That(follower.Step(0.5f, false, 0.1f), Is.EqualTo(0.5f));
        }

        [Test]
        public void SnapAndClearResetTheHeight()
        {
            var follower = new VisualHeightFollower(_spec);
            follower.Step(0f, true, 0.1f);
            follower.SnapTo(2f);

            Assert.That(follower.Height, Is.EqualTo(2f));
            Assert.That(follower.Offset, Is.Zero);

            follower.Clear();

            Assert.That(follower.HasHeight, Is.False);
            Assert.That(follower.Step(0.2f, true, 0.1f), Is.EqualTo(0.2f));
        }

        [Test]
        public void InvalidValuesAreRejected()
        {
            var follower = new VisualHeightFollower(_spec);

            Assert.Throws<ArgumentNullException>(() => new VisualHeightFollower(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => follower.Step(float.NaN, true, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => follower.Step(0f, true, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => follower.SnapTo(float.PositiveInfinity));
        }
    }
}
