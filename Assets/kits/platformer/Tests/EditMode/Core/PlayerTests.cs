using System;
using System.Numerics;
using GameKit.Core;
using GameKit.World;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    // 期待値は Spec の値から出し、既定値を変えてもテストを書き直さずに済むようにする。
    public sealed class PlayerTests
    {
        private const float _tolerance = 1e-3f;

        private static readonly Spec _spec = Spec.Default;

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _dashOnly = { AbilitySet.Dash };
        private static readonly string[] _wallJumpOnly = { AbilitySet.WallJump };
        private static readonly string[] _doubleJumpOnly = { AbilitySet.DoubleJump };

        private static float Dt => _spec.StepSeconds;

        private static InputFrame Run(float horizontal)
        {
            return new InputFrame(horizontal, false, false, false);
        }

        private static InputFrame Press => new InputFrame(0f, true, true, false);

        private static InputFrame Hold => new InputFrame(0f, false, true, false);

        private static InputFrame DashInput(float horizontal)
        {
            return new InputFrame(horizontal, false, false, true);
        }

        // 床の上に立たせ、1 刻み進めて足場に着いた状態にする。
        private static Player Standing(TileGrid grid, float x, params string[] abilities)
        {
            var player = new Player(_spec, new AbilitySet(abilities), new Vector2(x, 1f));
            player.Step(InputFrame.None, grid);
            Assert.That(player.Grounded, Is.True);
            return player;
        }

        private static Player Floating(float x, float y, params string[] abilities)
        {
            return new Player(_spec, new AbilitySet(abilities), new Vector2(x, y));
        }

        [Test]
        public void TheFirstStepFromRestAddsOneStepOfAcceleration()
        {
            var grid = Grids.Floor(40, 6);
            var player = Standing(grid, 2f);

            player.Step(Run(1f), grid);

            Assert.That(player.Body.Velocity.X, Is.EqualTo(_spec.GroundAcceleration * Dt).Within(_tolerance));
            Assert.That(player.Facing, Is.EqualTo(1));
        }

        [Test]
        public void RunningSettlesAtTheRunSpeed()
        {
            var grid = Grids.Floor(80, 6);
            var player = Standing(grid, 2f);
            var steps = (int)Math.Ceiling(_spec.RunSpeed / (_spec.GroundAcceleration * Dt)) + 2;

            for (var i = 0; i < steps; i++)
            {
                player.Step(Run(1f), grid);
            }

            Assert.That(player.Body.Velocity.X, Is.EqualTo(_spec.RunSpeed));
        }

        [Test]
        public void AHalfTiltRunsAtHalfTheSpeed()
        {
            var grid = Grids.Floor(80, 6);
            var player = Standing(grid, 2f);

            for (var i = 0; i < 60; i++)
            {
                player.Step(Run(-0.5f), grid);
            }

            Assert.That(player.Body.Velocity.X, Is.EqualTo(-_spec.RunSpeed / 2f));
            Assert.That(player.Facing, Is.EqualTo(-1));
        }

        [Test]
        public void LettingGoSlowsDownByTheDeceleration()
        {
            var grid = Grids.Floor(80, 6);
            var player = Standing(grid, 2f);
            for (var i = 0; i < 60; i++)
            {
                player.Step(Run(1f), grid);
            }

            player.Step(InputFrame.None, grid);

            Assert.That(player.Body.Velocity.X, Is.EqualTo(_spec.RunSpeed - (_spec.GroundDeceleration * Dt)).Within(_tolerance));
        }

        [Test]
        public void InTheAirTheControlIsScaledByAirControl()
        {
            var grid = Grids.Floor(20, 20);
            var player = Floating(5f, 15f);

            player.Step(Run(1f), grid);

            Assert.That(player.Grounded, Is.False);
            Assert.That(player.Body.Velocity.X, Is.EqualTo(_spec.GroundAcceleration * _spec.AirControl * Dt).Within(_tolerance));
        }

        [Test]
        public void HoldingJumpReachesTheJumpHeight()
        {
            var spec = new Spec(jump: new JumpArc(2f, 0.25f));

            var peak = PeakOfJump(spec, Hold);

            // 刻みごとにしか見ないので、最高点を挟む刻みの分だけずれてよい。
            Assert.That(peak, Is.EqualTo(spec.JumpHeight).Within(spec.Gravity * spec.StepSeconds * spec.StepSeconds));
        }

        [Test]
        public void LettingGoOfJumpEarlyCutsTheRiseByTheCutFactor()
        {
            var spec = Spec.Default;
            var dt = spec.StepSeconds;
            var afterPress = spec.JumpSpeed - (spec.Gravity * dt);
            var risenOnPress = (spec.JumpSpeed + afterPress) / 2f * dt;
            var cut = afterPress * spec.JumpCutFactor;
            var expected = risenOnPress + (cut * cut / (2f * spec.Gravity));

            var peak = PeakOfJump(spec, InputFrame.None);

            Assert.That(peak, Is.EqualTo(expected).Within(spec.Gravity * dt * dt));
            Assert.That(peak, Is.LessThan(PeakOfJump(spec, Hold)));
        }

        [Test]
        public void WithinTheCoyoteTimeAJumpStillWorksAfterLeavingTheLedge()
        {
            var grid = Ledge();
            var player = WalkedOffTheLedge(grid);

            // 足場を離れた刻みを含めて、猶予の内に収まる刻みだけ空中で待つ。
            var wait = (int)Math.Floor(_spec.CoyoteSeconds / Dt) - 2;
            Assert.That(wait, Is.GreaterThanOrEqualTo(0));
            for (var i = 0; i < wait; i++)
            {
                player.Step(InputFrame.None, grid);
            }

            player.Step(Press, grid);

            Assert.That(player.Body.Velocity.Y, Is.EqualTo(_spec.JumpSpeed - (_spec.Gravity * Dt)).Within(_tolerance));
        }

        [Test]
        public void AfterTheCoyoteTimeAJumpDoesNothing()
        {
            var grid = Ledge();
            var player = WalkedOffTheLedge(grid);
            var wait = (int)Math.Ceiling(_spec.CoyoteSeconds / Dt) + 1;
            for (var i = 0; i < wait; i++)
            {
                player.Step(InputFrame.None, grid);
            }

            var before = player.Body.Velocity.Y;
            player.Step(Press, grid);

            Assert.That(player.Body.Velocity.Y, Is.LessThan(before));
        }

        [Test]
        public void AJumpPressedJustBeforeLandingJumpsOnLanding()
        {
            var grid = Grids.Floor(10, 20);

            // 1 刻みで落ちるより少しだけ高い所から落とし、押してから数刻みで着地させる。
            var player = Floating(5f, 1f + (_spec.Gravity * Dt * Dt));
            player.Step(Press, grid);
            Assert.That(player.Grounded, Is.False);

            var landed = false;
            var jumped = false;
            var steps = (int)Math.Floor(_spec.JumpBufferSeconds / Dt);
            for (var i = 0; i < steps && !jumped; i++)
            {
                player.Step(Hold, grid);
                landed |= player.Grounded;
                jumped = landed && player.Body.Velocity.Y > 0f;
            }

            Assert.That(landed, Is.True);
            Assert.That(jumped, Is.True);
        }

        [Test]
        public void AJumpPressedLongBeforeLandingIsForgotten()
        {
            var grid = Grids.Floor(10, 40);
            var player = Floating(5f, 30f);
            player.Step(Press, grid);

            for (var i = 0; i < 600 && !player.Grounded; i++)
            {
                player.Step(Hold, grid);
            }

            Assert.That(player.Grounded, Is.True);
            player.Step(Hold, grid);

            Assert.That(player.Body.Velocity.Y, Is.LessThanOrEqualTo(0f));
            Assert.That(player.Grounded, Is.True);
        }

        [Test]
        public void WithoutTheAbilityThereIsNoDoubleJump()
        {
            var grid = Grids.Floor(10, 40);
            var player = Floating(5f, 30f);
            player.Step(InputFrame.None, grid);
            var before = player.Body.Velocity.Y;

            player.Step(Press, grid);

            Assert.That(player.Body.Velocity.Y, Is.LessThan(before));
        }

        [Test]
        public void WithTheAbilityTheDoubleJumpRisesAndIsUsedUp()
        {
            var grid = Grids.Floor(10, 40);
            var player = Floating(5f, 30f, AbilitySet.DoubleJump);
            player.Step(InputFrame.None, grid);

            player.Step(Press, grid);

            Assert.That(player.Body.Velocity.Y, Is.EqualTo(_spec.DoubleJumpSpeed - (_spec.Gravity * Dt)).Within(_tolerance));
            Assert.That(player.AirJumpsLeft, Is.EqualTo(_spec.AirJumps - 1));

            for (var i = 1; i < _spec.AirJumps; i++)
            {
                player.Step(InputFrame.None, grid);
                player.Step(Press, grid);
            }

            player.Step(InputFrame.None, grid);
            var before = player.Body.Velocity.Y;
            player.Step(Press, grid);

            Assert.That(player.AirJumpsLeft, Is.Zero);
            Assert.That(player.Body.Velocity.Y, Is.LessThan(before));
        }

        [Test]
        public void LandingGivesTheAirJumpsBack()
        {
            var grid = Grids.Floor(10, 40);
            var player = Floating(5f, 3f, AbilitySet.DoubleJump);
            player.Step(Press, grid);
            Assert.That(player.AirJumpsLeft, Is.EqualTo(_spec.AirJumps - 1));

            for (var i = 0; i < 600 && !player.Grounded; i++)
            {
                player.Step(InputFrame.None, grid);
            }

            Assert.That(player.Grounded, Is.True);
            Assert.That(player.AirJumpsLeft, Is.EqualTo(_spec.AirJumps));
        }

        [Test]
        public void PushingIntoAWallWhileFallingSlidesAtTheWallSlideSpeed()
        {
            var grid = Wall();
            var player = BesideTheWall();

            for (var i = 0; i < 60; i++)
            {
                player.Step(Run(1f), grid);
            }

            Assert.That(player.WallSliding, Is.True);
            Assert.That(player.Body.Velocity.Y, Is.EqualTo(-_spec.WallSlideSpeed));
        }

        [Test]
        public void NotPushingIntoTheWallFallsFasterThanASlide()
        {
            var grid = Wall();
            var player = BesideTheWall();

            for (var i = 0; i < 60; i++)
            {
                player.Step(InputFrame.None, grid);
            }

            Assert.That(player.WallSliding, Is.False);
            Assert.That(player.Body.Velocity.Y, Is.LessThan(-_spec.WallSlideSpeed));
        }

        [Test]
        public void WithTheAbilityAWallJumpPushesAwayFromTheWall()
        {
            var grid = Wall();
            var player = BesideTheWall(AbilitySet.WallJump);
            for (var i = 0; i < 10; i++)
            {
                player.Step(Run(1f), grid);
            }

            player.Step(new InputFrame(1f, true, true, false), grid);

            Assert.That(player.Body.Velocity.X, Is.EqualTo(-_spec.WallJumpSpeed));
            Assert.That(player.Body.Velocity.Y, Is.EqualTo(_spec.WallJumpVerticalSpeed - (_spec.Gravity * Dt)).Within(_tolerance));
            Assert.That(player.Facing, Is.EqualTo(-1));
        }

        [Test]
        public void RightAfterAWallJumpPushingBackTowardTheWallDoesNotSteer()
        {
            var spec = new Spec(wallJumpLockSeconds: 0.1f);
            var grid = Wall();
            var player = new Player(spec, new AbilitySet(_wallJumpOnly), WallFeet(spec));
            player.Step(Run(1f), grid);
            player.Step(new InputFrame(1f, true, true, false), grid);

            player.Step(new InputFrame(1f, false, true, false), grid);

            Assert.That(player.Body.Velocity.X, Is.EqualTo(-spec.WallJumpSpeed));
        }

        [Test]
        public void WithoutTheAbilityAJumpAtTheWallDoesNothing()
        {
            var grid = Wall();
            var player = BesideTheWall();
            for (var i = 0; i < 10; i++)
            {
                player.Step(Run(1f), grid);
            }

            player.Step(new InputFrame(1f, true, true, false), grid);

            Assert.That(player.Body.Velocity.X, Is.Zero);
            Assert.That(player.Body.Velocity.Y, Is.LessThan(0f));
        }

        [Test]
        public void WithoutTheAbilityThereIsNoDash()
        {
            var grid = Grids.Floor(40, 6);
            var player = Standing(grid, 5f);

            player.Step(DashInput(0f), grid);

            Assert.That(player.Dashing, Is.False);
            Assert.That(player.Body.Velocity.X, Is.Zero);
        }

        [Test]
        public void WithTheAbilityTheDashGoesTheWayItFacesAtTheDashSpeed()
        {
            var grid = Grids.Floor(60, 6);
            var player = Standing(grid, 30f, AbilitySet.Dash);

            player.Step(DashInput(-1f), grid);

            Assert.That(player.Dashing, Is.True);
            Assert.That(player.Facing, Is.EqualTo(-1));
            Assert.That(player.Body.Velocity, Is.EqualTo(new Vector2(-_spec.DashSpeed, 0f)));
        }

        [Test]
        public void ADashInTheAirHoldsTheHeightForTheDashTime()
        {
            var spec = new Spec(stepsPerSecond: 60, dashSeconds: 0.15f);
            var grid = Grids.Floor(80, 40);
            var player = new Player(spec, new AbilitySet(_dashOnly), new Vector2(10f, 30f));
            player.Step(InputFrame.None, grid);
            var height = player.Body.Feet.Y;

            player.Step(DashInput(0f), grid);
            var steps = 1;
            while (player.Dashing && steps < 600)
            {
                player.Step(InputFrame.None, grid);
                steps++;
            }

            // 0.15 秒は 60 分の 1 秒の刻みでちょうど 9 刻み。
            Assert.That(steps, Is.EqualTo(9));
            Assert.That(player.Body.Feet.Y, Is.EqualTo(height));
        }

        [Test]
        public void TheDashIsUsedOnceUntilLanding()
        {
            var spec = new Spec(dashCooldownSeconds: 0f);
            var grid = Grids.Floor(80, 40);
            var player = new Player(spec, new AbilitySet(_dashOnly), new Vector2(10f, 30f));
            player.Step(DashInput(1f), grid);
            while (player.Dashing)
            {
                player.Step(InputFrame.None, grid);
            }

            player.Step(DashInput(1f), grid);

            Assert.That(player.Dashing, Is.False);
        }

        [Test]
        public void OnTheGroundTheDashWaitsForTheCooldown()
        {
            var grid = Grids.Floor(200, 6);
            var player = Standing(grid, 5f, AbilitySet.Dash);
            player.Step(DashInput(1f), grid);
            var used = 1;
            while (player.Dashing)
            {
                player.Step(InputFrame.None, grid);
                used++;
            }

            Assert.That(used, Is.EqualTo(_spec.DashSteps));

            // 待ちの終わりの 2 刻み手前でもう一度押す。終わりちょうどを狙うと、秒の誤差で 1 刻みずれて結果が揺れる。
            var waitSteps = (int)Math.Floor(_spec.DashCooldownSeconds / Dt) - used - 2;
            Assert.That(waitSteps, Is.GreaterThanOrEqualTo(0));
            for (var i = 0; i < waitSteps; i++)
            {
                player.Step(InputFrame.None, grid);
            }

            player.Step(DashInput(1f), grid);
            Assert.That(player.Dashing, Is.False, "still cooling down");

            for (var i = 0; i < 4; i++)
            {
                player.Step(InputFrame.None, grid);
            }

            player.Step(DashInput(1f), grid);
            Assert.That(player.Dashing, Is.True, "the cooldown is over");
        }

        [Test]
        public void AnAbilityAddedLaterCanBeUsedRightAway()
        {
            var grid = Grids.Floor(40, 6);
            var player = Standing(grid, 5f);

            player.Abilities.Add(AbilitySet.Dash);
            player.Step(DashInput(1f), grid);

            Assert.That(player.Dashing, Is.True);
        }

        [Test]
        public void StandingOnSpikesIsReported()
        {
            var grid = Grids.From(
                "....",
                "....",
                "....",
                "^^^^");
            var player = new Player(_spec, new AbilitySet(), new Vector2(2f, 1f));

            player.Step(InputFrame.None, grid);

            Assert.That(player.TouchedSpike, Is.True);
            Assert.That(player.Grounded, Is.True);
        }

        [Test]
        public void AdvanceGivesThePressToTheFirstStepOnly()
        {
            var spec = new Spec(airJumps: 3);
            var grid = Grids.Floor(10, 40);
            var player = new Player(spec, new AbilitySet(_doubleJumpOnly), new Vector2(5f, 30f));

            player.Advance(Press, grid, 3);

            Assert.That(player.AirJumpsLeft, Is.EqualTo(2));
        }

        [Test]
        public void APressInAFrameWithNoStepIsCarriedByTheLatchToTheNextStep()
        {
            var grid = Grids.Floor(10, 20);
            var player = Standing(grid, 5f);
            var latch = new ButtonLatch();

            latch.Add(Press.Presses);
            player.Advance(Press, grid, 0);
            latch.Add(Hold.Presses);
            player.Advance(Hold.WithPresses(latch.TakePresses()), grid, 1);

            Assert.That(player.Grounded, Is.False);
            Assert.That(player.Body.Velocity.Y, Is.GreaterThan(0f));
        }

        [Test]
        public void ADashPressInAFrameWithNoStepIsCarriedByTheLatchToTheNextStep()
        {
            var grid = Grids.Floor(40, 6);
            var player = Standing(grid, 5f, AbilitySet.Dash);
            var latch = new ButtonLatch();

            latch.Add(DashInput(1f).Presses);
            player.Advance(DashInput(1f), grid, 0);
            latch.Add(Run(1f).Presses);
            player.Advance(Run(1f).WithPresses(latch.TakePresses()), grid, 1);

            Assert.That(player.Dashing, Is.True);
        }

        [Test]
        public void NoStepMovesNothingAndANegativeStepCountIsRefused()
        {
            var grid = Grids.Floor(10, 20);
            var player = Standing(grid, 5f);
            var feet = player.Body.Feet;

            player.Advance(Press, grid, 0);

            Assert.That(player.Body.Feet, Is.EqualTo(feet));
            Assert.That(player.Grounded, Is.True);
            Assert.Throws<ArgumentOutOfRangeException>(() => player.Advance(InputFrame.None, grid, -1));
        }

        [Test]
        public void PlaceMovesThePlayerAndForgetsTheMotion()
        {
            var grid = Grids.Floor(40, 6);
            var player = Standing(grid, 5f, AbilitySet.Dash);
            player.Step(DashInput(1f), grid);

            player.Place(new Vector2(20f, 1f));

            Assert.That(player.Body.Feet, Is.EqualTo(new Vector2(20f, 1f)));
            Assert.That(player.Body.Velocity, Is.EqualTo(Vector2.Zero));
            Assert.That(player.Dashing, Is.False);
        }

        [Test]
        public void TransferMovesThePlayerAndKeepsTheMotion()
        {
            var grid = Grids.Floor(40, 6);
            var player = Standing(grid, 5f);
            for (var i = 0; i < 60; i++)
            {
                player.Step(Run(1f), grid);
            }

            player.Transfer(new Vector2(20f, 1f));

            Assert.That(player.Body.Feet, Is.EqualTo(new Vector2(20f, 1f)));
            Assert.That(player.Body.Velocity.X, Is.EqualTo(_spec.RunSpeed));
        }

        [Test]
        public void KnockPushesAndIgnoresTheStickForTheLockTime()
        {
            var grid = Grids.Floor(40, 6);
            var player = Standing(grid, 20f, AbilitySet.Dash);
            player.Step(DashInput(1f), grid);
            Assert.That(player.Dashing, Is.True);

            player.Knock(new Vector2(-6f, 5f), 0.1f);
            player.Step(Run(1f), grid);

            Assert.That(player.Dashing, Is.False);
            Assert.That(player.Body.Velocity.X, Is.EqualTo(-6f), "the stick does not steer while locked");
            Assert.That(player.Body.Velocity.Y, Is.EqualTo(5f - (_spec.Gravity * Dt)).Within(_tolerance));

            for (var i = 0; i < 30; i++)
            {
                player.Step(Run(1f), grid);
            }

            Assert.That(player.Body.Velocity.X, Is.GreaterThan(0f), "the stick steers again after the lock");
        }

        [Test]
        public void AGroundJumpRightAfterAKnockDoesNotOverrideIt()
        {
            var grid = Grids.Floor(40, 6);
            var player = Standing(grid, 20f);

            player.Knock(new Vector2(-6f, 5f), 0.1f);

            Assert.That(player.Grounded, Is.False);

            player.Step(Press, grid);

            Assert.That(player.Body.Velocity.Y, Is.EqualTo(5f - (_spec.Gravity * Dt)).Within(_tolerance));
        }

        [Test]
        public void AKnockUsesUpTheCoyoteTime()
        {
            var grid = Ledge();
            var player = WalkedOffTheLedge(grid);

            player.Knock(new Vector2(-6f, 2f), 0.1f);
            player.Step(Press, grid);

            Assert.That(player.Body.Velocity.Y, Is.EqualTo(2f - (_spec.Gravity * Dt)).Within(_tolerance));
        }

        [Test]
        public void KnockRefusesAnEndlessPushOrANegativeLock()
        {
            var player = Floating(5f, 5f);

            Assert.Throws<ArgumentOutOfRangeException>(() => player.Knock(new Vector2(float.NaN, 0f), 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => player.Knock(Vector2.Zero, -1f));
        }

        [Test]
        public void MissingPartsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => _ = new Player(null, new AbilitySet(), Vector2.Zero));
            Assert.Throws<ArgumentNullException>(() => _ = new Player(_spec, null, Vector2.Zero));
            Assert.Throws<ArgumentNullException>(() => Floating(0f, 0f).Step(InputFrame.None, null));
        }

        // 足場の上で 1 刻み立たせてから押し、上がりきるまでの足の最高点を、足場からの高さで返す。
        internal static float PeakOfJump(Spec spec, InputFrame afterPress)
        {
            var rows = (int)Math.Ceiling(spec.JumpHeight + spec.BodyHeight) + 4;
            var grid = Grids.Floor(5, rows);
            var player = new Player(spec, new AbilitySet(), new Vector2(2.5f, 1f));
            player.Step(InputFrame.None, grid);
            Assert.That(player.Grounded, Is.True);

            player.Step(new InputFrame(0f, true, true, false), grid);
            var peak = player.Body.Feet.Y;
            for (var i = 0; i < 10000 && player.Body.Velocity.Y > 0f; i++)
            {
                player.Step(afterPress, grid);
                peak = Math.Max(peak, player.Body.Feet.Y);
            }

            return peak - 1f;
        }

        // 左の 4 マスだけに床がある。
        private static TileGrid Ledge()
        {
            var grid = new TileGrid(40, 20);
            grid.Fill(0, 0, 4, 1, Tile.Solid);
            return grid;
        }

        // 足場の端から右へ歩き出し、足場を離れた刻みで止める。
        private static Player WalkedOffTheLedge(TileGrid grid)
        {
            var player = Standing(grid, 2f);
            for (var i = 0; i < 600 && player.Grounded; i++)
            {
                player.Step(Run(1f), grid);
            }

            Assert.That(player.Grounded, Is.False);
            return player;
        }

        // x = 5 から右が上から下まで壁で、床は無い。
        private static TileGrid Wall()
        {
            var grid = new TileGrid(10, 60);
            grid.Fill(5, 0, 5, 60, Tile.Solid);
            return grid;
        }

        private static Vector2 WallFeet(Spec spec)
        {
            return new Vector2(5f - (spec.BodyWidth / 2f), 50f);
        }

        private static Player BesideTheWall(params string[] abilities)
        {
            return new Player(_spec, new AbilitySet(abilities), WallFeet(_spec));
        }
    }
}
