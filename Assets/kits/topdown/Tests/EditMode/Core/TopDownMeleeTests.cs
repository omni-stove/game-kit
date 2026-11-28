using System;
using System.Numerics;
using NUnit.Framework;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TopDownMeleeTests
    {
        private static readonly Vector3 _forward = new Vector3(0f, 0f, 1f);
        private static readonly TopDownAttackSpec _swing = new TopDownAttackSpec(2f, 90f, 10, 0f, 1f);

        [Test]
        public void ReachesATargetInFrontWithinTheRangeAndTheTargetRadius()
        {
            Assert.That(TopDownMelee.Reaches(Vector3.Zero, _forward, _swing, new Vector3(0f, 0f, 1.9f), 0f), Is.True);
            Assert.That(TopDownMelee.Reaches(Vector3.Zero, _forward, _swing, new Vector3(0f, 0f, 2.4f), 0.5f), Is.True);
            Assert.That(TopDownMelee.Reaches(Vector3.Zero, _forward, _swing, new Vector3(0f, 0f, 2.6f), 0.5f), Is.False);
        }

        [Test]
        public void MeasuresOnThePlaneSoHeightDoesNotMatter()
        {
            Assert.That(TopDownMelee.Reaches(Vector3.Zero, new Vector3(0f, 5f, 1f), _swing, new Vector3(0f, 3f, 1.5f), 0f), Is.True);
        }

        [Test]
        public void MissesOutsideTheArcAndBehind()
        {
            Assert.That(TopDownMelee.Reaches(Vector3.Zero, _forward, _swing, new Vector3(1f, 0f, 1.01f), 0f), Is.True, "just inside 45 degrees");
            Assert.That(TopDownMelee.Reaches(Vector3.Zero, _forward, _swing, new Vector3(1f, 0f, 0.9f), 0f), Is.False);
            Assert.That(TopDownMelee.Reaches(Vector3.Zero, _forward, _swing, new Vector3(0f, 0f, -1f), 0f), Is.False);
        }

        [Test]
        public void AFullCircleReachesEveryDirectionAndAnOverlapAlwaysReaches()
        {
            var circle = new TopDownAttackSpec(2f, TopDownAttackSpec.MaxArcDegrees, 10, 0f, 1f);

            Assert.That(TopDownMelee.Reaches(Vector3.Zero, _forward, circle, new Vector3(0f, 0f, -1.5f), 0f), Is.True);
            Assert.That(TopDownMelee.Reaches(Vector3.Zero, Vector3.Zero, _swing, Vector3.Zero, 0f), Is.True);
            Assert.That(TopDownMelee.Reaches(Vector3.Zero, Vector3.Zero, _swing, new Vector3(0f, 0f, 1f), 0f), Is.False, "no facing, no arc");
        }

        [Test]
        public void RefusesBadArguments()
        {
            Assert.Throws<ArgumentNullException>(() => TopDownMelee.Reaches(Vector3.Zero, _forward, null, Vector3.Zero, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => TopDownMelee.Reaches(Vector3.Zero, _forward, _swing, Vector3.Zero, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TopDownAttackSpec(2f, 0f, 10, 0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TopDownAttackSpec(2f, 361f, 10, 0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TopDownAttackSpec(2f, 90f, 10, 0f, 0f), "a swing that never comes back");
        }
    }
}
