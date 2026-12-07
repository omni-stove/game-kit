using System;
using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class PlatformMotionTests
    {
        private const float _tolerance = 1e-5f;

        [Test]
        public void TheDefaultIsAStillPlatform()
        {
            Assert.That(default(PlatformMotion), Is.EqualTo(PlatformMotion.None));
            Assert.That(PlatformMotion.None.IsStill, Is.True);
            Assert.That(PlatformMotion.None.Carry(new Vector3(3f, 4f, 5f)), Is.EqualTo(new Vector3(3f, 4f, 5f)));
            Assert.That(PlatformMotion.None.Turn(1.5f), Is.EqualTo(1.5f));
        }

        [Test]
        public void ASlidingPlatformCarriesEveryPointByItsTranslation()
        {
            var motion = new PlatformMotion(new Vector3(10f, 0f, 10f), new Vector3(0.5f, 0.25f, -1f), 0f);

            Assert.That(motion.IsStill, Is.False);
            Assert.That(motion.Carry(new Vector3(1f, 2f, 3f)), Is.EqualTo(new Vector3(1.5f, 2.25f, 2f)));
            Assert.That(motion.Displacement(new Vector3(-7f, 0f, 9f)), Is.EqualTo(new Vector3(0.5f, 0.25f, -1f)));
        }

        [Test]
        public void ATurnRotatesAroundThePivotAndThenSlides()
        {
            var quarter = MathF.PI / 2f;
            var motion = new PlatformMotion(new Vector3(1f, 0f, 1f), new Vector3(0f, 2f, 0f), quarter);

            var carried = motion.Carry(new Vector3(1f, 5f, 2f));
            var displacement = motion.Displacement(new Vector3(1f, 5f, 2f));

            Assert.That(carried.X, Is.EqualTo(2f).Within(_tolerance));
            Assert.That(carried.Y, Is.EqualTo(7f).Within(_tolerance));
            Assert.That(carried.Z, Is.EqualTo(1f).Within(_tolerance));
            Assert.That(displacement.X, Is.EqualTo(1f).Within(_tolerance));
            Assert.That(displacement.Y, Is.EqualTo(2f).Within(_tolerance));
            Assert.That(displacement.Z, Is.EqualTo(-1f).Within(_tolerance));
            Assert.That(motion.Turn(0.25f), Is.EqualTo(0.25f + quarter));
        }

        [Test]
        public void RotateYTurnsTheSameWayAsUnity()
        {
            var quarter = MathF.PI / 2f;

            var right = PlatformMotion.RotateY(Vector3.UnitX, quarter);
            var forward = PlatformMotion.RotateY(Vector3.UnitZ, quarter);

            // Unity の Quaternion.Euler(0, 90, 0) は前 (+Z) を右 (+X) へ、右を後ろ (-Z) へ向ける
            Assert.That(forward.X, Is.EqualTo(1f).Within(_tolerance));
            Assert.That(forward.Z, Is.EqualTo(0f).Within(_tolerance));
            Assert.That(right.X, Is.EqualTo(0f).Within(_tolerance));
            Assert.That(right.Z, Is.EqualTo(-1f).Within(_tolerance));
            Assert.That(PlatformMotion.RotateY(new Vector3(1f, 2f, 3f), 0f), Is.EqualTo(new Vector3(1f, 2f, 3f)));
        }

        [Test]
        public void ATurnInPlaceIsNotStill()
        {
            Assert.That(new PlatformMotion(Vector3.Zero, Vector3.Zero, 0.1f).IsStill, Is.False);
            Assert.That(new PlatformMotion(new Vector3(5f, 0f, 5f), Vector3.Zero, 0f).IsStill, Is.True);
        }

        [Test]
        public void MotionsWithTheSameValuesAreEqual()
        {
            var a = new PlatformMotion(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f), 0.5f);
            var b = new PlatformMotion(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f), 0.5f);
            var c = new PlatformMotion(new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f), 0.25f);

            Assert.That(a == b, Is.True);
            Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
            Assert.That(a != c, Is.True);
            Assert.That(a.Equals((object)b), Is.True);
            Assert.That(a.Equals("not a motion"), Is.False);
        }

        [Test]
        public void TheMotionRejectsValuesThatAreNotFinite()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlatformMotion(new Vector3(float.NaN, 0f, 0f), Vector3.Zero, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlatformMotion(Vector3.Zero, new Vector3(0f, float.PositiveInfinity, 0f), 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlatformMotion(Vector3.Zero, Vector3.Zero, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlatformMotion(Vector3.Zero, Vector3.Zero, float.NegativeInfinity));
        }
    }
}
