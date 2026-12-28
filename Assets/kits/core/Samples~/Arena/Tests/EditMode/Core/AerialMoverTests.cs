using System;
using System.Numerics;
using GameKit.Core;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class AerialMoverTests
    {
        // 2 の累乗の分数にするのは、速さ・秒数の足し引きを丸め無しで期待値と比べるため。
        private const float _step = 0.125f;

        // CapsuleMover は床の少し上から下へ動かしたときに床を見つけるので、床からわずかに浮かせて置く。
        private const float _lift = 0.05f;

        private const float _near = 1e-4f;

        private const float _walkSpeed = 8f;
        private const int _jumpCount = 2;
        private const float _jumpPower = 10f;
        private const float _airDashSpeed = 16f;
        private const int _airDashCount = 1;
        private const float _landingLagSeconds = 0.3f;

        private static readonly LockOnCandidate[] _nobody = Array.Empty<LockOnCandidate>();
        private static readonly Vector3 _forward = new Vector3(0f, 0f, 1f);

        [Test]
        public void TheAerialTypesLiveInTheArenaAssemblyAndNotInCore()
        {
            Assert.That(typeof(AerialMover).Assembly, Is.SameAs(typeof(Robot).Assembly));
            Assert.That(typeof(AerialMoverSpec).Assembly, Is.SameAs(typeof(Robot).Assembly));
            Assert.That(typeof(AerialMoverJson).Assembly, Is.SameAs(typeof(Robot).Assembly));
            Assert.That(typeof(AerialMover).Assembly, Is.Not.SameAs(typeof(StatSheet).Assembly));
            Assert.That(typeof(AerialMover).Namespace, Is.EqualTo("GameKit.Samples.Arena.Core"));
        }

        [Test]
        public void TheSpecDefaultsKeepTheArenaRobotValues()
        {
            var spec = AerialMoverSpec.Default;

            Assert.That(spec.Gravity, Is.EqualTo(25f));
            Assert.That(spec.AirDashSeconds, Is.EqualTo(0.4f));
            Assert.That(spec.Radius, Is.EqualTo(0.5f));
            Assert.That(spec.Height, Is.EqualTo(2f));
            Assert.That(spec.LockOn.LockOnSeconds, Is.EqualTo(0.2f));
            Assert.That(spec.LockOn.ConeDegrees, Is.EqualTo(60f));
            Assert.That(spec.LockOn.Range, Is.EqualTo(80f));
            Assert.That(spec.WalkSpeedStat, Is.EqualTo("walkSpeed"));
            Assert.That(spec.JumpCountStat, Is.EqualTo("jumpCount"));
            Assert.That(spec.JumpPowerStat, Is.EqualTo("jumpPower"));
            Assert.That(spec.AirDashSpeedStat, Is.EqualTo("airDashSpeed"));
            Assert.That(spec.AirDashCountStat, Is.EqualTo("airDashCount"));
            Assert.That(spec.LandingLagSecondsStat, Is.EqualTo("landingLagSeconds"));
        }

        [Test]
        public void TheSpecRefusesBadValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new AerialMoverSpec(gravity: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AerialMoverSpec(airDashSeconds: -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AerialMoverSpec(radius: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AerialMoverSpec(radius: 1f, height: 1.5f));
            Assert.Throws<ArgumentException>(() => new AerialMoverSpec(jumpCountStat: " "));
            Assert.Throws<ArgumentException>(() => new AerialMoverSpec(walkSpeedStat: null));
            Assert.That(new AerialMoverSpec(jumpCountStat: " jumps ").JumpCountStat, Is.EqualTo("jumps"));
        }

        [Test]
        public void AMoverTakesItsBodyFromTheSpecAndItsCountsFromTheStatSheet()
        {
            var spec = new AerialMoverSpec(radius: 0.75f, height: 2.5f);

            var mover = Make(Sheet(jumpCount: 3, airDashCount: 2), spec, id: 7, facing: new Vector3(0f, 5f, -2f));

            Assert.That(mover.Id, Is.EqualTo(7));
            Assert.That(mover.Mover.Radius, Is.EqualTo(0.75f));
            Assert.That(mover.Mover.Height, Is.EqualTo(2.5f));
            Assert.That(mover.JumpsLeft, Is.EqualTo(3));
            Assert.That(mover.AirDashesLeft, Is.EqualTo(2));
            Assert.That(mover.Position, Is.EqualTo(new Vector3(0f, _lift, 0f)));
            Assert.That(mover.Facing, Is.EqualTo(new Vector3(0f, 0f, -1f)), "the facing is laid flat and made unit length");
            Assert.That(mover.IsGrounded, Is.True);
            Assert.That(mover.IsInLandingLag, Is.False);
            Assert.That(mover.TargetId, Is.Null);
        }

        [Test]
        public void AMoverWithNoFacingFacesForward()
        {
            var mover = Make(Sheet(), facing: new Vector3(0f, 1f, 0f));

            Assert.That(mover.Facing, Is.EqualTo(_forward));
        }

        [Test]
        public void AMoverStandingStillStaysOnTheFloorWithoutLandingLag()
        {
            var mover = Make(Sheet());

            for (var i = 0; i < 8; i++)
            {
                Still(mover);
            }

            Assert.That(mover.IsGrounded, Is.True);
            Assert.That(mover.IsInLandingLag, Is.False);
            Assert.That(mover.Position.Y, Is.EqualTo(_lift).Within(0.1f));
            Assert.That(mover.Velocity, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void AVeryShortStepKeepsTheMoverGroundedWithoutLandingLagOrAGroundDash()
        {
            var mover = Make(Sheet());

            for (var i = 0; i < 4; i++)
            {
                mover.Step(Vector2.Zero, false, false, 5e-4f, _nobody);
            }

            mover.Step(new Vector2(0f, 1f), false, true, 5e-4f, _nobody);

            Assert.That(mover.IsGrounded, Is.True);
            Assert.That(mover.IsInLandingLag, Is.False);
            Assert.That(mover.IsAirDashing, Is.False);
            Assert.That(mover.AirDashesLeft, Is.EqualTo(_airDashCount));
        }

        [Test]
        public void AZeroSecondStepKeepsTheMoverGroundedWithoutLandingLagOrAGroundDash()
        {
            var mover = Make(Sheet());
            Still(mover);

            mover.Step(Vector2.Zero, false, false, 0f, _nobody);
            Dash(mover, 0f, 1f);

            Assert.That(mover.IsGrounded, Is.True);
            Assert.That(mover.IsInLandingLag, Is.False);
            Assert.That(mover.IsAirDashing, Is.False);
            Assert.That(mover.AirDashesLeft, Is.EqualTo(_airDashCount));
        }

        [Test]
        public void TheStickMovesTheMoverAlongItsFacingAtTheWalkSpeed()
        {
            var mover = Make(Sheet(walkSpeed: 8f), facing: new Vector3(1f, 0f, 0f));

            Walk(mover, 0f, 1f);

            Assert.That(mover.Position.X, Is.EqualTo(1f).Within(_near), "8 per second for 1/8 second, along the facing +X");
            Assert.That(mover.Position.Z, Is.EqualTo(0f).Within(_near));

            Walk(mover, 1f, 0f);

            Assert.That(mover.Position.X, Is.EqualTo(1f).Within(_near));
            Assert.That(mover.Position.Z, Is.EqualTo(-1f).Within(_near), "the right of a mover facing +X is -Z");
        }

        [Test]
        public void AStickPushedPastItsEdgeMovesNoFasterThanTheWalkSpeed()
        {
            var mover = Make(Sheet(walkSpeed: 8f));

            Walk(mover, 0f, 5f);

            Assert.That(mover.Position.Z, Is.EqualTo(1f).Within(_near));

            var z = mover.Position.Z;
            Walk(mover, float.NaN, 1f);

            Assert.That(mover.Position.Z, Is.EqualTo(z).Within(_near), "a broken stick does not move the mover");
        }

        [Test]
        public void TheMoverJumpsAsManyTimesAsTheStatSheetSaysAndNoMore()
        {
            var mover = Make(Sheet(jumpCount: 2, jumpPower: 10f));

            Jump(mover);

            Assert.That(mover.JumpsLeft, Is.EqualTo(1));
            Assert.That(mover.IsGrounded, Is.False);
            Assert.That(mover.Velocity.Y, Is.EqualTo(10f - (25f * _step)));

            Still(mover);
            Jump(mover);

            Assert.That(mover.JumpsLeft, Is.Zero);
            Assert.That(mover.Velocity.Y, Is.EqualTo(6.875f), "the second jump sets the rise again, in the air");

            Still(mover);
            Jump(mover);

            Assert.That(mover.JumpsLeft, Is.Zero);
            Assert.That(mover.Velocity.Y, Is.EqualTo(0.625f), "a third press only falls: 6.875 - 3.125 - 3.125");
        }

        [Test]
        public void AStatSheetWithAJumpCountOfThreeJumpsThreeTimes()
        {
            var mover = Make(Sheet(jumpCount: 3, jumpPower: 10f));

            for (var i = 0; i < 3; i++)
            {
                Jump(mover);

                Assert.That(mover.JumpsLeft, Is.EqualTo(2 - i));
                Assert.That(mover.Velocity.Y, Is.EqualTo(6.875f), "jump " + (i + 1) + " sets the rise again");

                Still(mover);
            }

            Jump(mover);

            Assert.That(mover.JumpsLeft, Is.Zero);
            Assert.That(mover.Velocity.Y, Is.EqualTo(0.625f), "a fourth press only falls: 6.875 - 3.125 - 3.125");
        }

        [Test]
        public void ChangingTheJumpCountOnTheStatSheetChangesHowManyTimesTheMoverJumps()
        {
            var stats = Sheet(jumpCount: 2, landingLagSeconds: 0f);
            var mover = Make(stats);

            stats.Apply(new StatModifier("jumpCount", "legs", StatModifierKind.Flat, 1f));

            Assert.That(mover.JumpCount, Is.EqualTo(3));
            Assert.That(mover.JumpsLeft, Is.EqualTo(2), "the jumps already given are kept until the next landing");

            Jump(mover);
            FallToTheFloor(mover);

            Assert.That(mover.JumpsLeft, Is.EqualTo(3), "landing gives back the new count");

            Jump(mover);
            Still(mover);
            Jump(mover);
            Still(mover);
            Jump(mover);

            Assert.That(mover.JumpsLeft, Is.Zero);
            Assert.That(mover.Velocity.Y, Is.EqualTo(6.875f), "the third jump still rises");

            stats.RemoveSource("legs");
            FallToTheFloor(mover);

            Assert.That(mover.JumpsLeft, Is.EqualTo(2), "taking the modifier off gives back the base count on landing");
        }

        [Test]
        public void AFractionalCountRoundsDownAndANegativeOneIsZero()
        {
            var stats = Sheet();
            var mover = Make(stats);

            stats.SetBaseValue("jumpCount", 2.9f);
            stats.SetBaseValue("airDashCount", -1f);

            Assert.That(mover.JumpCount, Is.EqualTo(2));
            Assert.That(mover.AirDashCount, Is.Zero);
        }

        [Test]
        public void TheWalkSpeedFollowsTheStatSheetFromTheNextStep()
        {
            var stats = Sheet(walkSpeed: 8f);
            var mover = Make(stats);

            stats.Apply(new StatModifier("walkSpeed", "boots", StatModifierKind.PercentAdd, 0.5f));
            Walk(mover, 0f, 1f);

            Assert.That(mover.WalkSpeed, Is.EqualTo(12f));
            Assert.That(mover.Position.Z, Is.EqualTo(1.5f).Within(_near));
        }

        [Test]
        public void ANegativeWalkSpeedDoesNotMoveTheMoverBackwards()
        {
            var stats = Sheet(walkSpeed: 8f);
            var mover = Make(stats);
            stats.SetBaseValue("walkSpeed", -8f);

            Walk(mover, 0f, 1f);

            Assert.That(mover.WalkSpeed, Is.Zero);
            Assert.That(mover.Position.Z, Is.EqualTo(0f).Within(_near));
        }

        [Test]
        public void TheMoverReadsTheStatIdsTheSpecNames()
        {
            var spec = new AerialMoverSpec(jumpCountStat: "hops", walkSpeedStat: "pace");
            var stats = new StatSheet(new StatSheetSpec(stats: new[]
            {
                new StatSpec("pace", 4f),
                new StatSpec("hops", 5f),
                new StatSpec("jumpPower", _jumpPower),
                new StatSpec("airDashSpeed", _airDashSpeed),
                new StatSpec("airDashCount", _airDashCount),
                new StatSpec("landingLagSeconds", _landingLagSeconds),
            }));

            var mover = new AerialMover(0, stats, spec, Floor(), new Vector3(0f, _lift, 0f), _forward);

            Assert.That(mover.JumpsLeft, Is.EqualTo(5));
            Assert.That(mover.WalkSpeed, Is.EqualTo(4f));
        }

        [Test]
        public void HoldingJumpUsesOneJump()
        {
            var mover = Make(Sheet(jumpCount: 2));

            Jump(mover);
            Jump(mover);
            Jump(mover);

            Assert.That(mover.JumpsLeft, Is.EqualTo(1));
        }

        [Test]
        public void AMoverWithNoJumpsStaysOnTheFloor()
        {
            var mover = Make(Sheet(jumpCount: 0));

            Jump(mover);

            Assert.That(mover.IsGrounded, Is.True);
            Assert.That(mover.JumpsLeft, Is.Zero);
            Assert.That(mover.Velocity.Y, Is.Zero);
        }

        [Test]
        public void TheAirDashTakesItsSpeedAndCountFromTheStatSheetAndLastsTheSpecSeconds()
        {
            var spec = new AerialMoverSpec(airDashSeconds: 0.25f);
            var mover = Make(Sheet(airDashSpeed: 16f, airDashCount: 1), spec);
            Jump(mover);
            var x = mover.Position.X;
            var y = mover.Position.Y;

            Dash(mover, 1f, 0f);

            Assert.That(mover.IsAirDashing, Is.True);
            Assert.That(mover.AirDashesLeft, Is.Zero);
            Assert.That(mover.AirDashDirection, Is.EqualTo(new Vector3(1f, 0f, 0f)), "the stick to the right dashes to the right of the facing");
            Assert.That(mover.Velocity, Is.EqualTo(new Vector3(16f, 0f, 0f)));
            Assert.That(mover.Position.X, Is.EqualTo(x + 2f).Within(_near));
            Assert.That(mover.Position.Y, Is.EqualTo(y).Within(_near), "the dash holds the height");

            Still(mover);

            Assert.That(mover.Velocity, Is.EqualTo(new Vector3(16f, 0f, 0f)), "the dash goes on for 0.25 seconds without the button");
            Assert.That(mover.IsAirDashing, Is.False);

            Dash(mover, 1f, 0f);

            Assert.That(mover.IsAirDashing, Is.False, "the one dash is used up");
            Assert.That(mover.Velocity.Y, Is.EqualTo(-25f * _step), "gravity comes back after the dash");
        }

        [Test]
        public void TheSpecGravityPullsTheMoverDown()
        {
            var mover = Make(Sheet(jumpPower: 10f), new AerialMoverSpec(gravity: 40f));

            Jump(mover);

            Assert.That(mover.Velocity.Y, Is.EqualTo(10f - (40f * _step)));
        }

        [Test]
        public void AnAirDashWithoutTheStickGoesAlongTheFacing()
        {
            var mover = Make(Sheet(), facing: new Vector3(-1f, 0f, 0f));
            Jump(mover);

            Dash(mover, 0f, 0f);

            Assert.That(mover.AirDashDirection, Is.EqualTo(new Vector3(-1f, 0f, 0f)));
        }

        [Test]
        public void TheAirDashDoesNothingOnTheFloor()
        {
            var mover = Make(Sheet(airDashCount: 1));

            Dash(mover, 0f, 1f);

            Assert.That(mover.IsAirDashing, Is.False);
            Assert.That(mover.AirDashesLeft, Is.EqualTo(1));
        }

        [Test]
        public void LandingGivesBackTheJumpsAndDashesAndLocksTheMoverForTheLandingLag()
        {
            var mover = Make(Sheet(jumpCount: 2, airDashCount: 1, landingLagSeconds: 0.25f));
            Jump(mover);
            Dash(mover, 0f, 0f);
            Assert.That(mover.JumpsLeft, Is.EqualTo(1));
            Assert.That(mover.AirDashesLeft, Is.Zero);

            FallToTheFloor(mover);

            Assert.That(mover.JumpsLeft, Is.EqualTo(2));
            Assert.That(mover.AirDashesLeft, Is.EqualTo(1));
            Assert.That(mover.LandingLagSecondsLeft, Is.EqualTo(0.25f));
            Assert.That(mover.IsInLandingLag, Is.True);
            var landed = mover.Position;

            mover.Step(new Vector2(0f, 1f), true, false, _step, _nobody);

            Assert.That(mover.IsGrounded, Is.True, "no jump during the landing lag");
            Assert.That(mover.JumpsLeft, Is.EqualTo(2));
            Assert.That(mover.Position.X, Is.EqualTo(landed.X), "no walking during the landing lag");
            Assert.That(mover.Position.Z, Is.EqualTo(landed.Z));
            Assert.That(mover.LandingLagSecondsLeft, Is.EqualTo(0.125f));

            Walk(mover, 0f, 1f);

            Assert.That(mover.Position.Z, Is.EqualTo(landed.Z), "the lag lasts 2 steps of 0.125 seconds");
            Assert.That(mover.IsInLandingLag, Is.False);

            Jump(mover);

            Assert.That(mover.JumpsLeft, Is.EqualTo(1), "the mover jumps again once the lag is over");
            Assert.That(mover.IsGrounded, Is.False);
        }

        [Test]
        public void AMoverWithNoLandingLagMovesTheStepAfterLanding()
        {
            var mover = Make(Sheet(landingLagSeconds: 0f));
            Jump(mover);
            FallToTheFloor(mover);
            var z = mover.Position.Z;

            Walk(mover, 0f, 1f);

            Assert.That(mover.IsInLandingLag, Is.False);
            Assert.That(mover.Position.Z, Is.EqualTo(z + (_walkSpeed * _step)).Within(_near));
        }

        [Test]
        public void TheMoverTurnsToTheTargetOnceTheLockOnHolds()
        {
            var mover = Make(Sheet());
            var target = new[] { new LockOnCandidate(5, new Vector3(3f, 1f, 10f)) };

            mover.Step(Vector2.Zero, false, false, _step, target);

            Assert.That(AerialMoverSpec.Default.LockOn.LockOnSeconds, Is.EqualTo(0.2f));
            Assert.That(mover.TargetId, Is.Null, "0.125 of the 0.2 seconds");
            Assert.That(mover.Facing, Is.EqualTo(_forward));

            mover.Step(Vector2.Zero, false, false, _step, target);

            Assert.That(mover.TargetId, Is.EqualTo(5));
            AssertDirection(mover.Facing, new Vector3(3f, 0f, 10f));
        }

        [Test]
        public void TheMoverKeepsFacingTheTargetAsItMoves()
        {
            var mover = Make(Sheet());
            var near = new[] { new LockOnCandidate(5, new Vector3(3f, 1f, 10f)) };
            mover.Step(Vector2.Zero, false, false, _step, near);
            mover.Step(Vector2.Zero, false, false, _step, near);

            var moved = new[] { new LockOnCandidate(5, new Vector3(5f, 1f, 5f)) };
            mover.Step(Vector2.Zero, false, false, _step, moved);

            Assert.That(mover.TargetId, Is.EqualTo(5));
            AssertDirection(mover.Facing, new Vector3(1f, 0f, 1f));

            var before = mover.Position;
            mover.Step(new Vector2(0f, 1f), false, false, _step, moved);

            AssertDirection(mover.Position - before, new Vector3(1f, 0f, 1f));
        }

        // 向きを円錐の軸にすると、向きの外にいる相手は近くてもロックできず、向きも変わらない。
        [Test]
        public void TheMoverLocksOnToTheNearestOneEvenBehindIt()
        {
            var mover = Make(Sheet());
            var candidates = new[]
            {
                new LockOnCandidate(1, new Vector3(6f, 1f, 10f)),
                new LockOnCandidate(2, new Vector3(-1f, 1f, 10f)),
                new LockOnCandidate(3, new Vector3(0f, 1f, -8f)),
            };

            mover.Step(Vector2.Zero, false, false, _step, candidates);
            mover.Step(Vector2.Zero, false, false, _step, candidates);

            Assert.That(mover.TargetId, Is.EqualTo(3));
            AssertDirection(mover.Facing, new Vector3(0f, 0f, -1f));
        }

        [Test]
        public void TheMoverKeepsTheLockAndTurnsWhenTheTargetGetsBehindIt()
        {
            var mover = Make(Sheet());
            var ahead = new[] { new LockOnCandidate(5, new Vector3(0f, 1f, 10f)) };
            mover.Step(Vector2.Zero, false, false, _step, ahead);
            mover.Step(Vector2.Zero, false, false, _step, ahead);
            Assert.That(mover.TargetId, Is.EqualTo(5));

            var behind = new[] { new LockOnCandidate(5, new Vector3(-2f, 1f, -10f)) };
            mover.Step(Vector2.Zero, false, false, _step, behind);

            Assert.That(mover.TargetId, Is.EqualTo(5), "the lock holds without starting over");
            AssertDirection(mover.Facing, new Vector3(-2f, 0f, -10f));
        }

        [Test]
        public void TheMoverStaysOnItsTargetWhenANearerOneComesUp()
        {
            var mover = Make(Sheet());
            var far = new LockOnCandidate(5, new Vector3(0f, 1f, 10f));
            mover.Step(Vector2.Zero, false, false, _step, new[] { far });
            mover.Step(Vector2.Zero, false, false, _step, new[] { far });

            var both = new[] { new LockOnCandidate(2, new Vector3(-3f, 1f, -3f)), far };
            mover.Step(Vector2.Zero, false, false, _step, both);

            Assert.That(mover.TargetId, Is.EqualTo(5));
            AssertDirection(mover.Facing, _forward);
        }

        [Test]
        public void SwitchingMovesTheLockToTheNextIdAndWrapsAround()
        {
            var mover = Make(Sheet(), new AerialMoverSpec(lockOn: new LockOnSettings(0f, 60f, 80f)));
            var candidates = new[]
            {
                new LockOnCandidate(7, new Vector3(8f, 1f, -8f)),
                new LockOnCandidate(2, new Vector3(-10f, 1f, 0f)),
                new LockOnCandidate(5, new Vector3(0f, 1f, 6f)),
            };
            mover.Step(Vector2.Zero, false, false, _step, candidates);
            Assert.That(mover.TargetId, Is.EqualTo(5), "the nearest one first");

            mover.SwitchTarget();
            mover.Step(Vector2.Zero, false, false, _step, candidates);
            Assert.That(mover.TargetId, Is.EqualTo(7), "the next id, even behind the mover");
            AssertDirection(mover.Facing, new Vector3(1f, 0f, -1f));

            mover.Step(Vector2.Zero, false, false, _step, candidates);
            Assert.That(mover.TargetId, Is.EqualTo(7), "a switch lasts one step and the lock stays");

            mover.SwitchTarget();
            mover.Step(Vector2.Zero, false, false, _step, candidates);
            Assert.That(mover.TargetId, Is.EqualTo(2), "past the largest id it goes back to the smallest");

            mover.SwitchTarget();
            mover.Step(Vector2.Zero, false, false, _step, candidates);
            Assert.That(mover.TargetId, Is.EqualTo(5));
        }

        [Test]
        public void SwitchingStartsTheLockOver()
        {
            var mover = Make(Sheet());
            var candidates = new[]
            {
                new LockOnCandidate(1, new Vector3(0f, 1f, 6f)),
                new LockOnCandidate(2, new Vector3(0f, 1f, -9f)),
            };
            mover.Step(Vector2.Zero, false, false, _step, candidates);
            mover.Step(Vector2.Zero, false, false, _step, candidates);
            Assert.That(mover.TargetId, Is.EqualTo(1));

            mover.SwitchTarget();
            mover.Step(Vector2.Zero, false, false, _step, candidates);

            Assert.That(mover.TargetId, Is.Null, "0.125 of the 0.2 seconds on the new one");
            Assert.That(mover.LockOn.TargetId, Is.EqualTo(2));

            mover.Step(Vector2.Zero, false, false, _step, candidates);

            Assert.That(mover.TargetId, Is.EqualTo(2));
            AssertDirection(mover.Facing, new Vector3(0f, 0f, -1f));
        }

        [Test]
        public void SwitchingWithoutALockPicksTheSmallestIdAndWithOneCandidateKeepsIt()
        {
            var spec = new AerialMoverSpec(lockOn: new LockOnSettings(0f, 60f, 80f));
            var mover = Make(Sheet(), spec);
            var candidates = new[]
            {
                new LockOnCandidate(9, new Vector3(0f, 1f, 5f)),
                new LockOnCandidate(4, new Vector3(0f, 1f, -12f)),
            };

            mover.SwitchTarget();
            mover.Step(Vector2.Zero, false, false, _step, candidates);
            Assert.That(mover.TargetId, Is.EqualTo(4));

            var alone = Make(Sheet(), spec);
            var one = new[] { new LockOnCandidate(9, new Vector3(0f, 1f, 5f)) };
            alone.Step(Vector2.Zero, false, false, _step, one);
            alone.SwitchTarget();
            alone.Step(Vector2.Zero, false, false, _step, one);
            Assert.That(alone.TargetId, Is.EqualTo(9));
        }

        [Test]
        public void SwitchingSkipsACandidateOutOfRangeAndKeepsTheLock()
        {
            var spec = new AerialMoverSpec(lockOn: new LockOnSettings(0f, 60f, 20f));
            var mover = Make(Sheet(), spec);
            var candidates = new[]
            {
                new LockOnCandidate(1, new Vector3(0f, 1f, 10f)),
                new LockOnCandidate(2, new Vector3(0f, 1f, -50f)),
            };

            mover.Step(Vector2.Zero, false, false, _step, candidates);
            mover.SwitchTarget();
            mover.Step(Vector2.Zero, false, false, _step, candidates);

            Assert.That(mover.TargetId, Is.EqualTo(1));
        }

        // おとりに誘われた相手へ軸を向け続けると、その相手は捉えられず、背後の別の相手も円錐の外のまま選ばれない。
        [Test]
        public void TheMoverLooksPastALuredNearestOneToTheOneItCanLockOnTo()
        {
            var mover = Make(Sheet(), new AerialMoverSpec(lockOn: new LockOnSettings(0f, 60f, 80f)));
            var candidates = new[]
            {
                new LockOnCandidate(1, new Vector3(0f, 1f, 5f), new AlwaysLure()),
                new LockOnCandidate(2, new Vector3(0f, 1f, -10f)),
            };

            mover.Step(Vector2.Zero, false, false, _step, candidates);

            Assert.That(mover.TargetId, Is.EqualTo(2));
            AssertDirection(mover.Facing, new Vector3(0f, 0f, -1f));
        }

        [Test]
        public void TheMoverNeverLocksOnToItself()
        {
            var mover = Make(Sheet(), id: 4);
            var other = Make(Sheet(), id: 9, at: new Vector3(2f, 0f, 12f));
            var candidates = new[] { mover.AsCandidate(), other.AsCandidate() };

            mover.Step(Vector2.Zero, false, false, _step, candidates);
            mover.Step(Vector2.Zero, false, false, _step, candidates);

            Assert.That(mover.TargetId, Is.EqualTo(9));
        }

        [Test]
        public void TheSpecLockOnDecidesHowLongItTakesToLock()
        {
            var spec = new AerialMoverSpec(lockOn: new LockOnSettings(0f, 60f, 80f));
            var mover = Make(Sheet(), spec);

            mover.Step(Vector2.Zero, false, false, _step, new[] { new LockOnCandidate(5, new Vector3(3f, 1f, 10f)) });

            Assert.That(mover.TargetId, Is.EqualTo(5));
        }

        [Test]
        public void ACandidateIsAimedAtTheMiddleOfTheMover()
        {
            var mover = Make(Sheet(), new AerialMoverSpec(height: 3f), id: 6, at: new Vector3(1f, 0f, 2f));

            var candidate = mover.AsCandidate();

            Assert.That(candidate.Id, Is.EqualTo(6));
            Assert.That(candidate.Point, Is.EqualTo(new Vector3(1f, _lift + 1.5f, 2f)));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var world = Floor();
            var stats = Sheet();
            Assert.Throws<ArgumentNullException>(() => new AerialMover(0, null, AerialMoverSpec.Default, world, Vector3.Zero, _forward));
            Assert.Throws<ArgumentNullException>(() => new AerialMover(0, stats, null, world, Vector3.Zero, _forward));
            Assert.Throws<ArgumentNullException>(() => new AerialMover(0, stats, AerialMoverSpec.Default, null, Vector3.Zero, _forward));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new AerialMover(0, stats, AerialMoverSpec.Default, world, new Vector3(float.NaN, 0f, 0f), _forward));

            var mover = Make(Sheet());
            Assert.Throws<ArgumentOutOfRangeException>(() => mover.Step(Vector2.Zero, false, false, -_step, _nobody));
            Assert.Throws<ArgumentOutOfRangeException>(() => mover.Step(Vector2.Zero, false, false, float.NaN, _nobody));
            Assert.Throws<ArgumentNullException>(() => mover.Step(Vector2.Zero, false, false, _step, null));
        }

        [Test]
        public void AStatSheetWithoutAStatTheSpecReadsIsRefused()
        {
            var stats = new StatSheet(new StatSheetSpec(stats: new[] { new StatSpec("walkSpeed", _walkSpeed) }));

            var e = Assert.Throws<ArgumentException>(
                () => new AerialMover(0, stats, AerialMoverSpec.Default, Floor(), Vector3.Zero, _forward));

            Assert.That(e.Message, Does.Contain("jumpCount"));
        }

        private static AerialMover Make(StatSheet stats, AerialMoverSpec spec = null, int id = 0, Vector3? at = null, Vector3? facing = null)
        {
            var position = (at ?? Vector3.Zero) + new Vector3(0f, _lift, 0f);
            return new AerialMover(id, stats, spec ?? AerialMoverSpec.Default, Floor(), position, facing ?? _forward);
        }

        private static StatSheet Sheet(
            float walkSpeed = _walkSpeed,
            float jumpCount = _jumpCount,
            float jumpPower = _jumpPower,
            float airDashSpeed = _airDashSpeed,
            float airDashCount = _airDashCount,
            float landingLagSeconds = _landingLagSeconds)
        {
            return new StatSheet(new StatSheetSpec(stats: new[]
            {
                new StatSpec("walkSpeed", walkSpeed),
                new StatSpec("jumpCount", jumpCount),
                new StatSpec("jumpPower", jumpPower),
                new StatSpec("airDashSpeed", airDashSpeed),
                new StatSpec("airDashCount", airDashCount),
                new StatSpec("landingLagSeconds", landingLagSeconds),
            }));
        }

        private static BvhWorldCollision Floor()
        {
            var floor = WorldCollider.Box(
                1, 0, WorldCollider.StaticGroup, new Vector3(0f, -0.5f, 0f), new Vector3(200f, 0.5f, 200f), Quaternion.Identity);
            return new BvhWorldCollision(new WorldMap(new[] { floor }));
        }

        private static void FallToTheFloor(AerialMover mover)
        {
            for (var i = 0; i < 200 && !mover.IsGrounded; i++)
            {
                Still(mover);
            }

            Assert.That(mover.IsGrounded, Is.True, "the mover came down");
        }

        private static void Still(AerialMover mover)
        {
            mover.Step(Vector2.Zero, false, false, _step, _nobody);
        }

        private static void Walk(AerialMover mover, float x, float y)
        {
            mover.Step(new Vector2(x, y), false, false, _step, _nobody);
        }

        private static void Jump(AerialMover mover)
        {
            mover.Step(Vector2.Zero, true, false, _step, _nobody);
        }

        private static void Dash(AerialMover mover, float x, float y)
        {
            mover.Step(new Vector2(x, y), false, true, _step, _nobody);
        }

        private static void AssertDirection(Vector3 actual, Vector3 expected)
        {
            var flat = new Vector3(actual.X, 0f, actual.Z);
            Assert.That(flat.Length(), Is.GreaterThan(0f));
            var unit = Vector3.Normalize(flat);
            var want = Vector3.Normalize(expected);
            Assert.That(unit.X, Is.EqualTo(want.X).Within(_near));
            Assert.That(unit.Z, Is.EqualTo(want.Z).Within(_near));
        }

        private sealed class AlwaysLure : ILockOnLure
        {
            public bool TryLure(Vector3 seeker, Vector3 target, out int decoyId, out Vector3 decoyPoint)
            {
                decoyId = 99;
                decoyPoint = target;
                return true;
            }
        }
    }
}
