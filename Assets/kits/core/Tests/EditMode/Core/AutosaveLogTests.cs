using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class AutosaveLogTests
    {
        private static readonly AutosaveSpec _spec = new AutosaveSpec(100f, 30f, new[] { "combat", "cutscene" });

        [Test]
        public void TheRuleShowsTheTunedValues()
        {
            Assert.That(AutosaveLog.Rule(_spec), Is.EqualTo("[Save] autosave rule interval=100s minGap=30s holds=combat,cutscene"));
            Assert.That(AutosaveLog.Rule(new AutosaveSpec(0f, 12.5f)), Is.EqualTo("[Save] autosave rule interval=off minGap=12.5s holds=-"));
        }

        [Test]
        public void EachVerdictBecomesASaveLine()
        {
            var timer = new AutosaveTimer(_spec);

            var notDue = timer.Tick(12.25f);
            timer.Hold("combat");
            var held = timer.Tick(87.75f);
            timer.Release("combat");
            var saved = timer.Tick(2.5f);
            timer.Request();
            var tooSoon = timer.Tick(5f);

            Assert.That(AutosaveLog.Decision(notDue, _spec), Is.EqualTo("[Save] autosave not due since=12.25s"));
            Assert.That(AutosaveLog.Decision(held, _spec), Is.EqualTo("[Save] autosave held by=combat since=100s requested=no"));
            Assert.That(AutosaveLog.Decision(saved, _spec), Is.EqualTo("[Save] autosave save since=102.5s requested=no"));
            Assert.That(AutosaveLog.Decision(tooSoon, _spec), Is.EqualTo("[Save] autosave too soon since=5s minGap=30s requested=yes"));
        }

        [Test]
        public void ANullSpecIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => AutosaveLog.Rule(null));
            Assert.Throws<ArgumentNullException>(() => AutosaveLog.Decision(default, null));
        }
    }
}
