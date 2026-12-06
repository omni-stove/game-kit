using System;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    public sealed class WeaponWallClearanceTests
    {
        [Test]
        public void NothingWhenNotInTheWall()
        {
            var clearance = WeaponWallClearance.Resolve(0f, 1f, 0.3f, 60f);
            Assert.That(clearance.PullMeters, Is.EqualTo(0f));
            Assert.That(clearance.TiltDegrees, Is.EqualTo(0f));
        }

        [Test]
        public void PullsBackFirstWithinTheLimit()
        {
            var clearance = WeaponWallClearance.Resolve(0.2f, 1f, 0.3f, 60f);
            Assert.That(clearance.PullMeters, Is.EqualTo(0.2f).Within(1e-5f));
            Assert.That(clearance.TiltDegrees, Is.EqualTo(0f));
        }

        [Test]
        public void TiltsUpWhatPullingCannotClear()
        {
            var clearance = WeaponWallClearance.Resolve(0.8f, 1f, 0.3f, 90f);
            Assert.That(clearance.PullMeters, Is.EqualTo(0.3f).Within(1e-5f));
            var reachLost = 1f - (float)Math.Cos(clearance.TiltDegrees * Math.PI / 180.0);
            Assert.That(reachLost, Is.EqualTo(0.5f).Within(1e-4f));
        }

        [Test]
        public void TiltStopsAtItsLimit()
        {
            var clearance = WeaponWallClearance.Resolve(5f, 1f, 0.3f, 60f);
            Assert.That(clearance.TiltDegrees, Is.EqualTo(60f));
        }

        [Test]
        public void ApproachMovesTowardTheTargetWithoutOvershooting()
        {
            var next = WeaponWallClearance.Approach(0f, 1f, 10f, 0.016f);
            Assert.That(next, Is.GreaterThan(0f).And.LessThan(1f));
            Assert.That(WeaponWallClearance.Approach(0f, 1f, 10f, 10f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(WeaponWallClearance.Approach(0.5f, 1f, 10f, 0f), Is.EqualTo(0.5f));
        }
    }
}
