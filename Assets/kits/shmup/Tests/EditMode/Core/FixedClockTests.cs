using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    // shmup の既定の刻み (60 毎秒・1 フレームに 5 刻みまで) で、Bootstrap と同じ渡し方をした FixedStep と FrameClock の数え方を確かめる。
    public sealed class FixedClockTests
    {
        [Test]
        public void TheDefaultStepIsASixtiethOfASecondAndAtMostFivePerFrame()
        {
            Assert.That(Spec.Default.StepsPerSecond, Is.EqualTo(60));
            Assert.That(Spec.Default.MaxStepsPerFrame, Is.EqualTo(5));
            Assert.That(Spec.Default.StepSeconds, Is.EqualTo(1f / 60f));
            Assert.That(Spec.Default.StepSeconds, Is.EqualTo(BulletPool.DefaultStepSeconds));
        }

        [Test]
        public void TheGameStepsAtTheSpecStep()
        {
            var game = new Game(Content.Default);

            Assert.That(game.StepSeconds, Is.EqualTo(Spec.Default.StepSeconds));
            Assert.That(game.EnemyBullets.StepSeconds, Is.EqualTo(Spec.Default.StepSeconds));
            Assert.That(game.Shots.StepSeconds, Is.EqualTo(Spec.Default.StepSeconds));
            Assert.That(game.FocusShots.StepSeconds, Is.EqualTo(Spec.Default.StepSeconds));
        }

        [Test]
        public void ATunedStepIsUsedByTheGameAndItsBullets()
        {
            var game = new Game(new Content(new Spec(stepsPerSecond: 50), PatternCatalog.Default, EnemyCatalog.Default, StageSpec.Default));

            Assert.That(game.StepSeconds, Is.EqualTo(0.02f));
            Assert.That(game.EnemyBullets.StepSeconds, Is.EqualTo(0.02f));
        }

        [Test]
        public void OneFrameOfASixtiethIsOneStep()
        {
            var clock = Clock();

            Assert.That(clock.Advance(1d / 60d), Is.EqualTo(1));
        }

        [Test]
        public void ShortFramesAddUpToAStep()
        {
            var clock = Clock();

            Assert.That(clock.Advance(0.008d), Is.Zero);
            Assert.That(clock.Advance(0.009d), Is.EqualTo(1));
        }

        [Test]
        public void ALongStallIsCutAtTheLimitAndNotCaughtUpLater()
        {
            var clock = Clock();

            Assert.That(clock.Advance(1d), Is.EqualTo(5));
            Assert.That(clock.Advance(0d), Is.Zero);
        }

        [Test]
        public void ANegativeElapsedTimeIsRefused()
        {
            var clock = Clock();

            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-1d));
        }

        [Test]
        public void ABombPressedInAFrameWithNoStepIsUsedByTheNextStepOnly()
        {
            var steps = new List<InputFrame>();
            var clock = Clock(steps);
            var bomb = new InputFrame(Vector2.Zero, false, true, true);

            Assert.That(clock.Advance(bomb, bomb.Presses, 0.008d), Is.Zero);
            Assert.That(clock.Advance(InputFrame.None, 0, 0.009d + (2d / 60d)), Is.EqualTo(3));
            Assert.That(steps[0].Bomb, Is.True);
            Assert.That(steps[1].Bomb, Is.False, "a second step in the same frame does not bomb again");
            Assert.That(steps[2].Bomb, Is.False);
        }

        [Test]
        public void ABombPressedInAFrameWithSeveralStepsBombsOnce()
        {
            var steps = new List<InputFrame>();
            var clock = Clock(steps);
            var bomb = new InputFrame(Vector2.Zero, true, true, true);

            Assert.That(clock.Advance(bomb, bomb.Presses, 3d / 60d), Is.EqualTo(3));
            Assert.That(steps.FindAll(step => step.Bomb), Has.Count.EqualTo(1));
            Assert.That(steps.TrueForAll(step => step.Focus && step.Shot), Is.True, "what is held is passed to every step");
        }

        [Test]
        public void NoStepRunsAfterTheGameIsOver()
        {
            var steps = new List<InputFrame>();
            var clock = new FrameClock<InputFrame>(
                Spec.Default.StepsPerSecond,
                Spec.Default.MaxStepsPerFrame,
                (input, presses) => input.WithPresses(presses),
                () => steps.Count < 2,
                steps.Add);

            Assert.That(clock.Advance(InputFrame.None, 0, 4d / 60d), Is.EqualTo(2));
        }

        private static FixedStep Clock()
        {
            return new FixedStep(Spec.Default.StepsPerSecond, Spec.Default.MaxStepsPerFrame);
        }

        // Bootstrap と同じく、ボムの押下をビットで預け、刻みごとに入力へ戻す。
        private static FrameClock<InputFrame> Clock(List<InputFrame> steps)
        {
            return new FrameClock<InputFrame>(
                Spec.Default.StepsPerSecond,
                Spec.Default.MaxStepsPerFrame,
                (input, presses) => input.WithPresses(presses),
                () => true,
                steps.Add);
        }
    }
}
