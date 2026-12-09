using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ShotArcTests
    {
        private const float _near = 1e-4f;

        [Test]
        public void OnFlatGroundTheLowArcAndTheHighArcAddUpToARightAngle()
        {
            // 速さ 20・重力 10・距離 20 では tan = (400 ± √120000) / 200 で、15 度と 75 度になる。
            var spec = Lob(speed: 20f, gravity: 10f);

            var low = ShotArc.LaunchToward(Vector3.Zero, new Vector3(20f, 0f, 0f), spec);
            var high = ShotArc.LaunchToward(Vector3.Zero, new Vector3(20f, 0f, 0f), spec, high: true);

            Assert.That(Degrees(low), Is.EqualTo(15f).Within(1e-3f));
            Assert.That(Degrees(high), Is.EqualTo(75f).Within(1e-3f));
            Assert.That(low.Z, Is.EqualTo(0f));
            Assert.That(low.Length(), Is.EqualTo(1f).Within(_near));
            Assert.That(high.Length(), Is.EqualTo(1f).Within(_near));
        }

        [Test]
        public void BothArcsPassThroughATargetAboveAndToTheSide()
        {
            var spec = Lob(speed: 18f, gravity: 9.5f);
            var from = new Vector3(1f, 2f, -3f);
            var target = new Vector3(7f, 5f, 5f);

            Assert.That(HeightOver(from, target, spec, ShotArc.LaunchToward(from, target, spec)), Is.EqualTo(target.Y).Within(1e-3f));
            Assert.That(HeightOver(from, target, spec, ShotArc.LaunchToward(from, target, spec, true)), Is.EqualTo(target.Y).Within(1e-3f));
        }

        [Test]
        public void TheShotHeadsTowardTheTargetAcrossTheGround()
        {
            var direction = ShotArc.LaunchToward(Vector3.Zero, new Vector3(-3f, 0f, 4f), Lob(speed: 20f, gravity: 10f));

            var flat = Vector3.Normalize(new Vector3(direction.X, 0f, direction.Z));
            Assert.That(flat.X, Is.EqualTo(-0.6f).Within(_near));
            Assert.That(flat.Z, Is.EqualTo(0.8f).Within(_near));
            Assert.That(direction.Y, Is.GreaterThan(0f));
        }

        [Test]
        public void ATargetOutOfReachIsShotAtFortyFiveDegrees()
        {
            // 速さ 14・重力 20 で平らな所に届くのは 14 x 14 / 20 = 9.8 まで。
            var direction = ShotArc.LaunchToward(Vector3.Zero, new Vector3(0f, 0f, 10f), Lob(speed: 14f, gravity: 20f));

            Assert.That(direction.X, Is.EqualTo(0f));
            Assert.That(direction.Y, Is.EqualTo(MathF.Sqrt(0.5f)).Within(_near));
            Assert.That(direction.Z, Is.EqualTo(MathF.Sqrt(0.5f)).Within(_near));
        }

        [Test]
        public void AShotThatDoesNotFallOrATargetStraightAboveIsAimedStraightAtIt()
        {
            var straight = new ShotPatternSpec(ShotKind.Straight, speed: 20f);

            AssertNear(ShotArc.LaunchToward(Vector3.Zero, new Vector3(0f, 3f, 4f), straight), new Vector3(0f, 0.6f, 0.8f));
            AssertNear(ShotArc.LaunchToward(Vector3.Zero, new Vector3(0f, -5f, 0f), Lob(20f, 10f)), new Vector3(0f, -1f, 0f));
            AssertNear(ShotArc.LaunchToward(Vector3.One, Vector3.One, Lob(20f, 10f)), Vector3.UnitY);
        }

        // 重力を持つほかの種類 (落ちながら誘導する弾など) は撃ち方が弧でないので、打ち上げずに目標へまっすぐ向ける。
        [Test]
        public void AFallingShotThatIsNotAnArcIsAimedStraightAtTheTarget()
        {
            var homing = new ShotPatternSpec(ShotKind.Homing, speed: 20f, turnRate: 90f, gravity: 10f);

            AssertNear(ShotArc.LaunchToward(Vector3.Zero, new Vector3(0f, 3f, 4f), homing), new Vector3(0f, 0.6f, 0.8f));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var spec = Lob(20f, 10f);
            Assert.Throws<ArgumentNullException>(() => ShotArc.LaunchToward(Vector3.Zero, Vector3.One, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => ShotArc.LaunchToward(new Vector3(float.NaN, 0f, 0f), Vector3.One, spec));
            Assert.Throws<ArgumentOutOfRangeException>(() => ShotArc.LaunchToward(Vector3.Zero, new Vector3(0f, float.PositiveInfinity, 0f), spec));
        }

        private static void AssertNear(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(_near), actual + " should be " + expected);
        }

        private static ShotPatternSpec Lob(float speed, float gravity)
        {
            return new ShotPatternSpec(ShotKind.Arc, speed: speed, gravity: gravity);
        }

        private static float Degrees(Vector3 direction)
        {
            var flat = MathF.Sqrt((direction.X * direction.X) + (direction.Z * direction.Z));
            return MathF.Atan2(direction.Y, flat) * 180f / MathF.PI;
        }

        // 放物線の式で、目標の真上 (横の距離が同じ所) を通るときの高さを求める。
        private static float HeightOver(Vector3 from, Vector3 target, ShotPatternSpec spec, Vector3 direction)
        {
            var distance = new Vector2(target.X - from.X, target.Z - from.Z).Length();
            var flatSpeed = spec.Speed * new Vector2(direction.X, direction.Z).Length();
            var t = distance / flatSpeed;
            return from.Y + (spec.Speed * direction.Y * t) - (0.5f * spec.Gravity * t * t);
        }
    }
}
