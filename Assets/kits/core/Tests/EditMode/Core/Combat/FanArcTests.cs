using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FanArcTests
    {
        private static readonly Vector3 _forward = new Vector3(0f, 0f, 1f);

        [Test]
        public void ContainsAPointInFrontAndNotBehind()
        {
            Assert.That(FanArc.Contains(Vector3.Zero, _forward, 90f, new Vector3(0f, 0f, 5f)), Is.True);
            Assert.That(FanArc.Contains(Vector3.Zero, _forward, 90f, new Vector3(0f, 0f, -5f)), Is.False);
        }

        [Test]
        public void APointExactlyOnTheHalfArcIsInside()
        {
            Assert.That(FanArc.Contains(Vector3.Zero, _forward, 90f, new Vector3(1f, 0f, 1f)), Is.True, "45 degrees right of a 90 degree fan");
            Assert.That(FanArc.Contains(Vector3.Zero, _forward, 90f, new Vector3(-1f, 0f, 1f)), Is.True, "45 degrees left of a 90 degree fan");
            Assert.That(FanArc.Contains(Vector3.Zero, _forward, 60f, new Vector3(0.5f, 0f, 0.8660254f)), Is.True, "30 degrees off a 60 degree fan");
            Assert.That(FanArc.Contains(Vector3.Zero, _forward, 180f, new Vector3(1f, 0f, 0f)), Is.True, "beside a half circle");
        }

        [Test]
        public void APointJustPastTheHalfArcIsOutside()
        {
            Assert.That(FanArc.Contains(Vector3.Zero, _forward, 90f, new Vector3(1f, 0f, 0.98f)), Is.False, "about 45.6 degrees off");
            Assert.That(FanArc.Contains(Vector3.Zero, _forward, 180f, new Vector3(1f, 0f, -0.01f)), Is.False, "just behind a half circle");
        }

        [Test]
        public void MeasuresTheDirectionOnThePlane()
        {
            Assert.That(FanArc.Contains(Vector3.Zero, new Vector3(0f, 5f, 1f), 90f, new Vector3(0f, -3f, 1f)), Is.True);
            Assert.That(FanArc.Contains(new Vector3(0f, 2f, 0f), _forward, 10f, new Vector3(0f, -8f, 1f)), Is.True);
        }

        [Test]
        public void AnOverlappingPointIsInsideWhateverTheFacing()
        {
            Assert.That(FanArc.Contains(Vector3.Zero, _forward, 1f, Vector3.Zero), Is.True, "on the origin");
            Assert.That(FanArc.Contains(Vector3.Zero, _forward, 1f, new Vector3(0f, 3f, 0f)), Is.True, "straight above");
            Assert.That(FanArc.Contains(Vector3.Zero, Vector3.Zero, 1f, new Vector3(0.00005f, 0f, 0f)), Is.True, "closer than a direction can be told, with no facing");
            Assert.That(FanArc.Contains(Vector3.Zero, new Vector3(0f, 1f, 0f), 1f, Vector3.Zero), Is.True, "facing straight up");
        }

        [Test]
        public void AFullCircleIgnoresTheFacing()
        {
            Assert.That(FanArc.Contains(Vector3.Zero, _forward, FanArc.FullCircleDegrees, new Vector3(0f, 0f, -1f)), Is.True);
            Assert.That(FanArc.Contains(Vector3.Zero, Vector3.Zero, FanArc.FullCircleDegrees, new Vector3(0f, 0f, -1f)), Is.True);
            Assert.That(FanArc.Contains(Vector3.Zero, _forward, 720f, new Vector3(0f, 0f, -1f)), Is.True, "more than a circle is a circle");
        }

        [Test]
        public void WithoutAFlatFacingNothingApartIsInside()
        {
            Assert.That(FanArc.Contains(Vector3.Zero, Vector3.Zero, 90f, _forward), Is.False);
            Assert.That(FanArc.Contains(Vector3.Zero, new Vector3(0f, 1f, 0f), 90f, _forward), Is.False);
        }

        [Test]
        public void RefusesNoArcAndValuesThatAreNotFinite()
        {
            Assert.That(FanArc.Contains(Vector3.Zero, _forward, 0f, Vector3.Zero), Is.False, "even an overlap needs an arc");
            Assert.That(FanArc.Contains(Vector3.Zero, _forward, -10f, _forward), Is.False);
            Assert.That(FanArc.Contains(Vector3.Zero, _forward, float.NaN, _forward), Is.False);
            Assert.That(FanArc.Contains(Vector3.Zero, _forward, 90f, new Vector3(float.NaN, 0f, 1f)), Is.False);
            Assert.That(FanArc.Contains(Vector3.Zero, new Vector3(float.PositiveInfinity, 0f, 1f), 90f, _forward), Is.False);
            Assert.That(FanArc.Contains(new Vector3(0f, float.NaN, 0f), _forward, 90f, _forward), Is.False);
        }

        [Test]
        public void ReachesFlatAddsTheTargetRadiusAndCountsTheExactEdge()
        {
            Assert.That(FanArc.ReachesFlat(Vector3.Zero, _forward, 90f, 2f, new Vector3(0f, 0f, 2f), 0f), Is.True, "exactly at the range");
            Assert.That(FanArc.ReachesFlat(Vector3.Zero, _forward, 90f, 2f, new Vector3(0f, 0f, 2.5f), 0.5f), Is.True, "exactly at the range plus the radius");
            Assert.That(FanArc.ReachesFlat(Vector3.Zero, _forward, 90f, 2f, new Vector3(0f, 0f, 2.6f), 0.5f), Is.False);
            Assert.That(FanArc.ReachesFlat(Vector3.Zero, _forward, 90f, 2f, new Vector3(0f, 0f, -1f), 0.5f), Is.False, "in range but behind");
        }

        [Test]
        public void ReachesFlatIgnoresHeight()
        {
            Assert.That(FanArc.ReachesFlat(Vector3.Zero, _forward, 90f, 2f, new Vector3(0f, 30f, 1.5f), 0f), Is.True);
        }

        [Test]
        public void ReachesFlatTreatsAnOverlapAsAHit()
        {
            Assert.That(FanArc.ReachesFlat(Vector3.Zero, Vector3.Zero, 90f, 2f, Vector3.Zero, 0f), Is.True);
            Assert.That(FanArc.ReachesFlat(Vector3.Zero, _forward, 90f, 0f, Vector3.Zero, 0f), Is.True, "no range still touches");
        }

        [Test]
        public void ReachesFlatMissesWhenTheDistanceIsNotANumber()
        {
            Assert.That(FanArc.ReachesFlat(Vector3.Zero, _forward, 90f, 2f, new Vector3(float.NaN, 0f, 1f), 0f), Is.False);
            Assert.That(FanArc.ReachesFlat(new Vector3(float.PositiveInfinity, 0f, 0f), _forward, 90f, 2f, _forward, 0f), Is.False);
        }

        [Test]
        public void ReachesFlatRefusesABadRangeOrRadius()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FanArc.ReachesFlat(Vector3.Zero, _forward, 90f, -1f, _forward, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => FanArc.ReachesFlat(Vector3.Zero, _forward, 90f, float.NaN, _forward, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => FanArc.ReachesFlat(Vector3.Zero, _forward, 90f, float.PositiveInfinity, _forward, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => FanArc.ReachesFlat(Vector3.Zero, _forward, 90f, 2f, _forward, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => FanArc.ReachesFlat(Vector3.Zero, _forward, 90f, 2f, _forward, float.PositiveInfinity));
        }
    }
}
