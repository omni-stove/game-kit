using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FlipbookClockTests
    {
        private static readonly FlipbookSpec _repeat = new FlipbookSpec("run", 10f, FlipbookWrap.Repeat);
        private static readonly FlipbookSpec _once = new FlipbookSpec("die", 10f, FlipbookWrap.Once);
        private static readonly FlipbookSpec _pingPong = new FlipbookSpec("idle", 10f, FlipbookWrap.PingPong);

        // 10 コマ毎秒・4 コマ。0.45 秒は 4.5 コマ目なので 4 番 (0 から数える) に当たる。
        [Test]
        public void EachWrapTurnsTheSameStepIntoItsOwnFrame()
        {
            Assert.That(FlipbookClock.FrameAt(_repeat, 4, 0.45f), Is.EqualTo(0));
            Assert.That(FlipbookClock.FrameAt(_once, 4, 0.45f), Is.EqualTo(3));
            Assert.That(FlipbookClock.FrameAt(_pingPong, 4, 0.45f), Is.EqualTo(2));
        }

        [TestCase(0f, 0)]
        [TestCase(0.05f, 0)]
        [TestCase(0.1f, 1)]
        [TestCase(0.25f, 2)]
        [TestCase(0.39f, 3)]
        [TestCase(0.4f, 0)]
        [TestCase(0.7f, 3)]
        [TestCase(1.25f, 0)]
        public void RepeatStartsOverAfterTheLastFrame(float seconds, int frame)
        {
            Assert.That(FlipbookClock.FrameAt(_repeat, 4, seconds), Is.EqualTo(frame));
        }

        [TestCase(0f, 0)]
        [TestCase(0.15f, 1)]
        [TestCase(0.3f, 3)]
        [TestCase(0.4f, 3)]
        [TestCase(100f, 3)]
        public void OnceStopsOnTheLastFrame(float seconds, int frame)
        {
            Assert.That(FlipbookClock.FrameAt(_once, 4, seconds), Is.EqualTo(frame));
        }

        // 1 往復は 0,1,2,3,2,1 の 6 コマで、両端のコマを続けて 2 度出さない。
        [TestCase(0f, 0)]
        [TestCase(0.1f, 1)]
        [TestCase(0.2f, 2)]
        [TestCase(0.3f, 3)]
        [TestCase(0.4f, 2)]
        [TestCase(0.5f, 1)]
        [TestCase(0.6f, 0)]
        [TestCase(0.7f, 1)]
        public void PingPongTurnsBackAtEachEnd(float seconds, int frame)
        {
            Assert.That(FlipbookClock.FrameAt(_pingPong, 4, seconds), Is.EqualTo(frame));
        }

        [Test]
        public void ASingleFrameClipAlwaysShowsItsOnlyFrame()
        {
            Assert.That(FlipbookClock.FrameAt(_repeat, 1, 3.3f), Is.EqualTo(0));
            Assert.That(FlipbookClock.FrameAt(_once, 1, 3.3f), Is.EqualTo(0));
            Assert.That(FlipbookClock.FrameAt(_pingPong, 1, 3.3f), Is.EqualTo(0));
        }

        [Test]
        public void TheFramesPerSecondSetsThePace()
        {
            var slow = new FlipbookSpec("walk", 4f);

            Assert.That(FlipbookClock.FrameAt(slow, 4, 0.2f), Is.EqualTo(0));
            Assert.That(FlipbookClock.FrameAt(slow, 4, 0.25f), Is.EqualTo(1));
            Assert.That(FlipbookClock.FrameAt(slow, 4, 0.9f), Is.EqualTo(3));
        }

        [Test]
        public void OnlyAOnceClipIsDoneAfterItsLastFrame()
        {
            Assert.That(FlipbookClock.IsDone(_once, 4, 0.35f), Is.False, "the last frame is still on screen");
            Assert.That(FlipbookClock.IsDone(_once, 4, 0.4f), Is.True);
            Assert.That(FlipbookClock.IsDone(_repeat, 4, 10f), Is.False);
            Assert.That(FlipbookClock.IsDone(_pingPong, 4, 10f), Is.False);
        }

        [Test]
        public void TheCycleIsOneRoundOfFrames()
        {
            Assert.That(FlipbookClock.CycleSeconds(_repeat, 4), Is.EqualTo(0.4d).Within(1e-6));
            Assert.That(FlipbookClock.CycleSeconds(_pingPong, 4), Is.EqualTo(0.6d).Within(1e-6));
            Assert.That(FlipbookClock.CycleSeconds(_pingPong, 1), Is.EqualTo(0.1d).Within(1e-6));
            Assert.That(FlipbookClock.CycleSeconds(_once, 4), Is.EqualTo(double.PositiveInfinity));
        }

        [Test]
        public void BadArgumentsAreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => FlipbookClock.FrameAt(null, 4, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlipbookClock.FrameAt(_repeat, 0, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlipbookClock.FrameAt(_repeat, 4, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlipbookClock.FrameAt(_repeat, 4, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlipbookClock.FrameAt(_repeat, 4, float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlipbookClock.CycleSeconds(_repeat, 0));
        }

        [Test]
        public void TheSpecChecksItsValues()
        {
            var spec = new FlipbookSpec(" run ");

            Assert.That(spec.Id, Is.EqualTo("run"));
            Assert.That(spec.FramesPerSecond, Is.EqualTo(FlipbookSpec.DefaultFramesPerSecond));
            Assert.That(spec.Wrap, Is.EqualTo(FlipbookWrap.Repeat));
            Assert.That(FlipbookSpec.DefaultFramesPerSecond, Is.EqualTo(12f));
            Assert.Throws<ArgumentException>(() => new FlipbookSpec(" "));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FlipbookSpec("run", 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FlipbookSpec("run", float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FlipbookSpec("run", 10f, (FlipbookWrap)9));
        }
    }
}
