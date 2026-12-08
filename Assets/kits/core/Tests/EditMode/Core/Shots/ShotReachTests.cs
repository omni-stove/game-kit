using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class ShotReachTests
    {
        private const float _muzzle = 1f;

        [Test]
        public void EachKindReachesAsFarAsItsSpeedAndLifetimeCarryIt()
        {
            var needle = new ShotPatternSpec(ShotKind.Straight, speed: 40f, lifetime: 1.5f, radius: 0.2f);
            var lob = new ShotPatternSpec(ShotKind.Arc, speed: 14f, gravity: 20f, lifetime: 3f, radius: 0.5f);
            var drifter = new ShotPatternSpec(ShotKind.Pod, speed: 4f, turnRate: 60f, lifetime: 6f, burstRadius: 2.5f);

            // 40 x 1.5 + 0.2
            Assert.That(ShotReach.Of(needle, _muzzle), Is.EqualTo(60.2f).Within(1e-4f));

            // 14 x sqrt(2 x 1 / 20) + 0.5
            Assert.That(ShotReach.Of(lob, _muzzle), Is.EqualTo(4.92719f).Within(1e-4f));

            // 4 x 6 + 2.5
            Assert.That(ShotReach.Of(drifter, _muzzle), Is.EqualTo(26.5f).Within(1e-4f));
        }

        [Test]
        public void AShotWithStagesReachesAsFarAsEveryStageCarriesIt()
        {
            var last = new ShotPatternSpec(ShotKind.Straight, speed: 20f, lifetime: 2f, radius: 0.5f);
            var hover = new ShotPatternSpec(ShotKind.Homing, speed: 1f, turnRate: 90f, lifetime: 1f, then: last);
            var first = new ShotPatternSpec(ShotKind.Straight, speed: 10f, lifetime: 0.5f, radius: 0.2f, then: hover);

            // 10 x 0.5 + 1 x 1 + 20 x 2 + 0.5
            Assert.That(ShotReach.Of(first, _muzzle), Is.EqualTo(46.5f).Within(1e-4f));
        }

        [Test]
        public void AStageThatIsAPodReachesAsWideAsItsBurst()
        {
            var pod = new ShotPatternSpec(ShotKind.Pod, speed: 1f, lifetime: 1f, burstRadius: 5f);
            var first = new ShotPatternSpec(ShotKind.Straight, speed: 10f, lifetime: 0.5f, radius: 0.2f, then: pod);

            // 10 x 0.5 + 1 x 1 + 5
            Assert.That(ShotReach.Of(first, _muzzle), Is.EqualTo(11f).Within(1e-4f));
        }

        [Test]
        public void AnArcStopsAtTheFloorOrAtTheEndOfItsLifetime()
        {
            var shortLived = new ShotPatternSpec(ShotKind.Arc, speed: 10f, gravity: 1f, lifetime: 0.5f, radius: 0.25f);
            var longLived = new ShotPatternSpec(ShotKind.Arc, speed: 10f, gravity: 2f, lifetime: 5f, radius: 0.25f);

            Assert.That(ShotReach.Of(shortLived, _muzzle), Is.EqualTo(5.25f).Within(1e-4f), "sqrt(2) seconds to fall, but it lives 0.5");
            Assert.That(ShotReach.Of(longLived, _muzzle), Is.EqualTo(10.25f).Within(1e-4f), "1 second to fall");
            Assert.That(ShotReach.Of(longLived, 0f), Is.EqualTo(0.25f), "from the floor it lands at once");
        }

        [Test]
        public void AHomingShotReachesLikeAStraightOneAndAPlacedOneOnlyAsFarAsItsSize()
        {
            var homing = new ShotPatternSpec(ShotKind.Homing, speed: 20f, turnRate: 90f, lifetime: 2f, radius: 0.5f);
            var instant = new ShotPatternSpec(ShotKind.Homing, speed: 20f, turnRate: float.PositiveInfinity, lifetime: 2f, radius: 0.5f);
            var placed = new ShotPatternSpec(ShotKind.Placed, speed: 0f, radius: 1.5f);

            Assert.That(ShotReach.Of(homing, _muzzle), Is.EqualTo(40.5f));
            Assert.That(ShotReach.Of(instant, _muzzle), Is.EqualTo(40.5f), "an infinite turn rate does not stretch the reach");
            Assert.That(ShotReach.Of(placed, _muzzle), Is.EqualTo(1.5f));
        }

        [Test]
        public void ItNeedsAShotAndAHeightOnOrAboveTheFloor()
        {
            var shot = new ShotPatternSpec(ShotKind.Straight);

            Assert.Throws<ArgumentNullException>(() => ShotReach.Of(null, _muzzle));
            Assert.Throws<ArgumentOutOfRangeException>(() => ShotReach.Of(shot, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => ShotReach.Of(shot, float.NaN));
        }
    }
}
