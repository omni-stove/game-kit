using System;
using GameKit.Core;
using NUnit.Framework;

namespace Rhythm.Core.Tests
{
    public sealed class LogTests
    {
        private static readonly string[] _fourLaneActions = { "Lane0", "Lane1", "Lane2", "Lane3" };

        [Test]
        public void AJudgmentLineHasTheTierTheOffsetInMillisecondsAndTheCombo()
        {
            var early = new Judgment("n1", 2, NotePart.Head, new JudgeResult(1, JudgeWindows.DefaultGreatId, -0.0625), 4.0, 1500, 7, 30f);
            var late = new Judgment("n2", 0, NotePart.Tail, new JudgeResult(0, JudgeWindows.DefaultPerfectId, 0.0), 6.0, 2500, 8, 32f);
            var miss = new Judgment("n3", 3, NotePart.Head, JudgeResult.Miss(0.125), 8.0, 2500, 0, 27f);

            Assert.That(Log.Judged(early), Is.EqualTo("[Rhythm] great press note 'n1' lane 2 offset -62.5ms combo 7"));
            Assert.That(Log.Judged(late), Is.EqualTo("[Rhythm] perfect release note 'n2' lane 0 offset +0.0ms combo 8"));
            Assert.That(Log.Judged(miss), Is.EqualTo("[Rhythm] miss press note 'n3' lane 3 offset +125.0ms combo 0"));
        }

        [Test]
        public void TheEndLineHasTheOutcomeAndTheTotals()
        {
            Assert.That(Log.Ended(Outcome.Won, 12000, 14, 2), Is.EqualTo("[Rhythm] ended won score 12000 max combo 14 misses 2"));
        }

        [Test]
        public void TheFlowLinesNameTheSongTheChartAndTheOffset()
        {
            Assert.That(Log.Choosing("demo", 0, 3), Is.EqualTo("[Rhythm] choosing song 'demo' (1 of 3)"));
            Assert.That(Log.Calibrating(16, 120.0), Is.EqualTo("[Rhythm] calibrating the latency: press a lane on each of the 16 clicks at 120 bpm"));
            Assert.That(Log.Started("demo", "chart.demo", 62, -12.5), Is.EqualTo("[Rhythm] started song 'demo' chart 'chart.demo' notes 62 latency offset -12.5ms"));
            Assert.That(Log.Started("demo", "chart.demo", 62, 0.0), Does.EndWith("latency offset +0.0ms"));
        }

        [Test]
        public void ThePauseLinesNameTheSongAndWhereItStoppedAndResumed()
        {
            Assert.That(Log.Paused("demo", 12.3456), Is.EqualTo("[Rhythm] paused song 'demo' at 12.346s"));
            Assert.That(Log.Resumed("demo", 12.3456, 10.3456), Is.EqualTo("[Rhythm] resumed song 'demo' paused at 12.346s from 10.346s"));
            Assert.That(Log.HostNotPrepared(" ", "bad"), Does.StartWith(Log.Tag + " the settings key prefix ' ' was refused (bad)"));
        }

        [Test]
        public void TheChartLinesSayWhereToPutTheChart()
        {
            Assert.That(
                Log.ChartMissing("demo", "chart.demo", "Rhythm/Charts/chart.demo"),
                Is.EqualTo("[Rhythm] the song 'demo' has no chart 'chart.demo'; set it in the bootstrap's Charts or put it at Resources/Rhythm/Charts/chart.demo.json; it cannot be played"));
            Assert.That(
                Log.CalibrationUnplayable(1000, 40.5, "too long"),
                Is.EqualTo("[Rhythm] the latency calibration cannot be made with 1000 beats at 40.5 bpm (too long)"));
            Assert.That(
                Log.ChartUnplayable("demo", "chart.demo", "too many lanes"),
                Is.EqualTo("[Rhythm] the song 'demo' cannot be played with the chart 'chart.demo' (too many lanes)"));
        }

        [Test]
        public void LaneActionsAreNamedFromZero()
        {
            Assert.That(InputActions.Lane(0), Is.EqualTo("Lane0"));
            Assert.That(InputActions.Lanes(4), Is.EqualTo(_fourLaneActions));
            Assert.Throws<ArgumentOutOfRangeException>(() => InputActions.Lane(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => InputActions.Lanes(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => InputActions.Lanes(Chart.MaxLanes + 1));
        }
    }
}
