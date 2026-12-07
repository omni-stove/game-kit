using System;
using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DashMotionTests
    {
        [Test]
        public void ADashGoesItsSpeedTimesItsSecondsWhateverTheStepLength()
        {
            var fine = new DashMotion();
            fine.Begin(new Vector3(0f, 0f, 1f), 18f, 0.25f);
            var finePath = Vector3.Zero;
            for (var i = 0; i < 100 && fine.IsActive; i++)
            {
                finePath += fine.Advance(1f / 60f);
            }

            var coarse = new DashMotion();
            coarse.Begin(new Vector3(0f, 0f, 1f), 18f, 0.25f);
            var coarsePath = coarse.Advance(1f);

            Assert.That(finePath.Z, Is.EqualTo(4.5f).Within(1e-3f));
            Assert.That(coarsePath.Z, Is.EqualTo(4.5f).Within(1e-5f), "a step longer than the dash only goes the dash's own seconds");
            Assert.That(fine.IsActive, Is.False);
            Assert.That(coarse.IsActive, Is.False);
        }

        [Test]
        public void TheDirectionIsFlattenedAndMadeUnitLength()
        {
            var dash = new DashMotion();

            Assert.That(dash.Begin(new Vector3(3f, 5f, 4f), 10f, 1f), Is.True);

            Assert.That(dash.Direction.X, Is.EqualTo(0.6f).Within(1e-6f));
            Assert.That(dash.Direction.Y, Is.Zero);
            Assert.That(dash.Direction.Z, Is.EqualTo(0.8f).Within(1e-6f));
            Assert.That(dash.Speed, Is.EqualTo(10f));
            Assert.That(dash.RemainingSeconds, Is.EqualTo(1f));
        }

        [Test]
        public void ItCountsDownAndStopsByItself()
        {
            var dash = new DashMotion();
            dash.Begin(new Vector3(1f, 0f, 0f), 2f, 1f);

            var first = dash.Advance(0.25f);

            Assert.That(first.X, Is.EqualTo(0.5f).Within(1e-6f));
            Assert.That(dash.RemainingSeconds, Is.EqualTo(0.75f).Within(1e-6f));
            Assert.That(dash.IsActive, Is.True);

            dash.Advance(0.75f);

            Assert.That(dash.IsActive, Is.False);
            Assert.That(dash.Direction, Is.EqualTo(Vector3.Zero));
            Assert.That(dash.Speed, Is.Zero);
            Assert.That(dash.Advance(1f), Is.EqualTo(Vector3.Zero), "a finished dash no longer moves");
        }

        [Test]
        public void StoppingEndsTheDashAtOnce()
        {
            var dash = new DashMotion();
            dash.Begin(new Vector3(1f, 0f, 0f), 2f, 1f);

            dash.Stop();

            Assert.That(dash.IsActive, Is.False);
            Assert.That(dash.Advance(0.5f), Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void BeginningAgainReplacesTheRunningDash()
        {
            var dash = new DashMotion();
            dash.Begin(new Vector3(1f, 0f, 0f), 2f, 1f);

            dash.Begin(new Vector3(0f, 0f, -1f), 4f, 0.5f);

            Assert.That(dash.Direction, Is.EqualTo(new Vector3(0f, 0f, -1f)));
            Assert.That(dash.Speed, Is.EqualTo(4f));
            Assert.That(dash.RemainingSeconds, Is.EqualTo(0.5f));
        }

        [Test]
        public void ADashWithNoSpeedWaitsOutItsSecondsInPlace()
        {
            var dash = new DashMotion();

            Assert.That(dash.Begin(new Vector3(1f, 0f, 0f), 0f, 0.5f), Is.True);
            Assert.That(dash.Advance(0.25f), Is.EqualTo(Vector3.Zero));
            Assert.That(dash.IsActive, Is.True);
        }

        [TestCase(0f, 1f, 0f, 2f, 1f)]
        [TestCase(1f, 0f, 0f, -1f, 1f)]
        [TestCase(1f, 0f, 0f, float.NaN, 1f)]
        [TestCase(1f, 0f, 0f, float.PositiveInfinity, 1f)]
        [TestCase(1f, 0f, 0f, 2f, 0f)]
        [TestCase(1f, 0f, 0f, 2f, -1f)]
        [TestCase(1f, 0f, 0f, 2f, float.NaN)]
        [TestCase(1f, 0f, 0f, 2f, float.PositiveInfinity)]
        public void AnUnusableDashDoesNotStart(float x, float y, float z, float speed, float seconds)
        {
            var dash = new DashMotion();
            dash.Begin(new Vector3(0f, 0f, 1f), 1f, 1f);

            Assert.That(dash.Begin(new Vector3(x, y, z), speed, seconds), Is.False);
            Assert.That(dash.Direction, Is.EqualTo(new Vector3(0f, 0f, 1f)), "a refused dash leaves the running one alone");
            Assert.That(dash.RemainingSeconds, Is.EqualTo(1f));
        }

        [TestCase(-0.1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void AStepThatIsNotANonNegativeNumberIsRefused(float deltaSeconds)
        {
            var dash = new DashMotion();

            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => dash.Advance(deltaSeconds)).ParamName, Is.EqualTo("deltaSeconds"));
        }
    }
}
