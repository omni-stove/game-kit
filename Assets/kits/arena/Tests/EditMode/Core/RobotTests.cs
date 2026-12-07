using System;
using System.Numerics;
using GameKit.Core;
using GameKit.World;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class RobotTests
    {
        // 2 の累乗の分数にするのは、速さ・秒数の足し引きを丸め無しで期待値と比べるため。
        private const float _step = 0.125f;

        // CapsuleMover は床の少し上から下へ動かしたときに床を見つけるので、床からわずかに浮かせて置く。
        private const float _lift = 0.05f;

        private const float _near = 1e-4f;

        private static readonly LockOnCandidate[] _nobody = Array.Empty<LockOnCandidate>();
        private static readonly Vector3 _forward = new Vector3(0f, 0f, 1f);

        [Test]
        public void ARobotTakesItsBodyAndHealthFromTheStatsAndSpec()
        {
            var spec = new Spec(robotRadius: 0.75f, robotHeight: 2.5f);
            var body = new BodyStats(maxHealth: 450, jumpCount: 3, airDashCount: 2);

            var robot = Make(body, spec, id: 7, facing: new Vector3(0f, 5f, -2f));

            Assert.That(robot.Id, Is.EqualTo(7));
            Assert.That(robot.Mover.Radius, Is.EqualTo(0.75f));
            Assert.That(robot.Mover.Height, Is.EqualTo(2.5f));
            Assert.That(robot.Health.Max, Is.EqualTo(450));
            Assert.That(robot.Health.Current, Is.EqualTo(450));
            Assert.That(robot.JumpsLeft, Is.EqualTo(3));
            Assert.That(robot.AirDashesLeft, Is.EqualTo(2));
            Assert.That(robot.Position, Is.EqualTo(new Vector3(0f, _lift, 0f)));
            Assert.That(robot.Facing, Is.EqualTo(new Vector3(0f, 0f, -1f)), "the facing is laid flat and made unit length");
            Assert.That(robot.IsGrounded, Is.True);
            Assert.That(robot.IsInLandingLag, Is.False);
            Assert.That(robot.TargetId, Is.Null);
        }

        [Test]
        public void TheStatsAreHandedToTheMotionThroughAStatSheet()
        {
            var body = new BodyStats(maxHealth: 450, weight: 2f, downResistance: 1.5f, walkSpeed: 6f, jumpCount: 3, jumpPower: 12f, airDashSpeed: 20f, airDashCount: 2, landingLagSeconds: 0.25f);
            var spec = new Spec(gravity: 30f, airDashSeconds: 0.25f);

            var robot = Make(body, spec);

            Assert.That(robot.Motion.Spec, Is.SameAs(spec.Mover));
            Assert.That(robot.Motion.Stats, Is.SameAs(robot.Sheet));
            Assert.That(robot.Sheet.Value(RobotStats.MaxHealthStat), Is.EqualTo(450f));
            Assert.That(robot.Sheet.Value(RobotStats.WeightStat), Is.EqualTo(2f));
            Assert.That(robot.Sheet.Value(RobotStats.DownResistanceStat), Is.EqualTo(1.5f));
            Assert.That(robot.Sheet.Value(spec.Mover.WalkSpeedStat), Is.EqualTo(6f));
            Assert.That(robot.Sheet.Value(spec.Mover.JumpCountStat), Is.EqualTo(3f));
            Assert.That(robot.Sheet.Value(spec.Mover.JumpPowerStat), Is.EqualTo(12f));
            Assert.That(robot.Sheet.Value(spec.Mover.AirDashSpeedStat), Is.EqualTo(20f));
            Assert.That(robot.Sheet.Value(spec.Mover.AirDashCountStat), Is.EqualTo(2f));
            Assert.That(robot.Sheet.Value(spec.Mover.LandingLagSecondsStat), Is.EqualTo(0.25f));
            Assert.That(robot.DownResistance, Is.EqualTo(1.5f));
            Assert.That(robot.LockOn, Is.SameAs(robot.Motion.LockOn));
        }

        [Test]
        public void AModifierOnTheSheetChangesTheNextStep()
        {
            var robot = Make(new BodyStats(walkSpeed: 8f), facing: new Vector3(1f, 0f, 0f));

            robot.Sheet.Apply(new StatModifier(robot.Spec.Mover.WalkSpeedStat, "boost", StatModifierKind.Multiply, 2f));
            robot.Step(Move(0f, 1f), _step, _nobody);

            Assert.That(robot.Position.X, Is.EqualTo(2f).Within(_near), "16 per second for 1/8 second");
        }

        [Test]
        public void ADeadRobotIgnoresItsInput()
        {
            var robot = Make(BodyStats.Default, facing: new Vector3(1f, 0f, 0f));
            robot.Health.TakeDamage(robot.Health.Max);

            robot.Step(Move(0f, 1f), _step, _nobody);
            robot.Step(Jump(), _step, _nobody);

            Assert.That(robot.Position.X, Is.EqualTo(0f).Within(_near));
            Assert.That(robot.JumpsLeft, Is.EqualTo(BodyStats.Default.JumpCount));
        }

        [Test]
        public void ARobotWithNoFacingFacesForward()
        {
            var robot = Make(BodyStats.Default, facing: new Vector3(0f, 1f, 0f));

            Assert.That(robot.Facing, Is.EqualTo(_forward));
        }

        [Test]
        public void ARobotStandingStillStaysOnTheFloorWithoutLandingLag()
        {
            var robot = Make(BodyStats.Default);

            for (var i = 0; i < 8; i++)
            {
                robot.Step(InputFrame.None, _step, _nobody);
            }

            Assert.That(robot.IsGrounded, Is.True);
            Assert.That(robot.IsInLandingLag, Is.False);
            Assert.That(robot.Position.Y, Is.EqualTo(_lift).Within(0.1f));
            Assert.That(robot.Velocity, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void AVeryShortStepKeepsTheRobotGroundedWithoutLandingLagOrAGroundDash()
        {
            var robot = Make(BodyStats.Default);

            for (var i = 0; i < 4; i++)
            {
                robot.Step(InputFrame.None, 5e-4f, _nobody);
            }

            robot.Step(Dash(0f, 1f), 5e-4f, _nobody);

            Assert.That(robot.IsGrounded, Is.True);
            Assert.That(robot.IsInLandingLag, Is.False);
            Assert.That(robot.IsAirDashing, Is.False);
            Assert.That(robot.AirDashesLeft, Is.EqualTo(BodyStats.Default.AirDashCount));
        }

        [Test]
        public void AZeroSecondStepKeepsTheRobotGroundedWithoutLandingLagOrAGroundDash()
        {
            var robot = Make(BodyStats.Default);
            robot.Step(InputFrame.None, _step, _nobody);

            robot.Step(InputFrame.None, 0f, _nobody);
            robot.Step(Dash(0f, 1f), _step, _nobody);

            Assert.That(robot.IsGrounded, Is.True);
            Assert.That(robot.IsInLandingLag, Is.False);
            Assert.That(robot.IsAirDashing, Is.False);
            Assert.That(robot.AirDashesLeft, Is.EqualTo(BodyStats.Default.AirDashCount));
        }

        [Test]
        public void TheStickMovesTheRobotAlongItsFacingAtTheWalkSpeed()
        {
            var robot = Make(new BodyStats(walkSpeed: 8f), facing: new Vector3(1f, 0f, 0f));

            robot.Step(Move(0f, 1f), _step, _nobody);

            Assert.That(robot.Position.X, Is.EqualTo(1f).Within(_near), "8 per second for 1/8 second, along the facing +X");
            Assert.That(robot.Position.Z, Is.EqualTo(0f).Within(_near));

            robot.Step(Move(1f, 0f), _step, _nobody);

            Assert.That(robot.Position.X, Is.EqualTo(1f).Within(_near));
            Assert.That(robot.Position.Z, Is.EqualTo(-1f).Within(_near), "the right of a robot facing +X is -Z");
        }

        [Test]
        public void TheRobotJumpsAsManyTimesAsTheStatsSayAndNoMore()
        {
            var robot = Make(new BodyStats(jumpCount: 2, jumpPower: 10f));

            robot.Step(Jump(), _step, _nobody);

            Assert.That(robot.JumpsLeft, Is.EqualTo(1));
            Assert.That(robot.IsGrounded, Is.False);
            Assert.That(robot.Velocity.Y, Is.EqualTo(10f - (25f * _step)));

            robot.Step(InputFrame.None, _step, _nobody);
            robot.Step(Jump(), _step, _nobody);

            Assert.That(robot.JumpsLeft, Is.Zero);
            Assert.That(robot.Velocity.Y, Is.EqualTo(6.875f), "the second jump sets the rise again, in the air");

            robot.Step(InputFrame.None, _step, _nobody);
            robot.Step(Jump(), _step, _nobody);

            Assert.That(robot.JumpsLeft, Is.Zero);
            Assert.That(robot.Velocity.Y, Is.EqualTo(0.625f), "a third press only falls: 6.875 - 3.125 - 3.125");
        }

        [Test]
        public void HoldingJumpUsesOneJump()
        {
            var robot = Make(new BodyStats(jumpCount: 2));

            robot.Step(Jump(), _step, _nobody);
            robot.Step(Jump(), _step, _nobody);
            robot.Step(Jump(), _step, _nobody);

            Assert.That(robot.JumpsLeft, Is.EqualTo(1));
        }

        [Test]
        public void ARobotWithNoJumpsStaysOnTheFloor()
        {
            var robot = Make(new BodyStats(jumpCount: 0));

            robot.Step(Jump(), _step, _nobody);

            Assert.That(robot.IsGrounded, Is.True);
            Assert.That(robot.JumpsLeft, Is.Zero);
            Assert.That(robot.Velocity.Y, Is.Zero);
        }

        [Test]
        public void TheAirDashTakesItsSpeedAndCountFromTheStatsAndLastsTheSpecSeconds()
        {
            var spec = new Spec(airDashSeconds: 0.25f);
            var robot = Make(new BodyStats(airDashSpeed: 16f, airDashCount: 1), spec);
            robot.Step(Jump(), _step, _nobody);
            var x = robot.Position.X;
            var y = robot.Position.Y;

            robot.Step(Dash(1f, 0f), _step, _nobody);

            Assert.That(robot.IsAirDashing, Is.True);
            Assert.That(robot.AirDashesLeft, Is.Zero);
            Assert.That(robot.AirDashDirection, Is.EqualTo(new Vector3(1f, 0f, 0f)), "the stick to the right dashes to the right of the facing");
            Assert.That(robot.Velocity, Is.EqualTo(new Vector3(16f, 0f, 0f)));
            Assert.That(robot.Position.X, Is.EqualTo(x + 2f).Within(_near));
            Assert.That(robot.Position.Y, Is.EqualTo(y).Within(_near), "the dash holds the height");

            robot.Step(InputFrame.None, _step, _nobody);

            Assert.That(robot.Velocity, Is.EqualTo(new Vector3(16f, 0f, 0f)), "the dash goes on for 0.25 seconds without the button");
            Assert.That(robot.IsAirDashing, Is.False);

            robot.Step(Dash(1f, 0f), _step, _nobody);

            Assert.That(robot.IsAirDashing, Is.False, "the one dash is used up");
            Assert.That(robot.Velocity.Y, Is.EqualTo(-25f * _step), "gravity comes back after the dash");
        }

        [Test]
        public void AnAirDashWithoutTheStickGoesAlongTheFacing()
        {
            var robot = Make(BodyStats.Default, facing: new Vector3(-1f, 0f, 0f));
            robot.Step(Jump(), _step, _nobody);

            robot.Step(Dash(0f, 0f), _step, _nobody);

            Assert.That(robot.AirDashDirection, Is.EqualTo(new Vector3(-1f, 0f, 0f)));
        }

        [Test]
        public void TheAirDashDoesNothingOnTheFloor()
        {
            var robot = Make(new BodyStats(airDashCount: 1));

            robot.Step(Dash(0f, 1f), _step, _nobody);

            Assert.That(robot.IsAirDashing, Is.False);
            Assert.That(robot.AirDashesLeft, Is.EqualTo(1));
        }

        [Test]
        public void LandingGivesBackTheJumpsAndDashesAndLocksTheRobotForTheLandingLag()
        {
            var robot = Make(new BodyStats(jumpCount: 2, airDashCount: 1, landingLagSeconds: 0.25f));
            robot.Step(Jump(), _step, _nobody);
            robot.Step(Dash(0f, 0f), _step, _nobody);
            Assert.That(robot.JumpsLeft, Is.EqualTo(1));
            Assert.That(robot.AirDashesLeft, Is.Zero);

            FallToTheFloor(robot);

            Assert.That(robot.JumpsLeft, Is.EqualTo(2));
            Assert.That(robot.AirDashesLeft, Is.EqualTo(1));
            Assert.That(robot.LandingLagSecondsLeft, Is.EqualTo(0.25f));
            Assert.That(robot.IsInLandingLag, Is.True);
            var landed = robot.Position;

            robot.Step(new InputFrame(new Vector2(0f, 1f), true, false, false, false, false), _step, _nobody);

            Assert.That(robot.IsGrounded, Is.True, "no jump during the landing lag");
            Assert.That(robot.JumpsLeft, Is.EqualTo(2));
            Assert.That(robot.Position.X, Is.EqualTo(landed.X), "no walking during the landing lag");
            Assert.That(robot.Position.Z, Is.EqualTo(landed.Z));
            Assert.That(robot.LandingLagSecondsLeft, Is.EqualTo(0.125f));

            robot.Step(Move(0f, 1f), _step, _nobody);

            Assert.That(robot.Position.Z, Is.EqualTo(landed.Z), "the lag lasts 2 steps of 0.125 seconds");
            Assert.That(robot.IsInLandingLag, Is.False);

            robot.Step(Jump(), _step, _nobody);

            Assert.That(robot.JumpsLeft, Is.EqualTo(1), "the robot jumps again once the lag is over");
            Assert.That(robot.IsGrounded, Is.False);
        }

        [Test]
        public void ARobotWithNoLandingLagMovesTheStepAfterLanding()
        {
            var robot = Make(new BodyStats(landingLagSeconds: 0f));
            robot.Step(Jump(), _step, _nobody);
            FallToTheFloor(robot);
            var z = robot.Position.Z;

            robot.Step(Move(0f, 1f), _step, _nobody);

            Assert.That(robot.IsInLandingLag, Is.False);
            Assert.That(robot.Position.Z, Is.EqualTo(z + (BodyStats.DefaultWalkSpeed * _step)).Within(_near));
        }

        [Test]
        public void TheRobotTurnsToTheTargetOnceTheLockOnHolds()
        {
            var robot = Make(BodyStats.Default);
            var target = new[] { new LockOnCandidate(5, new Vector3(3f, 1f, 10f)) };

            robot.Step(InputFrame.None, _step, target);

            Assert.That(Spec.Default.LockOn.LockOnSeconds, Is.EqualTo(0.2f));
            Assert.That(robot.TargetId, Is.Null, "0.125 of the 0.2 seconds");
            Assert.That(robot.Facing, Is.EqualTo(_forward));

            robot.Step(InputFrame.None, _step, target);

            Assert.That(robot.TargetId, Is.EqualTo(5));
            AssertDirection(robot.Facing, new Vector3(3f, 0f, 10f));
        }

        [Test]
        public void TheRobotKeepsFacingTheTargetAsItMoves()
        {
            var robot = Make(BodyStats.Default);
            var near = new[] { new LockOnCandidate(5, new Vector3(3f, 1f, 10f)) };
            robot.Step(InputFrame.None, _step, near);
            robot.Step(InputFrame.None, _step, near);

            robot.Step(InputFrame.None, _step, new[] { new LockOnCandidate(5, new Vector3(5f, 1f, 5f)) });

            Assert.That(robot.TargetId, Is.EqualTo(5));
            AssertDirection(robot.Facing, new Vector3(1f, 0f, 1f));

            var before = robot.Position;
            robot.Step(Move(0f, 1f), _step, new[] { new LockOnCandidate(5, new Vector3(5f, 1f, 5f)) });

            AssertDirection(robot.Position - before, new Vector3(1f, 0f, 1f));
        }

        [Test]
        public void TheRobotLocksOnToTheOneClosestToItsFacing()
        {
            var robot = Make(BodyStats.Default);
            var candidates = new[]
            {
                new LockOnCandidate(1, new Vector3(6f, 1f, 10f)),
                new LockOnCandidate(2, new Vector3(-1f, 1f, 10f)),
                new LockOnCandidate(3, new Vector3(0f, 1f, -10f)),
            };

            robot.Step(InputFrame.None, _step, candidates);
            robot.Step(InputFrame.None, _step, candidates);

            Assert.That(robot.TargetId, Is.EqualTo(2));
            AssertDirection(robot.Facing, new Vector3(-1f, 0f, 10f));
        }

        [Test]
        public void TheRobotNeverLocksOnToItself()
        {
            var robot = Make(BodyStats.Default, id: 4);
            var other = Make(BodyStats.Default, id: 9, at: new Vector3(2f, 0f, 12f));
            var candidates = new[] { robot.AsCandidate(), other.AsCandidate() };

            robot.Step(InputFrame.None, _step, candidates);
            robot.Step(InputFrame.None, _step, candidates);

            Assert.That(robot.TargetId, Is.EqualTo(9));
        }

        [Test]
        public void ACandidateIsAimedAtTheMiddleOfTheRobot()
        {
            var robot = Make(BodyStats.Default, new Spec(robotHeight: 3f), id: 6, at: new Vector3(1f, 0f, 2f));

            var candidate = robot.AsCandidate();

            Assert.That(candidate.Id, Is.EqualTo(6));
            Assert.That(candidate.Point, Is.EqualTo(new Vector3(1f, _lift + 1.5f, 2f)));
        }

        [Test]
        public void ADeadRobotDoesNotMove()
        {
            var robot = Make(BodyStats.Default);
            robot.Health.TakeDamage(robot.Health.Max);

            robot.Step(Move(0f, 1f), _step, _nobody);
            robot.Step(Jump(), _step, _nobody);

            Assert.That(robot.Position.Z, Is.Zero);
            Assert.That(robot.IsGrounded, Is.True);
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var world = Floor();
            var stats = Stats(BodyStats.Default);
            Assert.Throws<ArgumentNullException>(() => new Robot(0, null, Spec.Default, world, Vector3.Zero, _forward));
            Assert.Throws<ArgumentNullException>(() => new Robot(0, stats, null, world, Vector3.Zero, _forward));
            Assert.Throws<ArgumentNullException>(() => new Robot(0, stats, Spec.Default, null, Vector3.Zero, _forward));

            var robot = Make(BodyStats.Default);
            Assert.Throws<ArgumentOutOfRangeException>(() => robot.Step(InputFrame.None, -_step, _nobody));
            Assert.Throws<ArgumentOutOfRangeException>(() => robot.Step(InputFrame.None, float.NaN, _nobody));
            Assert.Throws<ArgumentNullException>(() => robot.Step(InputFrame.None, _step, null));
        }

        private static Robot Make(BodyStats body, Spec spec = null, int id = 0, Vector3? at = null, Vector3? facing = null)
        {
            var position = (at ?? Vector3.Zero) + new Vector3(0f, _lift, 0f);
            return new Robot(id, Stats(body), spec ?? Spec.Default, Floor(), position, facing ?? _forward);
        }

        private static RobotStats Stats(BodyStats body)
        {
            var shot = new ShotPatternSpec(ShotKind.Straight);
            return new RobotStats(body, shot, shot, shot);
        }

        private static BvhWorldCollision Floor()
        {
            var floor = WorldCollider.Box(
                1, 0, WorldCollider.StaticGroup, new Vector3(0f, -0.5f, 0f), new Vector3(200f, 0.5f, 200f), Quaternion.Identity);
            return new BvhWorldCollision(new WorldMap(new[] { floor }));
        }

        private static void FallToTheFloor(Robot robot)
        {
            for (var i = 0; i < 200 && !robot.IsGrounded; i++)
            {
                robot.Step(InputFrame.None, _step, _nobody);
            }

            Assert.That(robot.IsGrounded, Is.True, "the robot came down");
        }

        private static InputFrame Move(float x, float y)
        {
            return new InputFrame(new Vector2(x, y), false, false, false, false, false);
        }

        private static InputFrame Jump()
        {
            return new InputFrame(Vector2.Zero, true, false, false, false, false);
        }

        private static InputFrame Dash(float x, float y)
        {
            return new InputFrame(new Vector2(x, y), false, true, false, false, false);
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
    }
}
