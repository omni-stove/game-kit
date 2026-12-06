using NUnit.Framework;

namespace Adv.Core.Tests
{
    public sealed class LogTests
    {
        [Test]
        public void EveryLineStartsWithTheAdvTag()
        {
            var lines = new[]
            {
                Log.ContentRejected("broken"),
                Log.InputMissing("Adv/input"),
                Log.InputRejected("input", "broken"),
                Log.StageStarted("ch1", "opening", "novel"),
                Log.StageFinished("opening"),
                Log.ChapterFinished("ch1"),
                Log.CaseFinished(),
                Log.Chose("opening", 1, "option.leave"),
                Log.EvidenceAdded("knife"),
                Log.StageNotShown("search", "investigation"),
                Log.UnknownExpression("detective", "angry"),
                Log.Auto(true),
                Log.Skip(false),
            };

            foreach (var line in lines)
            {
                Assert.That(line, Does.StartWith("[Adv] "));
            }
        }

        [Test]
        public void TheStageChangesAndTheChoiceNameTheirIds()
        {
            Assert.That(Log.StageStarted("ch1", "opening", "novel"), Is.EqualTo("[Adv] chapter 'ch1' stage 'opening' (novel) started"));
            Assert.That(Log.StageFinished("opening"), Is.EqualTo("[Adv] stage 'opening' finished"));
            Assert.That(Log.ChapterFinished("ch1"), Is.EqualTo("[Adv] chapter 'ch1' finished"));
            Assert.That(Log.Chose("opening", 1, "option.leave"), Is.EqualTo("[Adv] stage 'opening' chose option 1 'option.leave'"));
        }
    }
}
