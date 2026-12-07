using System;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class VerticalStepTests
    {
        private const float _dt = 1f / 60f;

        [Test]
        public void AStepMovesByTheAverageOfTheSpeedsAtItsStartAndEnd()
        {
            var speed = 10f;

            var moved = VerticalStep.Advance(ref speed, 30f, 20f, _dt);

            // 10 から 30·(1/60) = 0.5 減って 9.5。進むのは (10 + 9.5) / 2 · (1/60)。
            Assert.That(speed, Is.EqualTo(9.5f).Within(1e-5f));
            Assert.That(moved, Is.EqualTo(19.5f / 2f / 60f).Within(1e-6f));
        }

        [TestCase(60)]
        [TestCase(30)]
        [TestCase(144)]
        [TestCase(7)]
        public void TheApexOfAJumpLandsOnTheConfiguredHeightWhateverTheStepLength(int stepsPerSecond)
        {
            var arc = new JumpArc(1.8f, 0.35f);
            var dt = 1f / stepsPerSecond;
            var speed = arc.JumpSpeed;
            var height = 0f;
            var peak = 0f;
            while (speed > 0f)
            {
                height += VerticalStep.Advance(ref speed, arc.Gravity, float.PositiveInfinity, dt);
                peak = Math.Max(peak, height);
            }

            // 平均の速さで進めると、刻みの終わりの高さは放物線の上に乗る。頂点が刻みの間に来る分だけ、低く見えることがある。
            Assert.That(peak, Is.LessThanOrEqualTo(arc.JumpHeight + 1e-4f));
            Assert.That(peak, Is.EqualTo(arc.JumpHeight).Within(arc.Gravity * dt * dt));
        }

        [Test]
        public void TheFallStopsAtTheMaxFallSpeed()
        {
            var speed = -19.9f;

            var moved = VerticalStep.Advance(ref speed, 30f, 20f, _dt);

            Assert.That(speed, Is.EqualTo(-20f));
            Assert.That(moved, Is.EqualTo((-19.9f - 20f) / 2f * _dt).Within(1e-6f));
        }

        [Test]
        public void AFasterFallThanTheCapIsSlowedToTheCap()
        {
            Assert.That(VerticalStep.Next(-50f, 30f, 20f, _dt), Is.EqualTo(-20f));
        }

        [Test]
        public void AnInfiniteCapLetsTheFallKeepSpeedingUp()
        {
            Assert.That(VerticalStep.Next(-1000f, 60f, float.PositiveInfinity, 1f), Is.EqualTo(-1060f));
        }

        [Test]
        public void NoTimeMovesNothing()
        {
            var speed = 5f;

            var moved = VerticalStep.Advance(ref speed, 30f, 20f, 0f);

            Assert.That(moved, Is.Zero);
            Assert.That(speed, Is.EqualTo(5f));
        }

        [Test]
        public void LettingGoWhileRisingCutsTheSpeedOnce()
        {
            var rising = true;

            var cut = VerticalStep.Cut(10f, false, 0.4f, ref rising);
            var again = VerticalStep.Cut(cut, false, 0.4f, ref rising);

            Assert.That(cut, Is.EqualTo(4f));
            Assert.That(rising, Is.False);
            Assert.That(again, Is.EqualTo(4f), "a cut jump is not cut again");
        }

        [Test]
        public void HoldingTheJumpKeepsTheSpeed()
        {
            var rising = true;

            Assert.That(VerticalStep.Cut(10f, true, 0.4f, ref rising), Is.EqualTo(10f));
            Assert.That(rising, Is.True);
        }

        [Test]
        public void NotRisingOrFallingIsNotCut()
        {
            var notRising = false;
            var falling = true;

            Assert.That(VerticalStep.Cut(10f, false, 0.4f, ref notRising), Is.EqualTo(10f));
            Assert.That(VerticalStep.Cut(-3f, false, 0.4f, ref falling), Is.EqualTo(-3f));
            Assert.That(falling, Is.True);
        }

        [Test]
        public void BadValuesAreRefusedByName()
        {
            var speed = 1f;
            var rising = true;

            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => VerticalStep.Next(float.NaN, 30f, 20f, _dt)).ParamName, Is.EqualTo("verticalSpeed"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => VerticalStep.Next(1f, -1f, 20f, _dt)).ParamName, Is.EqualTo("gravity"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => VerticalStep.Next(1f, 30f, 0f, _dt)).ParamName, Is.EqualTo("maxFallSpeed"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => VerticalStep.Next(1f, 30f, float.NaN, _dt)).ParamName, Is.EqualTo("maxFallSpeed"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => VerticalStep.Advance(ref speed, 30f, 20f, -_dt)).ParamName, Is.EqualTo("deltaSeconds"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => VerticalStep.Cut(1f, false, 1.5f, ref rising)).ParamName, Is.EqualTo("cutFactor"));
        }
    }
}
