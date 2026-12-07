using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    // shmup の既定の刻み (60 毎秒・1 フレームに 5 刻みまで) で、Bootstrap と同じ渡し方をした FixedStep の数え方を確かめる。
    public sealed class FixedClockTests
    {
        [Test]
        public void TheDefaultStepIsASixtiethOfASecondAndAtMostFivePerFrame()
        {
            Assert.That(Spec.Default.StepsPerSecond, Is.EqualTo(60));
            Assert.That(Spec.Default.MaxStepsPerFrame, Is.EqualTo(5));
            Assert.That(Spec.Default.StepSeconds, Is.EqualTo(1f / 60f));
            Assert.That(BulletPool.DefaultStepSeconds, Is.EqualTo(Spec.Default.StepSeconds));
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

        private static FixedStep Clock()
        {
            return new FixedStep(Spec.Default.StepsPerSecond, Spec.Default.MaxStepsPerFrame);
        }
    }
}
