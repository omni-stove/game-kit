using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    public sealed class TuningJsonTests
    {
        private const string _source = "tuning.json";

        private static readonly string[] _missingMessage = { "[Brawler] no 'tuning.json' was found; using the built-in defaults" };

        [Test]
        public void EveryItemWrittenIsRead()
        {
            var tuning = TuningJson.Parse(
                "{ \"stepsPerSecond\": 30, \"walkSpeed\": 2, \"depthSpeed\": 1, \"runSpeed\": 5, \"jumpHeight\": 2, \"jumpApexSeconds\": 0.5, "
                + "\"grabRange\": 1.5, \"laneDepth\": 4, \"hitDepth\": 0.25, \"bodyWidth\": 0.5, \"bodyHeight\": 2, \"maxHealth\": 40, "
                + "\"downFrames\": 20, \"getUpFrames\": 10, \"maxStepsPerFrame\": 3 }",
                _source);

            Assert.That(tuning.StepsPerSecond, Is.EqualTo(30));
            Assert.That(tuning.WalkSpeed, Is.EqualTo(2f));
            Assert.That(tuning.DepthSpeed, Is.EqualTo(1f));
            Assert.That(tuning.RunSpeed, Is.EqualTo(5f));
            Assert.That(tuning.JumpHeight, Is.EqualTo(2f));
            Assert.That(tuning.JumpApexSeconds, Is.EqualTo(0.5f));

            // 0.5 秒で 2 の高さまで上がる重力と踏み切りの速さ。
            Assert.That(tuning.Gravity, Is.EqualTo(16f).Within(1e-4f));
            Assert.That(tuning.JumpSpeed, Is.EqualTo(8f).Within(1e-4f));
            Assert.That(tuning.GrabRange, Is.EqualTo(1.5f));
            Assert.That(tuning.LaneDepth, Is.EqualTo(4f));
            Assert.That(tuning.HitDepth, Is.EqualTo(0.25f));
            Assert.That(tuning.BodyWidth, Is.EqualTo(0.5f));
            Assert.That(tuning.BodyHeight, Is.EqualTo(2f));
            Assert.That(tuning.MaxHealth, Is.EqualTo(40));
            Assert.That(tuning.DownFrames, Is.EqualTo(20));
            Assert.That(tuning.GetUpFrames, Is.EqualTo(10));
            Assert.That(tuning.MaxStepsPerFrame, Is.EqualTo(3));
        }

        [Test]
        public void AnItemLeftOutKeepsItsDefault()
        {
            var tuning = TuningJson.Parse("{ \"walkSpeed\": 4 }", _source);

            Assert.That(tuning.WalkSpeed, Is.EqualTo(4f));
            Assert.That(tuning.DepthSpeed, Is.EqualTo(Tuning.DefaultDepthSpeed));
            Assert.That(tuning.GrabRange, Is.EqualTo(Tuning.DefaultGrabRange));
        }

        [Test]
        public void TheStepsLeftOutAreSixtyASecondAndAtMostFiveAFrame()
        {
            var tuning = TuningJson.Parse("{ }", _source);

            Assert.That(tuning.StepsPerSecond, Is.EqualTo(60));
            Assert.That(tuning.MaxStepsPerFrame, Is.EqualTo(5));
            Assert.That(Tuning.DefaultMaxStepsPerFrame, Is.EqualTo(5));
        }

        [Test]
        public void AFrameAsLongAsAStepOfTheTuningTakesOneStep()
        {
            var tuning = Tuning.Default;
            var steps = new FixedStep(tuning.StepsPerSecond, tuning.MaxStepsPerFrame);

            for (var i = 0; i < 120; i++)
            {
                Assert.That(steps.Advance(tuning.StepSeconds), Is.EqualTo(1), "frame " + i);
            }
        }

        [Test]
        public void ShortFramesAddUpToAStepOfTheTuning()
        {
            var tuning = Tuning.Default;
            var steps = new FixedStep(tuning.StepsPerSecond, tuning.MaxStepsPerFrame);

            Assert.That(steps.Advance(tuning.StepSeconds / 2f), Is.Zero);
            Assert.That(steps.Advance(tuning.StepSeconds / 2f), Is.EqualTo(1));
            Assert.That(steps.Advance(tuning.StepSeconds * 2.5f), Is.EqualTo(2));
        }

        [Test]
        public void ALongFrameIsCappedAtTheTuningsMaxStepsPerFrame()
        {
            var tuning = TuningJson.Parse("{ \"maxStepsPerFrame\": 3 }", _source);
            var steps = new FixedStep(tuning.StepsPerSecond, tuning.MaxStepsPerFrame);

            Assert.That(steps.Advance(1.0), Is.EqualTo(3));
            Assert.That(steps.Advance(tuning.StepSeconds), Is.EqualTo(1), "the rest of the long frame is dropped so heavy frames do not pile up");
        }

        [Test]
        public void AValueThatCannotWorkIsRefusedAtItsItem()
        {
            Assert.That(Assert.Throws<TuningJsonException>(() => TuningJson.Parse("{ \"walkSpeed\": 0 }", _source)).Item, Is.EqualTo("walkSpeed"));
            Assert.That(Assert.Throws<TuningJsonException>(() => TuningJson.Parse("{ \"hitDepth\": -1 }", _source)).Item, Is.EqualTo("hitDepth"));
            Assert.That(Assert.Throws<TuningJsonException>(() => TuningJson.Parse("{ \"getUpFrames\": 0 }", _source)).Item, Is.EqualTo("getUpFrames"));
            Assert.That(Assert.Throws<TuningJsonException>(() => TuningJson.Parse("{ \"stepsPerSecond\": 0 }", _source)).Item, Is.EqualTo("stepsPerSecond"));
            Assert.That(Assert.Throws<TuningJsonException>(() => TuningJson.Parse("{ \"maxStepsPerFrame\": 0 }", _source)).Item, Is.EqualTo("maxStepsPerFrame"));
        }

        [Test]
        public void AnUnknownItemIsRefused()
        {
            Assert.That(Assert.Throws<TuningJsonException>(() => TuningJson.Parse("{ \"walkspeed\": 4 }", _source)).Item, Is.EqualTo("walkspeed"));
        }

        [Test]
        public void AMissingFileFallsBackToTheDefaultsAndSaysSo()
        {
            var problems = new List<string>();

            var tuning = TuningJson.Read(null, _source, problems);

            Assert.That(tuning, Is.SameAs(Tuning.Default));
            Assert.That(problems, Is.EqualTo(_missingMessage));
        }

        [Test]
        public void ARefusedFileFallsBackToTheDefaultsAndSaysWhy()
        {
            var problems = new List<string>();

            var tuning = TuningJson.Read("{ \"walkSpeed\": 0 }", _source, problems);

            Assert.That(tuning, Is.SameAs(Tuning.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[Brawler] ").And.Contain("walkSpeed").And.EndWith("; using the built-in defaults"));
        }
    }
}
