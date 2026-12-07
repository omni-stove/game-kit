using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Navigation;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class PathFollowerTests
    {
        [Test]
        public void ItMovesTheGivenDistanceTowardTheNextPoint()
        {
            var path = new PathFollower(new[] { new Vector2(10f, 0f) });
            var position = Vector2.Zero;

            var status = path.Advance(ref position, 4f);

            Assert.That(status, Is.EqualTo(PathFollowStatus.Moving));
            Assert.That(position, Is.EqualTo(new Vector2(4f, 0f)));
            Assert.That(path.NextIndex, Is.Zero);
            Assert.That(path.Finished, Is.False);
        }

        [Test]
        public void TheDistanceLeftAtACornerCarriesOntoTheNextLeg()
        {
            var path = new PathFollower(new[] { new Vector2(3f, 0f), new Vector2(3f, 10f) });
            var position = Vector2.Zero;

            var status = path.Advance(ref position, 5f);

            Assert.That(status, Is.EqualTo(PathFollowStatus.Moving));
            Assert.That(position.X, Is.EqualTo(3f).Within(1e-5f));
            Assert.That(position.Y, Is.EqualTo(2f).Within(1e-5f));
            Assert.That(path.NextIndex, Is.EqualTo(1));
        }

        [Test]
        public void ItArrivesOnTheLastPointAndStaysThere()
        {
            var path = new PathFollower(new[] { new Vector2(1f, 0f), new Vector2(1f, 1f) });
            var position = Vector2.Zero;

            Assert.That(path.Advance(ref position, 5f), Is.EqualTo(PathFollowStatus.Arrived));
            Assert.That(position, Is.EqualTo(new Vector2(1f, 1f)));
            Assert.That(path.Finished, Is.True);

            Assert.That(path.Advance(ref position, 5f), Is.EqualTo(PathFollowStatus.Arrived));
            Assert.That(position, Is.EqualTo(new Vector2(1f, 1f)), "a finished path no longer moves the body");
        }

        [Test]
        public void StartingPastTheFirstPointSkipsIt()
        {
            var path = new PathFollower(new[] { new Vector2(0f, 0f), new Vector2(0f, -2f) }, 1);
            var position = new Vector2(0f, 0f);

            path.Advance(ref position, 1f);

            Assert.That(position, Is.EqualTo(new Vector2(0f, -1f)));
        }

        [Test]
        public void APointAlreadyReachedIsPassedEvenWithNoDistance()
        {
            var path = new PathFollower(new[] { new Vector2(2f, 2f), new Vector2(4f, 2f) });
            var position = new Vector2(2f, 2f);

            var status = path.Advance(ref position, 0f);

            Assert.That(status, Is.EqualTo(PathFollowStatus.Moving));
            Assert.That(path.NextIndex, Is.EqualTo(1));
            Assert.That(position, Is.EqualTo(new Vector2(2f, 2f)));
        }

        [Test]
        public void ARefusedPointStopsTheBodyBeforeItAfterWhatItWalked()
        {
            var wall = new Vector2(2f, 0f);
            var path = new PathFollower(new[] { new Vector2(1f, 0f), wall, new Vector2(3f, 0f) });
            var position = Vector2.Zero;

            var status = path.Advance(ref position, 5f, point => point != wall);

            Assert.That(status, Is.EqualTo(PathFollowStatus.Blocked));
            Assert.That(position, Is.EqualTo(new Vector2(1f, 0f)));
            Assert.That(path.NextIndex, Is.EqualTo(1), "the refused point stays next, so the caller can retry or replan");
        }

        [Test]
        public void ItFollowsFromWhereverTheBodyWasPushed()
        {
            var path = new PathFollower(new[] { new Vector2(10f, 0f) });
            var position = new Vector2(10f, 6f);

            path.Advance(ref position, 2f);

            Assert.That(position.X, Is.EqualTo(10f));
            Assert.That(position.Y, Is.EqualTo(4f).Within(1e-5f));
        }

        [Test]
        public void ThePointsAreCopiedSoTheCallerCanReuseTheList()
        {
            var points = new List<Vector2> { new Vector2(1f, 0f) };
            var path = new PathFollower(points);
            points[0] = new Vector2(-1f, 0f);

            Assert.That(path.Points[0], Is.EqualTo(new Vector2(1f, 0f)));
        }

        [Test]
        public void AnEmptyPathHasAlreadyArrived()
        {
            var path = new PathFollower(Array.Empty<Vector2>());
            var position = new Vector2(1f, 1f);

            Assert.That(path.Finished, Is.True);
            Assert.That(path.Advance(ref position, 1f), Is.EqualTo(PathFollowStatus.Arrived));
            Assert.That(position, Is.EqualTo(new Vector2(1f, 1f)));
        }

        [Test]
        public void BadPointsAndStartsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new PathFollower(null));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new PathFollower(new[] { new Vector2(float.NaN, 0f) })).ParamName,
                Is.EqualTo("points"));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PathFollower(new[] { Vector2.Zero }, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PathFollower(new[] { Vector2.Zero }, 2));
            Assert.That(new PathFollower(new[] { Vector2.Zero }, 1).Finished, Is.True);
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void ADistanceThatIsNotANonNegativeNumberIsRefused(float distance)
        {
            var path = new PathFollower(new[] { new Vector2(1f, 0f) });
            var position = Vector2.Zero;

            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => path.Advance(ref position, distance)).ParamName, Is.EqualTo("distance"));
        }
    }
}
