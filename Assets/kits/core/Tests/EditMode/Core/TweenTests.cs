using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TweenTests
    {
        private const float _tolerance = 1e-5f;

        [Test]
        public void ANegativeElapsedTimeGivesTheStartValue()
        {
            var tween = new Tween(2f, 10f, 4f, EaseKind.EaseOutBack);

            Assert.That(tween.Value(-1f), Is.EqualTo(2f));
            Assert.That(tween.Value(0f), Is.EqualTo(2f));
            Assert.That(tween.Progress(-1f), Is.EqualTo(0f));
            Assert.That(tween.IsFinished(-1f), Is.False);
        }

        [Test]
        public void ElapsedTimeEqualToTheSecondsGivesTheEndValue()
        {
            var tween = new Tween(2f, 10f, 4f, EaseKind.EaseOutBack);

            Assert.That(tween.Value(4f), Is.EqualTo(10f));
            Assert.That(tween.Progress(4f), Is.EqualTo(1f));
            Assert.That(tween.IsFinished(4f), Is.True);
            Assert.That(tween.IsFinished(3.9f), Is.False);
        }

        [Test]
        public void ElapsedTimeBeyondTheSecondsStaysAtTheEndValue()
        {
            var tween = new Tween(2f, 10f, 4f, EaseKind.EaseOutElastic);

            Assert.That(tween.Value(4.5f), Is.EqualTo(10f));
            Assert.That(tween.Value(100f), Is.EqualTo(10f));
            Assert.That(tween.Value(float.PositiveInfinity), Is.EqualTo(10f));
            Assert.That(tween.Weight(100f), Is.EqualTo(1f));
        }

        [Test]
        public void TheMiddleFollowsTheCurve()
        {
            Assert.That(new Tween(2f, 10f, 4f, EaseKind.Linear).Value(2f), Is.EqualTo(6f).Within(_tolerance));
            Assert.That(new Tween(2f, 10f, 4f, EaseKind.EaseInQuad).Value(2f), Is.EqualTo(4f).Within(_tolerance));

            // 0.5 での EaseOutBack は 1.0876975 なので、0 から 10 へは終了値を越えて 10.876975 になる。
            var back = new Tween(0f, 10f, 2f, EaseKind.EaseOutBack);
            Assert.That(back.Weight(1f), Is.EqualTo(1.0876975f).Within(_tolerance));
            Assert.That(back.Value(1f), Is.EqualTo(10.876975f).Within(1e-4f));

            // 下がる向きでも同じ重みで動く。
            Assert.That(new Tween(10f, 0f, 2f, EaseKind.EaseOutQuad).Value(1f), Is.EqualTo(2.5f).Within(_tolerance));
        }

        [Test]
        public void TheSpecChangesTheCurveOfTheTween()
        {
            var tween = new Tween(0f, 10f, 2f, EaseKind.EaseOutBack, new EaseSpec(backOvershoot: 0f));

            Assert.That(tween.Value(1f), Is.EqualTo(8.75f).Within(1e-4f));
            Assert.That(new Tween(0f, 1f, 1f, EaseKind.Linear).Spec, Is.SameAs(EaseSpec.Default));
        }

        [Test]
        public void AZeroSecondTweenIsAtTheEndFromTheStart()
        {
            var tween = new Tween(2f, 10f, 0f, EaseKind.EaseOutBounce);

            Assert.That(tween.Value(-0.1f), Is.EqualTo(2f));
            Assert.That(tween.Value(0f), Is.EqualTo(10f));
            Assert.That(tween.IsFinished(0f), Is.True);
        }

        [Test]
        public void Vector3TweenMovesEveryAxisTogether()
        {
            var tween = new Vector3Tween(new Vector3(0f, 0f, 0f), new Vector3(2f, 4f, 6f), 2f, EaseKind.Linear);

            Assert.That(tween.Value(-1f), Is.EqualTo(new Vector3(0f, 0f, 0f)));
            AssertNear(tween.Value(1f), new Vector3(1f, 2f, 3f));
            Assert.That(tween.Value(2f), Is.EqualTo(new Vector3(2f, 4f, 6f)));
            Assert.That(tween.Value(3f), Is.EqualTo(new Vector3(2f, 4f, 6f)));
            Assert.That(tween.IsFinished(2f), Is.True);
            Assert.That(tween.Seconds, Is.EqualTo(2f));
            Assert.That(tween.Kind, Is.EqualTo(EaseKind.Linear));
        }

        [Test]
        public void Vector2TweenFollowsTheCurveAndOvershoots()
        {
            var quad = new Vector2Tween(new Vector2(0f, 10f), new Vector2(4f, 2f), 2f, EaseKind.EaseOutQuad);

            Assert.That(quad.Value(-1f), Is.EqualTo(new Vector2(0f, 10f)));
            AssertNear(quad.Value(1f), new Vector2(3f, 4f));
            Assert.That(quad.Value(2f), Is.EqualTo(new Vector2(4f, 2f)));
            Assert.That(quad.Value(5f), Is.EqualTo(new Vector2(4f, 2f)));

            // 重みを 0〜1 に押し込まないので、EaseOutBack は途中で終了値を越える。
            var back = new Vector2Tween(Vector2.Zero, new Vector2(10f, 0f), 2f, EaseKind.EaseOutBack);
            Assert.That(back.Value(1f).X, Is.EqualTo(10.876975f).Within(1e-4f));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var tween = new Tween(0f, 1f, 1f, EaseKind.Linear);

            Assert.Throws<ArgumentOutOfRangeException>(() => tween.Value(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Tween(float.NaN, 1f, 1f, EaseKind.Linear));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Tween(0f, float.PositiveInfinity, 1f, EaseKind.Linear));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Tween(0f, 1f, -1f, EaseKind.Linear));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Tween(0f, 1f, float.NaN, EaseKind.Linear));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Tween(0f, 1f, 1f, (EaseKind)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Vector3Tween(new Vector3(float.NaN, 0f, 0f), Vector3.Zero, 1f, EaseKind.Linear));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Vector2Tween(Vector2.Zero, Vector2.Zero, -1f, EaseKind.Linear));
        }

        private static void AssertNear(Vector3 actual, Vector3 expected)
        {
            Assert.That(actual.X, Is.EqualTo(expected.X).Within(_tolerance));
            Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(_tolerance));
            Assert.That(actual.Z, Is.EqualTo(expected.Z).Within(_tolerance));
        }

        private static void AssertNear(Vector2 actual, Vector2 expected)
        {
            Assert.That(actual.X, Is.EqualTo(expected.X).Within(_tolerance));
            Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(_tolerance));
        }
    }
}
