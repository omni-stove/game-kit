using System;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    public sealed class ShotSpecTests
    {
        private const float _tolerance = 1e-4f;

        [Test]
        public void AWideShotFansAroundStraightUp()
        {
            var shot = new ShotSpec(3, 24f, 0f, 600f, 1, 0.1f, 4f, "shot.wide");

            Assert.That(shot.HeadingOf(0), Is.EqualTo(78f).Within(_tolerance));
            Assert.That(shot.HeadingOf(1), Is.EqualTo(90f).Within(_tolerance));
            Assert.That(shot.HeadingOf(2), Is.EqualTo(102f).Within(_tolerance));
            Assert.That(shot.OffsetOf(0), Is.Zero);
            Assert.That(shot.OffsetOf(2), Is.Zero);
        }

        [Test]
        public void AFocusedShotLinesUpSideBySide()
        {
            var shot = new ShotSpec(2, 0f, 12f, 720f, 2, 0.1f, 4f, "shot.focused");

            Assert.That(shot.HeadingOf(0), Is.EqualTo(90f));
            Assert.That(shot.HeadingOf(1), Is.EqualTo(90f));
            Assert.That(shot.OffsetOf(0), Is.EqualTo(-6f).Within(_tolerance));
            Assert.That(shot.OffsetOf(1), Is.EqualTo(6f).Within(_tolerance));
        }

        [Test]
        public void ASingleBulletGoesStraightUpFromTheShip()
        {
            var shot = new ShotSpec(1, 30f, 10f, 600f, 1, 0.1f, 4f, null);

            Assert.That(shot.HeadingOf(0), Is.EqualTo(ShotSpec.Up));
            Assert.That(shot.OffsetOf(0), Is.Zero);
            Assert.That(shot.VisualId, Is.Empty);
        }

        [TestCase(0, 0f, 600f, 1, 0.1f, "count")]
        [TestCase(1, 200f, 600f, 1, 0.1f, "spread")]
        [TestCase(1, 0f, 0f, 1, 0.1f, "speed")]
        [TestCase(1, 0f, 600f, 0, 0.1f, "damage")]
        [TestCase(1, 0f, 600f, 1, 0f, "interval")]
        public void AWrongValueIsRefusedByName(int count, float spread, float speed, int damage, float interval, string name)
        {
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => _ = new ShotSpec(count, spread, 0f, speed, damage, interval, 4f, null));

            Assert.That(e.ParamName, Is.EqualTo(name));
        }
    }
}
