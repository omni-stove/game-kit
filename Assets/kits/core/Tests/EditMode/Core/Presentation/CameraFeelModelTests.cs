using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CameraFeelModelTests
    {
        private const float _frame = 1f / 60f;

        private static readonly CameraFeelInput _still = new CameraFeelInput(0f, 0f, 0f, true, 0f);

        private static CameraFeelSample Run(CameraFeelModel model, float seconds, CameraFeelInput input, float motionScale = 1f)
        {
            var sample = CameraFeelSample.Zero;
            for (var elapsed = 0f; elapsed < seconds; elapsed += _frame)
            {
                sample = model.Tick(_frame, input, motionScale);
            }

            return sample;
        }

        private static CameraFeelInput Moving(float speed, float stepPhase = 0f, bool grounded = true)
        {
            return new CameraFeelInput(speed, 0f, 0f, grounded, stepPhase);
        }

        [Test]
        public void TheTopSpeedSettlesOnTheLargestFovBoost()
        {
            var model = new CameraFeelModel();

            var sample = Run(model, 4f, Moving(CameraFeelSpec.DefaultFovMaxSpeed));

            Assert.That(sample.FovBoost, Is.EqualTo(CameraFeelSpec.DefaultMaxFovBoost));
            Assert.That(Run(model, 1f, Moving(40f)).FovBoost, Is.EqualTo(8f), "faster than the top speed does not widen further");
        }

        [Test]
        public void TheFovBoostFollowsTheSpeedBetweenTheLimits()
        {
            var model = new CameraFeelModel();

            Assert.That(Run(model, 4f, Moving(8f)).FovBoost, Is.EqualTo(4f).Within(1e-4f), "halfway between 4 and 12 m/s");
            Assert.That(Run(model, 4f, Moving(3f)).FovBoost, Is.EqualTo(0f), "below the lower speed");
        }

        [Test]
        public void TheFovBoostClosesHalfTheGapInOneHalfLife()
        {
            var model = new CameraFeelModel();

            var sample = model.Tick(CameraFeelSpec.DefaultFovHalfLife, Moving(12f), 1f);

            Assert.That(sample.FovBoost, Is.EqualTo(4f).Within(1e-4f));
        }

        [Test]
        public void SidewaysSpeedAndTurningLeanTheCameraUpToTheLargestRoll()
        {
            var model = new CameraFeelModel();

            var half = Run(model, 2f, new CameraFeelInput(3f, 3f, 0f, true, 0f));
            var both = Run(model, 2f, new CameraFeelInput(3f, 3f, 90f, true, 0f));
            var hard = Run(model, 2f, new CameraFeelInput(30f, 100f, 1000f, true, 0f));
            var left = Run(model, 2f, new CameraFeelInput(30f, -100f, -1000f, true, 0f));

            Assert.That(half.Roll, Is.EqualTo(1.5f).Within(1e-4f), "half the lateral speed gives half the roll");
            Assert.That(both.Roll, Is.EqualTo(3f).Within(1e-4f), "sideways and turning add up");
            Assert.That(hard.Roll, Is.EqualTo(CameraFeelSpec.DefaultMaxRoll));
            Assert.That(left.Roll, Is.EqualTo(-CameraFeelSpec.DefaultMaxRoll));
        }

        [Test]
        public void TurningAloneLeansTowardTheTurn()
        {
            var model = new CameraFeelModel();

            var sample = Run(model, 2f, new CameraFeelInput(0f, 0f, -90f, true, 0f));

            Assert.That(sample.Roll, Is.EqualTo(-1.5f).Within(1e-4f));
        }

        [Test]
        public void APunchKicksThenSpringsAllTheWayBack()
        {
            var model = new CameraFeelModel();
            model.Punch(Vector3.UnitX, 4f);

            var kicked = model.Tick(0f, _still, 1f);
            var lowest = float.MaxValue;
            for (var elapsed = 0f; elapsed < 0.5f; elapsed += _frame)
            {
                lowest = Math.Min(lowest, model.Tick(_frame, _still, 1f).RotationOffset.X);
            }

            var settled = Run(model, 3f, _still);

            Assert.That(kicked.RotationOffset, Is.EqualTo(new Vector3(4f, 0f, 0f)));
            Assert.That(lowest, Is.LessThan(0f), "the damping below 1 swings past the rest once");
            Assert.That(settled.RotationOffset, Is.EqualTo(Vector3.Zero));
            Assert.That(model.IsSettled, Is.True);
        }

        [Test]
        public void APunchIsCappedByTheLargestPunch()
        {
            var model = new CameraFeelModel();

            model.Punch(new Vector3(0f, 0f, 2f), 100f);
            var single = model.Tick(0f, _still, 1f);
            model.Punch(Vector3.UnitZ, 5f);
            var stacked = model.Tick(0f, _still, 1f);

            Assert.That(single.RotationOffset, Is.EqualTo(new Vector3(0f, 0f, CameraFeelSpec.DefaultMaxPunch)));
            Assert.That(stacked.RotationOffset.Length(), Is.EqualTo(CameraFeelSpec.DefaultMaxPunch).Within(1e-5f));
        }

        [Test]
        public void APunchTakesOnlyTheDirectionOfItsVector()
        {
            var model = new CameraFeelModel();

            model.Punch(new Vector3(0f, 3f, 4f), 5f);
            model.Punch(Vector3.Zero, 5f);
            model.Punch(Vector3.UnitX, 0f);

            var offset = model.Tick(0f, _still, 1f).RotationOffset;

            Assert.That(offset.X, Is.Zero);
            Assert.That(offset.Y, Is.EqualTo(3f).Within(1e-5f));
            Assert.That(offset.Z, Is.EqualTo(4f).Within(1e-5f));
        }

        [Test]
        public void TheBobSwaysTheOppositeWayHalfAStepLater()
        {
            var model = new CameraFeelModel();
            Run(model, 2f, Moving(CameraFeelSpec.DefaultBobFullSpeed));

            var quarter = model.Tick(0f, Moving(4f, 0.25f), 1f).PositionOffset;
            var threeQuarters = model.Tick(0f, Moving(4f, 0.75f), 1f).PositionOffset;
            var nextStep = model.Tick(0f, Moving(4f, 1.25f), 1f).PositionOffset;

            Assert.That(quarter.X, Is.EqualTo(CameraFeelSpec.DefaultBobLateral).Within(1e-6f));
            Assert.That(quarter.Y, Is.EqualTo(0f).Within(1e-6f));
            Assert.That(threeQuarters.X, Is.EqualTo(-CameraFeelSpec.DefaultBobLateral).Within(1e-6f));
            Assert.That(threeQuarters.Y, Is.EqualTo(0f).Within(1e-6f));
            Assert.That(nextStep.X, Is.EqualTo(quarter.X).Within(1e-6f), "one step is one cycle");
            Assert.That(quarter.Z, Is.Zero);
        }

        [Test]
        public void TheBobSinksLowestWhenTheFootLands()
        {
            var model = new CameraFeelModel();
            Run(model, 2f, Moving(4f));

            var footfall = model.Tick(0f, Moving(4f, 0f), 1f).PositionOffset;
            var midStep = model.Tick(0f, Moving(4f, 0.5f), 1f).PositionOffset;

            Assert.That(footfall.Y, Is.EqualTo(-CameraFeelSpec.DefaultBobVertical).Within(1e-6f));
            Assert.That(midStep.Y, Is.EqualTo(CameraFeelSpec.DefaultBobVertical).Within(1e-6f));
        }

        [Test]
        public void TheBobShrinksWithTheSpeed()
        {
            var model = new CameraFeelModel();

            var slow = Run(model, 2f, Moving(2f, 0.25f)).PositionOffset;

            Assert.That(slow.X, Is.EqualTo(CameraFeelSpec.DefaultBobLateral * 0.5f).Within(1e-5f));
        }

        [Test]
        public void TheBobReturnsToZeroInTheAir()
        {
            var model = new CameraFeelModel();
            Run(model, 2f, Moving(4f, 0.25f));

            var airborne = Run(model, 2f, Moving(4f, 0.25f, grounded: false));

            Assert.That(airborne.PositionOffset, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void TheBobReturnsToZeroWhenStandingStill()
        {
            var model = new CameraFeelModel();
            Run(model, 2f, Moving(4f, 0.25f));

            var standing = Run(model, 2f, Moving(0f, 0.25f));

            Assert.That(standing.PositionOffset, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void ZeroMotionScaleGivesAZeroSample()
        {
            var model = new CameraFeelModel();
            var input = new CameraFeelInput(12f, 6f, 180f, true, 0.25f);
            model.Punch(Vector3.UnitY, 3f);

            var sample = Run(model, 0.5f, input, 0f);

            Assert.That(sample.IsZero, Is.True);
            Assert.That(sample, Is.EqualTo(CameraFeelSample.Zero));
        }

        [Test]
        public void TheMotionScaleScalesEveryPart()
        {
            var model = new CameraFeelModel();
            var input = new CameraFeelInput(12f, 6f, 0f, true, 0.25f);
            Run(model, 4f, input);
            model.Punch(Vector3.UnitY, 4f);

            var full = model.Tick(0f, input, 1f);
            var half = model.Tick(0f, input, 0.5f);

            Assert.That(full.FovBoost, Is.EqualTo(8f));
            Assert.That(full.Roll, Is.EqualTo(3f));
            Assert.That(half.FovBoost, Is.EqualTo(4f));
            Assert.That(half.Roll, Is.EqualTo(1.5f));
            Assert.That(half.PositionOffset.X, Is.EqualTo(full.PositionOffset.X * 0.5f).Within(1e-7f));
            Assert.That(half.RotationOffset, Is.EqualTo(new Vector3(0f, 2f, 0f)));
        }

        [Test]
        public void TheFeelKeepsMovingWhileTheMotionScaleIsZero()
        {
            var model = new CameraFeelModel();

            Run(model, 4f, Moving(12f), 0f);

            Assert.That(model.Tick(0f, Moving(12f), 1f).FovBoost, Is.EqualTo(8f), "turning the scale back up does not restart the spring");
        }

        [Test]
        public void ZeroHalfLivesFollowAtOnce()
        {
            var model = new CameraFeelModel(new CameraFeelSpec(fovHalfLife: 0f, rollHalfLife: 0f, bobHalfLife: 0f));

            var sample = model.Tick(_frame, new CameraFeelInput(12f, -6f, 0f, true, 0.25f), 1f);

            Assert.That(sample.FovBoost, Is.EqualTo(8f));
            Assert.That(sample.Roll, Is.EqualTo(-3f));
            Assert.That(sample.PositionOffset.X, Is.EqualTo(CameraFeelSpec.DefaultBobLateral).Within(1e-6f));
        }

        [Test]
        public void ACriticallyDampedPunchReturnsWithoutSwingingPast()
        {
            var model = new CameraFeelModel(new CameraFeelSpec(punchDamping: 1f));
            model.Punch(Vector3.UnitX, 4f);

            var lowest = float.MaxValue;
            for (var elapsed = 0f; elapsed < 3f; elapsed += _frame)
            {
                lowest = Math.Min(lowest, model.Tick(_frame, _still, 1f).RotationOffset.X);
            }

            Assert.That(lowest, Is.GreaterThanOrEqualTo(0f));
            Assert.That(model.IsSettled, Is.True);
        }

        [Test]
        public void ALongFrameDoesNotBlowThePunchUp()
        {
            var model = new CameraFeelModel();
            model.Punch(Vector3.UnitX, 6f);

            var sample = model.Tick(5f, _still, 1f);

            Assert.That(sample.RotationOffset, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void ResetClearsEveryPart()
        {
            var model = new CameraFeelModel();
            Run(model, 1f, new CameraFeelInput(12f, 6f, 0f, true, 0.25f));
            model.Punch(Vector3.UnitX, 3f);

            model.Reset();

            Assert.That(model.IsSettled, Is.True);
            Assert.That(model.Tick(0f, _still, 1f).IsZero, Is.True);
        }

        [Test]
        public void BadArgumentsAreRejected()
        {
            var model = new CameraFeelModel();

            Assert.Throws<ArgumentNullException>(() => new CameraFeelModel(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Tick(-0.1f, _still, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Tick(float.PositiveInfinity, _still, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Tick(_frame, _still, 1.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Tick(_frame, _still, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Punch(Vector3.UnitX, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Punch(new Vector3(float.NaN, 0f, 0f), 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFeelInput(-1f, 0f, 0f, true, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFeelInput(1f, float.NaN, 0f, true, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFeelInput(1f, 0f, float.PositiveInfinity, true, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFeelInput(1f, 0f, 0f, true, float.NaN));
        }
    }
}
