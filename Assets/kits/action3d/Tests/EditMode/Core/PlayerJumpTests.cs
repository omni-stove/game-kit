using System;
using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    // 期待値は Spec の値から出し、既定値を変えてもテストを書き直さずに済むようにする。
    public sealed class PlayerJumpTests
    {
        private const float _tolerance = 1e-3f;

        private const PlayerEvent _anyJump = PlayerEvent.Jumped | PlayerEvent.DoubleJumped | PlayerEvent.WallJumped;

        private static readonly Spec _spec = Spec.Default;

        // 二段ジャンプが代わりに出て、地上のジャンプが出なかったことを見落とさないよう、空中で跳べない体で確かめる。
        private static readonly Spec _noAirJumps = new Spec(airJumps: 0);

        private static float Dt => _spec.StepSeconds;

        private static InputFrame Press => new InputFrame(Vector2.Zero, 0f, true, true);

        private static InputFrame Hold => new InputFrame(Vector2.Zero, 0f, false, true);

        private static InputFrame Pound => new InputFrame(Vector2.Zero, 0f, false, false, true);

        // 床から跳び、then を入力し続けて、足元が最も高くなった高さを返す。
        internal static float PeakOfJump(Spec spec, InputFrame then)
        {
            var stage = Stages.Floor();
            var player = PlayerRunTests.Standing(spec, stage, Vector3.Zero);
            Assert.That(player.Step(Press, stage) & PlayerEvent.Jumped, Is.EqualTo(PlayerEvent.Jumped));

            var peak = player.Feet.Y;
            for (var i = 0; i < spec.StepsPerSecond * 10 && !player.Grounded; i++)
            {
                player.Step(then, stage);
                peak = Math.Max(peak, player.Feet.Y);
            }

            Assert.That(player.Grounded, Is.True);
            return peak;
        }

        [Test]
        public void HoldingJumpPeaksAtTheJumpHeight()
        {
            var peak = PeakOfJump(_spec, Hold);

            // 刻みごとにしか見ないので、最高点を挟む刻みの分だけずれてよい。
            Assert.That(peak, Is.EqualTo(_spec.JumpHeight).Within(_spec.Gravity * Dt * Dt));
        }

        [Test]
        public void LettingGoAtOnceStaysBelowHalfTheJumpHeight()
        {
            var peak = PeakOfJump(_spec, InputFrame.None);

            Assert.That(peak, Is.GreaterThan(0f));
            Assert.That(peak, Is.LessThanOrEqualTo(_spec.JumpHeight / 2f));
        }

        [Test]
        public void WithinTheCoyoteTimeAJumpStillWorksAfterRunningOffTheEdge()
        {
            var stage = Stages.Of(new[] { Stages.Ledge });
            var player = RunOffTheLedge(stage);

            var events = player.Step(Press, stage);

            Assert.That(events & _anyJump, Is.EqualTo(PlayerEvent.Jumped));
            Assert.That(player.VerticalSpeed, Is.EqualTo(_noAirJumps.JumpSpeed - (_noAirJumps.Gravity * Dt)).Within(_tolerance));
        }

        [Test]
        public void PastTheCoyoteTimeAJumpDoesNothing()
        {
            var stage = Stages.Of(new[] { Stages.Ledge });
            var player = RunOffTheLedge(stage);
            var wait = (int)Math.Ceiling(_noAirJumps.CoyoteSeconds * _noAirJumps.StepsPerSecond) + 1;
            for (var i = 0; i < wait; i++)
            {
                player.Step(PlayerRunTests.Move(1f, 0f), stage);
            }

            var events = player.Step(Press, stage);

            Assert.That(events & _anyJump, Is.EqualTo(PlayerEvent.None));
            Assert.That(player.VerticalSpeed, Is.LessThan(0f));
        }

        [Test]
        public void WithNoCoyoteTimeInTheSpecAJumpRightAfterTheEdgeDoesNothing()
        {
            var stage = Stages.Of(new[] { Stages.Ledge });
            var player = RunOffTheLedge(new Spec(coyoteSeconds: 0f, airJumps: 0), stage);

            var events = player.Step(Press, stage);

            Assert.That(events & _anyJump, Is.EqualTo(PlayerEvent.None));
        }

        [Test]
        public void WithNoJumpBufferInTheSpecAJumpPressedBeforeLandingIsDropped()
        {
            var stage = Stages.Floor();
            var player = new Player(new Spec(jumpBufferSeconds: 0f, airJumps: 0), new Vector3(0f, 0.1f, 0f));

            var events = player.Step(Press, stage);
            for (var i = 0; i < 10; i++)
            {
                events |= player.Step(Hold, stage);
            }

            Assert.That(events & _anyJump, Is.EqualTo(PlayerEvent.None));
            Assert.That(player.Grounded, Is.True);
        }

        [Test]
        public void AJumpPressedJustBeforeLandingFiresOnLanding()
        {
            var stage = Stages.Floor();
            var player = new Player(_noAirJumps, new Vector3(0f, 0.1f, 0f));

            Assert.That(player.Step(Press, stage) & _anyJump, Is.EqualTo(PlayerEvent.None));
            var jumped = false;
            for (var i = 0; i < 10 && !jumped; i++)
            {
                jumped = (player.Step(Hold, stage) & PlayerEvent.Jumped) != 0;
            }

            Assert.That(jumped, Is.True);
        }

        [Test]
        public void AJumpPressedLongBeforeLandingIsForgotten()
        {
            var stage = Stages.Floor();
            var player = new Player(_noAirJumps, new Vector3(0f, 5f, 0f));

            player.Step(Press, stage);
            var events = PlayerEvent.None;
            for (var i = 0; i < 120; i++)
            {
                events |= player.Step(Hold, stage);
            }

            Assert.That(events & _anyJump, Is.EqualTo(PlayerEvent.None));
            Assert.That(player.Grounded, Is.True);
        }

        [Test]
        public void InTheAirASecondJumpRisesByTheDoubleJumpHeight()
        {
            var stage = Stages.Floor();
            var player = new Player(_spec, new Vector3(0f, 10f, 0f));

            var events = player.Step(Press, stage);

            Assert.That(events & _anyJump, Is.EqualTo(PlayerEvent.DoubleJumped));
            Assert.That(player.AirJumpsLeft, Is.EqualTo(_spec.AirJumps - 1));

            var peak = player.Feet.Y;
            while (player.VerticalSpeed > 0f)
            {
                player.Step(Hold, stage);
                peak = Math.Max(peak, player.Feet.Y);
            }

            Assert.That(peak - 10f, Is.EqualTo(_spec.DoubleJumpHeight).Within(_spec.Gravity * Dt * Dt));
        }

        [Test]
        public void TheAirJumpsRunOutAndComeBackOnLanding()
        {
            var stage = Stages.Floor();
            var player = new Player(new Spec(airJumps: 1), new Vector3(0f, 10f, 0f));

            Assert.That(player.Step(Press, stage) & _anyJump, Is.EqualTo(PlayerEvent.DoubleJumped));
            Assert.That(player.Step(Press, stage) & _anyJump, Is.EqualTo(PlayerEvent.None));
            Assert.That(player.AirJumpsLeft, Is.EqualTo(0));

            for (var i = 0; i < 300 && !player.Grounded; i++)
            {
                player.Step(InputFrame.None, stage);
            }

            Assert.That(player.Grounded, Is.True);
            Assert.That(player.AirJumpsLeft, Is.EqualTo(1));
        }

        [Test]
        public void TouchingAWallInTheAirJumpsAwayFromIt()
        {
            // x = 1 に壁の面がある。足元を 1 - 半径に置くと、体の右の面が壁に触れる。
            var stage = Stages.Floor(Stages.Box(1f, 0f, -5f, 2f, 20f, 5f));
            var player = new Player(_spec, new Vector3(1f - _spec.BodyRadius, 5f, 0f));

            var events = player.Step(Press, stage);

            Assert.That(events & _anyJump, Is.EqualTo(PlayerEvent.WallJumped));
            Assert.That(player.Facing, Is.EqualTo(-90f).Within(_tolerance));
            Assert.That(player.Velocity.X, Is.EqualTo(-_spec.WallJumpSpeed).Within(_tolerance));
            Assert.That(player.VerticalSpeed, Is.EqualTo(_spec.WallJumpVerticalSpeed - (_spec.Gravity * Dt)).Within(_tolerance));
            Assert.That(player.AirJumpsLeft, Is.EqualTo(_spec.AirJumps));
        }

        [Test]
        public void RightAfterAWallJumpTheStickDoesNotPullBackToTheWall()
        {
            var stage = Stages.Floor(Stages.Box(1f, 0f, -5f, 2f, 20f, 5f));
            var player = new Player(_spec, new Vector3(1f - _spec.BodyRadius, 5f, 0f));
            player.Step(Press, stage);

            player.Step(PlayerRunTests.Move(1f, 0f), stage);

            Assert.That(player.Speed, Is.EqualTo(_spec.WallJumpSpeed));
            Assert.That(player.Facing, Is.EqualTo(-90f).Within(_tolerance));
        }

        [Test]
        public void AWallOutOfReachGivesTheDoubleJumpInstead()
        {
            var stage = Stages.Floor(Stages.Box(1f, 0f, -5f, 2f, 20f, 5f));
            var player = new Player(_spec, new Vector3(0.5f - _spec.BodyRadius, 5f, 0f));

            Assert.That(player.Step(Press, stage) & _anyJump, Is.EqualTo(PlayerEvent.DoubleJumped));
        }

        [Test]
        public void APoundHangsThenDropsStraightDownAtThePoundSpeed()
        {
            var stage = Stages.Floor();
            var player = new Player(_spec, new Vector3(0f, 5f, 0f));
            player.Step(PlayerRunTests.Move(0f, 1f), stage);
            var height = player.Feet.Y;
            var x = player.Feet.X;
            var z = player.Feet.Z;

            Assert.That(player.Step(Pound, stage) & PlayerEvent.PoundStarted, Is.EqualTo(PlayerEvent.PoundStarted));
            Assert.That(player.Pounding, Is.True);
            Assert.That(player.Speed, Is.EqualTo(0f));

            // 押した刻みも数えて、止まる刻みの数だけ高さが変わらない。
            for (var i = 1; i < _spec.GroundPoundHangSteps; i++)
            {
                player.Step(PlayerRunTests.Move(0f, 1f), stage);
            }

            Assert.That(player.Feet.Y, Is.EqualTo(height));

            player.Step(PlayerRunTests.Move(0f, 1f), stage);

            Assert.That(player.Feet.Y, Is.EqualTo(height - (_spec.GroundPoundSpeed * Dt)).Within(_tolerance));
            Assert.That(player.Feet.X, Is.EqualTo(x));
            Assert.That(player.Feet.Z, Is.EqualTo(z));

            var events = PlayerEvent.None;
            for (var i = 0; i < 120 && !player.Grounded; i++)
            {
                events = player.Step(InputFrame.None, stage);
            }

            Assert.That(events & PlayerEvent.PoundLanded, Is.EqualTo(PlayerEvent.PoundLanded));
            Assert.That(player.Pounding, Is.False);
            Assert.That(player.Feet.Y, Is.EqualTo(0f).Within(_tolerance));
        }

        [Test]
        public void APoundOnTheGroundDoesNothing()
        {
            var stage = Stages.Floor();
            var player = PlayerRunTests.Standing(_spec, stage, Vector3.Zero);

            Assert.That(player.Step(Pound, stage) & PlayerEvent.PoundStarted, Is.EqualTo(PlayerEvent.None));
            Assert.That(player.Pounding, Is.False);
        }

        [Test]
        public void HittingACeilingEndsTheRise()
        {
            var stage = Stages.Floor(Stages.Box(-5f, 2.5f, -5f, 5f, 3f, 5f));
            var player = PlayerRunTests.Standing(_spec, stage, Vector3.Zero);
            player.Step(Press, stage);

            var touched = false;
            for (var i = 0; i < 60 && !touched; i++)
            {
                player.Step(Hold, stage);
                touched = (player.Contacts & BoxContacts.Above) != 0;
            }

            Assert.That(touched, Is.True);
            Assert.That(player.Box.Max.Y, Is.EqualTo(2.5f).Within(_tolerance));
            Assert.That(player.VerticalSpeed, Is.EqualTo(0f));
        }

        // 崖の手前に立たせて +X へ走り、足場を離れた最初の刻みで止める。
        private static Player RunOffTheLedge(Stage stage)
        {
            return RunOffTheLedge(_noAirJumps, stage);
        }

        private static Player RunOffTheLedge(Spec spec, Stage stage)
        {
            var player = PlayerRunTests.Standing(spec, stage, new Vector3(-1f, 0f, 0f));
            for (var i = 0; i < 120 && player.Grounded; i++)
            {
                player.Step(PlayerRunTests.Move(1f, 0f), stage);
            }

            Assert.That(player.Grounded, Is.False);
            return player;
        }
    }
}
