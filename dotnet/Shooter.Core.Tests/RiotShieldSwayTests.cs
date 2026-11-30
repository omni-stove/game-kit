using System;
using System.Numerics;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    public sealed class RiotShieldSwayTests
    {
        private const float _tick = 1f / 60f;

        [Test]
        public void WalkingSwaysThePlateSideToSideAndTiltsItTowardTheSwing()
        {
            var sway = new RiotShieldSway(RiotShieldSwaySpec.Default);
            var widest = 0f;
            for (var i = 0; i < 120; i++)
            {
                sway.Step(_tick, 5f);
                widest = MathF.Max(widest, MathF.Abs(sway.Offset.X));
                if (sway.Offset.X > 0f)
                {
                    Assert.That(sway.RollLeftDegrees, Is.LessThanOrEqualTo(0f), "leans toward the side it swings to");
                    Assert.That(sway.YawRightDegrees, Is.GreaterThanOrEqualTo(0f));
                }

                Assert.That(sway.Offset.Y, Is.LessThanOrEqualTo(0f), "it only dips");
            }

            Assert.That(widest, Is.GreaterThan(RiotShieldSwaySpec.DefaultHorizontalMeters * 0.5f));
        }

        [Test]
        public void StoppingSettlesThePlateBack()
        {
            var sway = new RiotShieldSway(RiotShieldSwaySpec.Default);
            for (var i = 0; i < 60; i++)
            {
                sway.Step(_tick, 8f);
            }

            for (var i = 0; i < 600; i++)
            {
                sway.Step(_tick, 0f);
            }

            Assert.That(sway.Offset, Is.EqualTo(Vector3.Zero));
            Assert.That(sway.Rotation, Is.EqualTo(Quaternion.Identity));
            Assert.That(sway.SprintLift, Is.EqualTo(0f));
        }

        [Test]
        public void ItSwaysTheSameAsTheViewmodelsBobForTheSameValues()
        {
            var spec = RiotShieldSwaySpec.Default;
            var shield = new RiotShieldSway(spec);
            var gun = new ViewmodelSway(new ViewmodelSwaySettings(
                spec.HorizontalMeters,
                spec.VerticalMeters,
                spec.CyclesPerMeter,
                spec.RollDegrees,
                spec.YawDegrees,
                spec.PitchDegrees,
                spec.ReferenceSpeed,
                spec.MaxScale,
                spec.Sharpness));
            for (var i = 0; i < 90; i++)
            {
                shield.Step(_tick, 6f);
                gun.Tick(_tick, 6f, 0f, 0f, 0f);
            }

            Assert.That(shield.Phase, Is.EqualTo(gun.BobPhase));
            Assert.That(shield.Offset, Is.EqualTo(gun.BobPosition));
            Assert.That(shield.RollLeftDegrees, Is.EqualTo(gun.BobRollLeftDegrees));
        }

        [Test]
        public void TheSprintLiftPeaksOncePerSwingWithTheArmForward()
        {
            var sway = new RiotShieldSway(RiotShieldSwaySpec.Default);
            for (var i = 0; i < 120; i++)
            {
                sway.Step(_tick, 8f);
            }

            var highest = 0f;
            var lowest = 1f;
            var peaks = 0;
            var wasRising = false;
            var last = sway.SprintLift;
            for (var i = 0; i < 120; i++)
            {
                sway.Step(_tick, 8f);
                var lift = sway.SprintLift;
                highest = MathF.Max(highest, lift);
                lowest = MathF.Min(lowest, lift);
                if (wasRising && lift < last)
                {
                    peaks++;
                }

                wasRising = lift > last;
                last = lift;
            }

            // 8 m/s で 2 秒走ると 0.19 往復/m × 16 m ≈ 3 往復
            Assert.That(highest, Is.EqualTo(RiotShieldSwaySpec.DefaultSprintLift).Within(1e-2f));
            Assert.That(lowest, Is.EqualTo(0f).Within(1e-2f));
            Assert.That(peaks, Is.EqualTo(3));
        }

        [Test]
        public void TheSpeedComesFromTheHoldersMovesAndIgnoresTeleports()
        {
            var walked = new RiotShieldSway(RiotShieldSwaySpec.Default);
            var stepped = new RiotShieldSway(RiotShieldSwaySpec.Default);
            var position = Vector3.Zero;
            walked.StepTo(_tick, position);
            stepped.Step(_tick, 0f);
            for (var i = 0; i < 30; i++)
            {
                position += new Vector3(5f * _tick, 0.3f, 0f);
                walked.StepTo(_tick, position);
                stepped.Step(_tick, 5f);
            }

            Assert.That(walked.Phase, Is.EqualTo(stepped.Phase).Within(1e-4f), "only the horizontal move counts");
            Assert.That(walked.Weight, Is.EqualTo(stepped.Weight).Within(1e-4f));

            var phase = walked.Phase;
            walked.StepTo(_tick, position + new Vector3(40f, 0f, 0f));
            Assert.That(walked.Phase, Is.EqualTo(phase), "a respawn far away is not a sprint");
        }

        [Test]
        public void ThePlateSitsInFrontOfTheHolderAndTurnsWithIt()
        {
            var holder = new Vector3(10f, 1f, 0f);
            var yaw = MathF.PI / 2f;
            var offset = new Vector3(0.1f, -0.02f, 0f);

            var center = RiotShieldSway.PlateCenter(holder, yaw, offset);
            var rotation = RiotShieldSway.PlateRotation(yaw, Quaternion.Identity);

            // +X を向くと、持ち主の右 (+X) は世界の -Z になる
            Assert.That(center.X, Is.EqualTo(10f + RiotShieldSpec.HeldForward).Within(1e-5f));
            Assert.That(center.Y, Is.EqualTo(0.98f).Within(1e-5f));
            Assert.That(center.Z, Is.EqualTo(-0.1f).Within(1e-5f));
            var forward = Vector3.Transform(Vector3.UnitZ, rotation);
            Assert.That(forward.X, Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void TheRotationTurnsRollThenPitchThenYawLikeUnitysEuler()
        {
            var sway = new RiotShieldSway(RiotShieldSwaySpec.Default);
            for (var i = 0; i < 25; i++)
            {
                sway.Step(_tick, 6f);
            }

            const float toRadians = MathF.PI / 180f;
            var yaw = Quaternion.CreateFromAxisAngle(Vector3.UnitY, sway.YawRightDegrees * toRadians);
            var pitch = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -sway.PitchUpDegrees * toRadians);
            var roll = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, sway.RollLeftDegrees * toRadians);
            var expected = yaw * pitch * roll;

            Assert.That(Quaternion.Dot(sway.Rotation, expected), Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void AStillShieldNeverMoves()
        {
            var sway = new RiotShieldSway(RiotShieldSwaySpec.Still);
            for (var i = 0; i < 60; i++)
            {
                sway.Step(_tick, 8f);
            }

            Assert.That(sway.Offset, Is.EqualTo(Vector3.Zero));
            Assert.That(sway.Rotation, Is.EqualTo(Quaternion.Identity));
            Assert.That(sway.SprintLift, Is.EqualTo(0f));
        }
    }
}
