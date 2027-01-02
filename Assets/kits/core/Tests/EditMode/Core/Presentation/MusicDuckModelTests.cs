using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class MusicDuckModelTests
    {
        private const float _tolerance = 1e-5f;

        // 0.5 まで 1 秒で下げ、2 秒で戻す。最後の声から 0.5 秒は戻さない。
        private static readonly MusicDuckSpec _spec = new MusicDuckSpec(duckedLevel: 0.5f, duckSeconds: 1f, restoreSeconds: 2f, restoreDelaySeconds: 0.5f);

        [Test]
        public void NothingAskedLeavesTheMusicAtFullVolume()
        {
            var duck = new MusicDuckModel(_spec);

            Assert.That(duck.LevelAt(0.0), Is.EqualTo(1f));
            Assert.That(duck.LevelAt(10.0), Is.EqualTo(1f));
            Assert.That(duck.ReasonCount, Is.EqualTo(0));
        }

        [Test]
        public void ADuckLowersSmoothlyAndARestoreRaisesAfterTheDelay()
        {
            var duck = new MusicDuckModel(_spec);
            duck.Duck("speech", 0.0);

            Assert.That(duck.LevelAt(0.5), Is.EqualTo(0.75f).Within(_tolerance));
            Assert.That(duck.LevelAt(1.0), Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(duck.LevelAt(3.0), Is.EqualTo(0.5f).Within(_tolerance), "it stays down while the reason is held");
            Assert.That(duck.IsDucking("speech"), Is.True);

            Assert.That(duck.Release("speech", 3.0), Is.True);
            Assert.That(duck.IsDucking("speech"), Is.False);
            Assert.That(duck.LevelAt(3.5), Is.EqualTo(0.5f).Within(_tolerance), "waits the restore delay");
            Assert.That(duck.LevelAt(4.5), Is.EqualTo(0.75f).Within(_tolerance));
            Assert.That(duck.LevelAt(5.5), Is.EqualTo(1f).Within(_tolerance));
            Assert.That(duck.LevelAt(9.0), Is.EqualTo(1f));
        }

        [Test]
        public void OverlappingReasonsKeepTheMusicDownUntilTheLastIsReleased()
        {
            var duck = new MusicDuckModel(_spec);
            duck.Duck("speech", 0.0);
            duck.Duck("cutscene", 0.0);

            duck.Release("speech", 2.0);
            Assert.That(duck.LevelAt(4.0), Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(duck.ReasonCount, Is.EqualTo(1));

            duck.Release("cutscene", 4.0);
            Assert.That(duck.LevelAt(4.5), Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(duck.LevelAt(6.5), Is.EqualTo(1f).Within(_tolerance));
        }

        [Test]
        public void ATimedDuckEndsByItselfAndRestoresFromItsEnd()
        {
            var duck = new MusicDuckModel(_spec);
            duck.Duck("speech", 2.0, 0.0);

            Assert.That(duck.LevelAt(1.0), Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(duck.ReasonCount, Is.EqualTo(1));
            Assert.That(duck.LevelAt(2.5), Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(duck.ReasonCount, Is.EqualTo(0), "the timed reason is gone once it ends");
            Assert.That(duck.LevelAt(3.5), Is.EqualTo(0.75f).Within(_tolerance));
        }

        [Test]
        public void OneLongStepAcrossTheEndGivesTheSameLevelAsSmallSteps()
        {
            var duck = new MusicDuckModel(_spec);
            duck.Duck("speech", 2.0, 0.0);

            Assert.That(duck.LevelAt(3.5), Is.EqualTo(0.75f).Within(_tolerance));
        }

        [Test]
        public void SpeechSaidAgainBeforeTheRestoreKeepsTheMusicDown()
        {
            var duck = new MusicDuckModel(_spec);
            duck.Duck("speech", 1.0, 0.0);
            Assert.That(duck.LevelAt(1.2), Is.EqualTo(0.5f).Within(_tolerance));

            duck.Duck("speech", 1.0, 1.2);

            Assert.That(duck.LevelAt(2.7), Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(duck.LevelAt(3.7), Is.EqualTo(0.75f).Within(_tolerance));
        }

        [Test]
        public void AShorterTimedDuckDoesNotCutALongerOne()
        {
            var duck = new MusicDuckModel(_spec);
            duck.Duck("speech", 5.0, 0.0);
            duck.Duck("speech", 1.0, 1.0);

            Assert.That(duck.LevelAt(5.5), Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(duck.LevelAt(6.5), Is.EqualTo(0.75f).Within(_tolerance));
        }

        [Test]
        public void AHeldReasonOutlastsATimedOneOfTheSameKey()
        {
            var duck = new MusicDuckModel(_spec);
            duck.Duck("speech", 1.0, 0.0);
            duck.Duck("speech", 0.0);
            Assert.That(duck.LevelAt(10.0), Is.EqualTo(0.5f).Within(_tolerance));

            duck.Duck("speech", 1.0, 10.0);
            Assert.That(duck.LevelAt(20.0), Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(duck.IsDucking("speech"), Is.True);
        }

        [Test]
        public void TurningBackHalfwayMovesOnFromTheCurrentLevel()
        {
            var duck = new MusicDuckModel(_spec);
            duck.Duck("speech", 0.0);
            Assert.That(duck.LevelAt(0.5), Is.EqualTo(0.75f).Within(_tolerance));

            duck.Release("speech", 0.5);
            Assert.That(duck.LevelAt(1.0), Is.EqualTo(0.5f).Within(_tolerance), "it still goes down during the restore delay");
            Assert.That(duck.LevelAt(1.4), Is.EqualTo(0.6f).Within(_tolerance));

            duck.Duck("speech", 1.4);
            Assert.That(duck.LevelAt(1.6), Is.EqualTo(0.5f).Within(_tolerance));
        }

        [Test]
        public void ZeroSecondsSwitchAtOnce()
        {
            var duck = new MusicDuckModel(new MusicDuckSpec(duckedLevel: 0.2f, duckSeconds: 0f, restoreSeconds: 0f, restoreDelaySeconds: 0f));
            duck.Duck("speech", 0.0);

            Assert.That(duck.LevelAt(0.01), Is.EqualTo(0.2f));
            duck.Release("speech", 1.0);
            Assert.That(duck.LevelAt(1.01), Is.EqualTo(1f));
        }

        [Test]
        public void ATimeThatGoesBackIsTreatedAsNoTimePassed()
        {
            var duck = new MusicDuckModel(_spec);
            duck.Duck("speech", 0.0);
            var level = duck.LevelAt(0.5);

            Assert.That(duck.LevelAt(0.2), Is.EqualTo(level));
            Assert.That(duck.LevelAt(1.0), Is.EqualTo(0.5f).Within(_tolerance));
        }

        [Test]
        public void AnUnknownReasonReleasesNothing()
        {
            var duck = new MusicDuckModel(_spec);
            duck.Duck("speech", 0.0);

            Assert.That(duck.Release("cutscene", 1.0), Is.False);
            Assert.That(duck.LevelAt(5.0), Is.EqualTo(0.5f).Within(_tolerance));
        }

        [Test]
        public void ReasonKeysAreTrimmed()
        {
            var duck = new MusicDuckModel(_spec);
            duck.Duck(" speech ", 0.0);

            Assert.That(duck.IsDucking("speech"), Is.True);
            Assert.That(duck.Release("speech ", 1.0), Is.True);
        }

        [Test]
        public void BadArgumentsAreRejected()
        {
            var duck = new MusicDuckModel(_spec);

            Assert.Throws<ArgumentNullException>(() => new MusicDuckModel(null));
            Assert.Throws<ArgumentException>(() => duck.Duck(" ", 0.0));
            Assert.Throws<ArgumentException>(() => duck.Duck(null, 1.0, 0.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => duck.Duck("speech", -1.0, 0.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => duck.Duck("speech", double.PositiveInfinity, 0.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => duck.LevelAt(double.NaN));
            Assert.That(duck.ReasonCount, Is.EqualTo(0));
        }
    }
}
