using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FrameClockTests
    {
        private const int _jump = 1;
        private const int _attack = 2;

        [Test]
        public void AFrameAsLongAsOneStepRunsOneStepWithTheInput()
        {
            var run = new Run(60, 5);

            Assert.That(run.Clock.Advance(new Pad(7, 0), 0, 1.0 / 60.0), Is.EqualTo(1));
            Assert.That(run.Steps, Has.Count.EqualTo(1));
            Assert.That(run.Steps[0].Hold, Is.EqualTo(7));
            Assert.That(run.Steps[0].Presses, Is.Zero);
        }

        [Test]
        public void ShortFramesAddUpToAStep()
        {
            var run = new Run(60, 5);

            Assert.That(run.Clock.Advance(Pad.None, 0, 1.0 / 120.0), Is.Zero);
            Assert.That(run.Clock.Advance(Pad.None, 0, 1.0 / 120.0), Is.EqualTo(1));
            Assert.That(run.Steps, Has.Count.EqualTo(1));
        }

        [Test]
        public void APressInAFrameWithNoStepIsKeptForTheNextStep()
        {
            var run = new Run(60, 5);

            Assert.That(run.Clock.Advance(Pad.None, _jump, 0.005), Is.Zero);
            Assert.That(run.Steps, Is.Empty);
            Assert.That(run.Clock.Advance(Pad.None, 0, 0.015), Is.EqualTo(1));
            Assert.That(run.Steps[0].Presses, Is.EqualTo(_jump));
        }

        [Test]
        public void PressesFromSeveralFramesWithNoStepAreAllKept()
        {
            var run = new Run(60, 5);

            run.Clock.Advance(Pad.None, _jump, 0.004);
            run.Clock.Advance(Pad.None, _attack, 0.004);
            run.Clock.Advance(Pad.None, 0, 0.01);

            Assert.That(run.Steps, Has.Count.EqualTo(1));
            Assert.That(run.Steps[0].Presses, Is.EqualTo(_jump | _attack));
        }

        [Test]
        public void APressIsUsedOnlyByTheFirstStepOfAFrame()
        {
            var run = new Run(60, 5);

            Assert.That(run.Clock.Advance(new Pad(3, 0), _attack, 3.0 / 60.0), Is.EqualTo(3));
            Assert.That(run.Steps[0].Presses, Is.EqualTo(_attack));
            Assert.That(run.Steps[1].Presses, Is.Zero, "a second step in the same frame does not attack again");
            Assert.That(run.Steps[2].Presses, Is.Zero);
            Assert.That(run.Steps[2].Hold, Is.EqualTo(3), "what is held is passed to every step");
        }

        [Test]
        public void ALongFrameIsCutAtTheMaxSteps()
        {
            var run = new Run(50, 4);

            Assert.That(run.Clock.StepSeconds, Is.EqualTo(0.02));
            Assert.That(run.Clock.Advance(Pad.None, 0, 1.0), Is.EqualTo(4));
            Assert.That(run.Clock.Advance(Pad.None, 0, 0.02), Is.EqualTo(1), "the cut time is not caught up later");
        }

        [Test]
        public void NoStepRunsOnceTheGameCannotStep()
        {
            var run = new Run(60, 5);
            run.StopAfter = 2;

            Assert.That(run.Clock.Advance(Pad.None, 0, 4.0 / 60.0), Is.EqualTo(2));
            Assert.That(run.Steps, Has.Count.EqualTo(2));
        }

        [Test]
        public void APressInAFrameThatCannotStepIsKeptUntilItCan()
        {
            var run = new Run(60, 5);
            run.StopAfter = 0;

            Assert.That(run.Clock.Advance(Pad.None, _jump, 1.0 / 60.0), Is.Zero);

            run.StopAfter = int.MaxValue;

            Assert.That(run.Clock.Advance(Pad.None, 0, 1.0 / 60.0), Is.EqualTo(1));
            Assert.That(run.Steps[0].Presses, Is.EqualTo(_jump));
        }

        [Test]
        public void ResetDropsTheCarriedTimeAndPresses()
        {
            var run = new Run(60, 5);
            run.Clock.Advance(Pad.None, _jump, 1.0 / 120.0);

            run.Clock.Reset();

            Assert.That(run.Clock.Advance(Pad.None, 0, 1.0 / 120.0), Is.Zero);
            Assert.That(run.Clock.Advance(Pad.None, 0, 1.0 / 120.0), Is.EqualTo(1));
            Assert.That(run.Steps[0].Presses, Is.Zero);
        }

        [TestCase(20)]
        [TestCase(30)]
        [TestCase(144)]
        public void TheSameSecondsRunTheSameStepsAndPressesAtAnyFrameRate(int framesPerSecond)
        {
            var run = new Run(60, 6);
            var frame = 1.0 / framesPerSecond;
            var frames = framesPerSecond * 2;
            var total = 0;
            for (var i = 1; i <= frames; i++)
            {
                // 60 分の偶数秒の 0.01 秒後に押すのは、どのフレームレートでも押下が同じ刻みに入るようにするため。
                var pressed = (i - 1) * frame < 0.51 && 0.51 <= i * frame;
                total += run.Clock.Advance(Pad.None, pressed ? _jump : 0, frame);
            }

            Assert.That(total, Is.EqualTo(120));
            Assert.That(run.Steps.FindIndex(step => step.Presses == _jump), Is.EqualTo(30), "the step from 0.5 to 0.5167 seconds");
            Assert.That(run.Steps.FindAll(step => step.Presses != 0), Has.Count.EqualTo(1));
        }

        [Test]
        public void TheStepsAndMaxStepsAreChecked()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FrameClock<Pad>(0, 5, Pad.With, () => true, _ => { }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FrameClock<Pad>(60, 0, Pad.With, () => true, _ => { }));
        }

        [Test]
        public void EveryCallbackIsRequired()
        {
            Assert.Throws<ArgumentNullException>(() => new FrameClock<Pad>(60, 5, null, () => true, _ => { }));
            Assert.Throws<ArgumentNullException>(() => new FrameClock<Pad>(60, 5, Pad.With, null, _ => { }));
            Assert.Throws<ArgumentNullException>(() => new FrameClock<Pad>(60, 5, Pad.With, () => true, null));
        }

        [Test]
        public void ANegativeOrNaNFrameIsRejectedWithoutAStep()
        {
            var run = new Run(60, 5);

            Assert.Throws<ArgumentOutOfRangeException>(() => run.Clock.Advance(Pad.None, 0, -1.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => run.Clock.Advance(Pad.None, 0, double.NaN));
            Assert.That(run.Steps, Is.Empty);
        }

        private readonly struct Pad
        {
            public Pad(int hold, int presses)
            {
                Hold = hold;
                Presses = presses;
            }

            public static Pad None => default;

            public int Hold { get; }

            public int Presses { get; }

            public static Pad With(Pad pad, int presses)
            {
                return new Pad(pad.Hold, presses);
            }
        }

        private sealed class Run
        {
            public Run(int stepsPerSecond, int maxStepsPerFrame)
            {
                Clock = new FrameClock<Pad>(stepsPerSecond, maxStepsPerFrame, Pad.With, () => Steps.Count < StopAfter, Steps.Add);
            }

            public FrameClock<Pad> Clock { get; }

            public List<Pad> Steps { get; } = new List<Pad>();

            public int StopAfter { get; set; } = int.MaxValue;
        }
    }
}
