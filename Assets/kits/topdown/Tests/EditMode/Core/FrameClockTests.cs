using System;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;
using static TopDown.Core.Tests.TestContent;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FrameClockTests
    {
        // 押す時刻を 60 分の偶数秒 (20fps と 30fps のフレームの境) の 0.01 秒後に置くのは、どのフレームレートでも押下が同じ刻みに入るようにするため。
        private const double _dodgeAt = 0.51;
        private const double _attackAt = 1.01;

        [TestCase(30)]
        [TestCase(20)]
        public void TheSameInputsEndTheSameAtAnyFrameRate(int framesPerSecond)
        {
            var slow = Play(LongRoom(), framesPerSecond, 2.0);
            var fast = Play(LongRoom(), 144, 2.0);

            Assert.That(slow.Dodges, Is.EqualTo(1));
            Assert.That(slow.Attacks, Is.EqualTo(1));
            Assert.That(fast.Dodges, Is.EqualTo(slow.Dodges));
            Assert.That(fast.Attacks, Is.EqualTo(slow.Attacks));
            Assert.That(fast.Steps, Is.EqualTo(120));
            Assert.That(slow.Steps, Is.EqualTo(120));
            Assert.That(fast.Game.Player.Position, Is.EqualTo(slow.Game.Player.Position));
            Assert.That(fast.Game.Player.Facing, Is.EqualTo(slow.Game.Player.Facing));
            Assert.That(fast.Game.Player.Stamina.Current, Is.EqualTo(slow.Game.Player.Stamina.Current));
            Assert.That(fast.Game.ElapsedSeconds, Is.EqualTo(slow.Game.ElapsedSeconds));
            Assert.That(fast.Game.RemainingSeconds, Is.EqualTo(slow.Game.RemainingSeconds));
        }

        [TestCase(30)]
        [TestCase(20)]
        public void TheTimeLimitRunsOutAtTheSameStepAtAnyFrameRate(int framesPerSecond)
        {
            var spec = new Spec(timeLimitSeconds: 1f);
            var slow = Play(LongRoom(spec), framesPerSecond, 2.0);
            var fast = Play(LongRoom(spec), 144, 2.0);

            Assert.That(slow.Game.Outcome, Is.EqualTo(Outcome.TimeUp));
            Assert.That(fast.Game.Outcome, Is.EqualTo(Outcome.TimeUp));
            Assert.That(fast.Steps, Is.EqualTo(slow.Steps));
            Assert.That(fast.Game.ElapsedSeconds, Is.EqualTo(slow.Game.ElapsedSeconds));
            Assert.That(fast.Game.Player.Position, Is.EqualTo(slow.Game.Player.Position));
        }

        [Test]
        public void ADodgePressedInAFrameWithNoStepIsKeptForTheNextStep()
        {
            var game = Started(LongRoom());
            var clock = GameClock.For(game);
            var dodges = 0;
            game.PlayerDodged += () => dodges++;

            Assert.That(Advance(clock, new InputFrame(Vector2.Zero, true, false), 0.005), Is.Zero);
            Assert.That(dodges, Is.Zero);
            Assert.That(Advance(clock, InputFrame.None, 0.015), Is.EqualTo(1));
            Assert.That(dodges, Is.EqualTo(1));
            Assert.That(game.Player.IsDodging, Is.True);
        }

        [Test]
        public void APressIsUsedOnceEvenWhenAFrameRunsSeveralSteps()
        {
            var game = Started(LongRoom(new Spec(dodgeCooldownSeconds: 0f)));
            var clock = GameClock.For(game);
            var dodges = 0;
            game.PlayerDodged += () => dodges++;

            Assert.That(Advance(clock, new InputFrame(Vector2.Zero, true, false), 0.05), Is.EqualTo(3));
            Assert.That(dodges, Is.EqualTo(1));
        }

        [Test]
        public void ALongFrameIsCutAtTheTunedMaxSteps()
        {
            var game = Started(LongRoom(new Spec(stepsPerSecond: 50, maxStepsPerFrame: 4)));
            var clock = GameClock.For(game);

            Assert.That(clock.StepSeconds, Is.EqualTo(0.02).Within(1e-9));
            Assert.That(Advance(clock, InputFrame.None, 1.0), Is.EqualTo(4));
            Assert.That(game.ElapsedSeconds, Is.EqualTo(0.08).Within(1e-5));
            Assert.That(Advance(clock, InputFrame.None, 0.02), Is.EqualTo(1), "the cut time is not caught up later");
        }

        [Test]
        public void TheDefaultStepIsASixtiethAndAtMostATenthOfASecondPerFrame()
        {
            Assert.That(Spec.Default.StepsPerSecond, Is.EqualTo(60));
            Assert.That(Spec.Default.MaxStepsPerFrame, Is.EqualTo(6));
            Assert.That(GameClock.For(Started(LongRoom())).StepSeconds, Is.EqualTo(1.0 / 60.0));
        }

        [Test]
        public void NoStepRunsAfterTheGameHasEnded()
        {
            var game = Started(LongRoom(new Spec(timeLimitSeconds: 0.04f)));
            var clock = GameClock.For(game);

            Assert.That(Advance(clock, InputFrame.None, 0.1), Is.EqualTo(3));
            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
        }

        private static Content LongRoom(Spec spec = null)
        {
            return Make(new[] { new RoomSpec("long", RoomWidth, 30f, new[] { At(DummyKind, 6f, 12f) }) }, new[] { Dummy() }, spec);
        }

        private static Run Play(Content content, int framesPerSecond, double seconds)
        {
            var run = new Run(Started(content));
            var clock = GameClock.For(run.Game);
            run.Game.PlayerDodged += () => run.Dodges++;
            run.Game.PlayerAttacked += () => run.Attacks++;
            var frame = 1.0 / framesPerSecond;
            var frames = (int)Math.Round(seconds * framesPerSecond);
            for (var i = 1; i <= frames; i++)
            {
                var previous = (i - 1) * frame;
                var now = i * frame;
                var input = new InputFrame(new Vector2(0f, 0.5f), Crossed(previous, now, _dodgeAt), Crossed(previous, now, _attackAt));
                run.Steps += Advance(clock, input, frame);
            }

            return run;
        }

        // Bootstrap と同じく、読んだ入力の押下をそのまま預ける。
        private static int Advance(FrameClock<InputFrame> clock, InputFrame input, double frameSeconds)
        {
            return clock.Advance(input, input.Presses, frameSeconds);
        }

        private static bool Crossed(double previous, double now, double at)
        {
            return previous < at && at <= now;
        }

        private sealed class Run
        {
            public Run(Game game)
            {
                Game = game;
            }

            public Game Game { get; }

            public int Steps { get; set; }

            public int Dodges { get; set; }

            public int Attacks { get; set; }
        }
    }
}
