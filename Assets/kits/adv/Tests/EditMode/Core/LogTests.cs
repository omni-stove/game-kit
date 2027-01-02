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
                Log.Examined("search", "cellar", "shelf"),
                Log.Moved("search", "hall"),
                Log.Asked("search", "witness", "alibi"),
                Log.Shook("trial", "home"),
                Log.Presented("trial", "knife", "time", true, 2, 2),
                Log.Deduced("trial", "culprit", false, 0, 2),
                Log.GameOver("trial"),
                Log.Retried("trial"),
                Log.HostRejected("bad prefix"),
                Log.SettingsOpened(),
                Log.SettingsNotOpened(),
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

        [Test]
        public void TheExaminedSpotAndThePresentedVerdictNameTheirIds()
        {
            Assert.That(Log.Examined("search", "cellar", "shelf"), Is.EqualTo("[Adv] stage 'search' examined 'shelf' in 'cellar'"));
            Assert.That(Log.Presented("trial", "knife", "time", true, 2, 3), Is.EqualTo("[Adv] stage 'trial' presented 'knife' at 'time': correct (gauge 2/3)"));
            Assert.That(Log.Presented("trial", "letter", "home", false, 1, 3), Is.EqualTo("[Adv] stage 'trial' presented 'letter' at 'home': wrong (gauge 1/3)"));
            Assert.That(Log.Deduced("trial", "culprit", false, 0, 3), Is.EqualTo("[Adv] stage 'trial' deduced 'culprit': wrong (gauge 0/3)"));
            Assert.That(Log.GameOver("trial"), Is.EqualTo("[Adv] stage 'trial' game over"));
        }
    }
}
