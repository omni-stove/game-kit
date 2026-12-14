using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Rhythm.Core.Tests
{
    // 譜面は 60 BPM・ずれ 0 にし、拍と秒を同じ数にして判定の幅を拍で書けるようにする。
    public sealed class GameTests
    {
        private const string _perfect = JudgeWindows.DefaultPerfectId;
        private const string _great = JudgeWindows.DefaultGreatId;

        [Test]
        public void AllPerfectScoresTheMaximum()
        {
            var game = new Game(new Spec(startGauge: 65f), ChartOf(
                Tap("a", 0, 1.0),
                Tap("b", 1, 2.0),
                Hold("c", 2, 3.0, 2.0),
                Tap("d", 3, 6.0)));

            Assert.That(game.Press(0, 1.0), Is.True);
            Assert.That(game.Press(1, 2.0), Is.True);
            Assert.That(game.Press(2, 3.0), Is.True);
            Assert.That(game.IsHolding(2), Is.True);
            game.Advance(5.0);
            Assert.That(game.IsHolding(2), Is.False, "holding through the end judges the release");
            Assert.That(game.Press(3, 6.0), Is.True);

            Assert.That(game.JudgmentCount, Is.EqualTo(5), "a hold counts its press and its release");
            Assert.That(game.MaxScore, Is.EqualTo(5 * Spec.DefaultPerfectScore));
            Assert.That(game.Score, Is.EqualTo(game.MaxScore));
            Assert.That(game.Combo, Is.EqualTo(5));
            Assert.That(game.MaxCombo, Is.EqualTo(5));
            Assert.That(game.CountOf(_perfect), Is.EqualTo(5));
            Assert.That(game.CountOf(_great), Is.Zero);
            Assert.That(game.Misses, Is.Zero);
            Assert.That(game.Gauge, Is.EqualTo(65f + (5 * Spec.DefaultPerfectGauge)));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won), "every note is judged, so the play is over");
        }

        [Test]
        public void MissingOneNoteBreaksTheCombo()
        {
            var game = new Game(Spec.Default, ChartOf(Tap("a", 0, 1.0), Tap("b", 0, 2.0), Tap("c", 0, 3.0), Tap("d", 0, 4.0)));

            game.Press(0, 1.0);
            game.Press(0, 2.0);
            game.Press(0, 4.0);

            Assert.That(game.Judgments, Has.Count.EqualTo(4));
            var missed = game.Judgments[2];
            Assert.That(missed.NoteId, Is.EqualTo("c"));
            Assert.That(missed.IsMiss, Is.True);
            Assert.That(missed.Combo, Is.Zero);
            Assert.That(game.Judgments[1].Combo, Is.EqualTo(2));
            Assert.That(game.Judgments[3].NoteId, Is.EqualTo("d"));
            Assert.That(game.Judgments[3].IsMiss, Is.False, "the late press still hits the next note");
            Assert.That(game.Combo, Is.EqualTo(1));
            Assert.That(game.MaxCombo, Is.EqualTo(2));
            Assert.That(game.Misses, Is.EqualTo(1));
            Assert.That(game.Score, Is.EqualTo(3 * Spec.DefaultPerfectScore));
            Assert.That(game.Score, Is.LessThan(game.MaxScore));
        }

        [Test]
        public void ReleasingAHoldEarlyIsAMiss()
        {
            var game = new Game(Spec.Default, ChartOf(Hold("h", 0, 1.0, 2.0)));

            game.Press(0, 1.0);
            Assert.That(game.Release(0, 2.5), Is.True);

            Assert.That(game.Judgments, Has.Count.EqualTo(2));
            Assert.That(game.Judgments[0].Part, Is.EqualTo(NotePart.Head));
            Assert.That(game.Judgments[0].Result.TierId, Is.EqualTo(_perfect));
            Assert.That(game.Judgments[1].Part, Is.EqualTo(NotePart.Tail));
            Assert.That(game.Judgments[1].IsMiss, Is.True);
            Assert.That(game.Judgments[1].Result.OffsetSeconds, Is.EqualTo(-0.5).Within(1e-9));
            Assert.That(game.Combo, Is.Zero);
            Assert.That(game.Misses, Is.EqualTo(1));
            Assert.That(game.IsHolding(0), Is.False);
        }

        [Test]
        public void ReleasingAHoldWithinTheReleaseWindowKeepsThePressTier()
        {
            var game = new Game(Spec.Default, ChartOf(Hold("h", 0, 1.0, 2.0)));

            game.Press(0, 1.06);
            game.Release(0, 2.9);

            var tail = game.Judgments[1];
            Assert.That(tail.Part, Is.EqualTo(NotePart.Tail));
            Assert.That(tail.Result.TierId, Is.EqualTo(_great), "the release takes the tier of the press");
            Assert.That(tail.Result.IsEarly, Is.True);
            Assert.That(game.CountOf(_great), Is.EqualTo(2));
            Assert.That(game.Combo, Is.EqualTo(2));
        }

        [Test]
        public void AReleaseWindowFromTheTuningIsUsed()
        {
            var game = new Game(new Spec(releaseWindowMs: 0.0), ChartOf(Hold("h", 0, 1.0, 2.0)));

            game.Press(0, 1.0);
            game.Release(0, 2.9);

            Assert.That(game.Judgments[1].IsMiss, Is.True);
        }

        [Test]
        public void AnUnpressedHoldMissesItsPressAndItsRelease()
        {
            var game = new Game(Spec.Default, ChartOf(Hold("h", 0, 1.0, 2.0)));

            game.Advance(2.0);

            Assert.That(game.Judgments, Has.Count.EqualTo(2));
            Assert.That(game.Judgments[0].Part, Is.EqualTo(NotePart.Head));
            Assert.That(game.Judgments[1].Part, Is.EqualTo(NotePart.Tail));
            Assert.That(game.Misses, Is.EqualTo(2));
            Assert.That(game.IsOver, Is.True);
        }

        [Test]
        public void ANoteIsMissedOnlyAfterTheWidestTierHasPassed()
        {
            var game = new Game(Spec.Default, ChartOf(Tap("a", 0, 1.0)));
            var judged = new List<Judgment>();
            game.Judged += judged.Add;

            game.Advance(1.1);
            Assert.That(judged, Is.Empty, "a good press is still possible");

            game.Advance(1.2);
            Assert.That(judged, Has.Count.EqualTo(1));
            Assert.That(judged[0].IsMiss, Is.True);
            Assert.That(judged[0].Result.IsLate, Is.True);
            Assert.That(judged[0].Beat, Is.EqualTo(1.2));
            Assert.That(game.Press(0, 1.2), Is.False, "a missed note can no longer be pressed");
        }

        [Test]
        public void APressTooEarlyDoesNothing()
        {
            var game = new Game(Spec.Default, ChartOf(Tap("a", 0, 1.0)));

            Assert.That(game.Press(0, 0.5), Is.False);
            Assert.That(game.Judgments, Is.Empty);
            Assert.That(game.Press(0, 0.98), Is.True);
            Assert.That(game.Judgments[0].Result.TierId, Is.EqualTo(_perfect));
            Assert.That(game.Judgments[0].Result.IsEarly, Is.True);
        }

        [Test]
        public void APressOnALaneWithoutNotesDoesNothing()
        {
            var game = new Game(Spec.Default, ChartOf(Tap("a", 0, 1.0)));

            Assert.That(game.Press(3, 1.0), Is.False);
            Assert.That(game.Judgments, Is.Empty);
            Assert.That(game.Release(3, 1.0), Is.False, "nothing is held");
        }

        [Test]
        public void TheTierOfAPressSetsItsScoreAndGauge()
        {
            var spec = new Spec(judges: new[]
            {
                new TierSpec("sharp", 40.0, 300, 3f),
                new TierSpec("loose", 100.0, 100, -1f),
            });
            var game = new Game(spec, ChartOf(Tap("a", 0, 1.0), Tap("b", 1, 2.0)));

            game.Press(0, 1.0);
            game.Press(1, 2.07);

            Assert.That(game.Score, Is.EqualTo(400));
            Assert.That(game.CountOf("sharp"), Is.EqualTo(1));
            Assert.That(game.CountOf("loose"), Is.EqualTo(1));
            Assert.That(game.CountOf("unknown"), Is.Zero);
            Assert.That(game.Gauge, Is.EqualTo(Spec.DefaultStartGauge + 3f - 1f));
            Assert.That(game.MaxScore, Is.EqualTo(600));
        }

        [TestCase(20f, Outcome.Lost)]
        [TestCase(68f, Outcome.Won)]
        public void TheGaugeAtTheEndDecidesTheOutcome(float startGauge, Outcome expected)
        {
            var game = new Game(new Spec(startGauge: startGauge), ChartOf(Tap("a", 0, 1.0)));
            var ended = new List<Outcome>();
            game.Ended += ended.Add;

            game.Press(0, 1.0);

            Assert.That(game.Gauge, Is.EqualTo(startGauge + Spec.DefaultPerfectGauge));
            Assert.That(game.Outcome, Is.EqualTo(expected));
            Assert.That(ended, Is.EqualTo(new[] { expected }));
        }

        [Test]
        public void AllPerfectStillLosesWhenTheGaugeEndsBelowTheClearValue()
        {
            var game = new Game(Spec.Default, ChartOf(Tap("a", 0, 1.0), Tap("b", 0, 2.0)));

            game.Press(0, 1.0);
            game.Press(0, 2.0);

            Assert.That(game.Score, Is.EqualTo(game.MaxScore));
            Assert.That(game.Gauge, Is.LessThan(Spec.DefaultClearGauge));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
        }

        [Test]
        public void TheGaugeStaysBetweenZeroAndItsMaximum()
        {
            var spec = new Spec(missGauge: -30f, gaugeMax: 10f, startGauge: 9f, clearGauge: 5f);
            var game = new Game(spec, ChartOf(Tap("a", 0, 1.0), Tap("b", 0, 2.0)));

            game.Press(0, 1.0);
            Assert.That(game.Gauge, Is.EqualTo(10f));

            game.Advance(3.0);
            Assert.That(game.Gauge, Is.Zero);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
        }

        [Test]
        public void FinishingTheSongMissesWhatIsLeftAndReleasesWhatIsHeld()
        {
            var game = new Game(new Spec(startGauge: 100f), ChartOf(Tap("a", 0, 1.0), Hold("h", 1, 2.0, 4.0), Tap("z", 0, 8.0)));
            var ended = 0;
            game.Ended += _ => ended++;

            game.Press(0, 1.0);
            game.Press(1, 2.0);
            game.Finish(3.0);

            Assert.That(game.IsOver, Is.True);
            Assert.That(ended, Is.EqualTo(1));
            Assert.That(game.Judgments, Has.Count.EqualTo(game.JudgmentCount));
            Assert.That(game.Judgments[2].Part, Is.EqualTo(NotePart.Tail));
            Assert.That(game.Judgments[2].IsMiss, Is.True, "the hold was let go 3 beats before its end");
            Assert.That(game.Judgments[3].NoteId, Is.EqualTo("z"));
            Assert.That(game.Judgments[3].IsMiss, Is.True);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won), "the gauge is still above the clear value");
        }

        [Test]
        public void NothingChangesAfterThePlayIsOver()
        {
            var game = new Game(Spec.Default, ChartOf(Tap("a", 0, 1.0)));
            game.Press(0, 1.0);
            var score = game.Score;

            game.Finish(9.0);
            game.Advance(10.0);

            Assert.That(game.Press(0, 10.0), Is.False);
            Assert.That(game.Score, Is.EqualTo(score));
            Assert.That(game.Judgments, Has.Count.EqualTo(1));
        }

        [Test]
        public void AJudgmentCarriesTheStateAfterIt()
        {
            var game = new Game(Spec.Default, ChartOf(Tap("a", 2, 1.0), Tap("b", 2, 2.0)));

            game.Press(2, 1.0);

            var judgment = game.Judgments[0];
            Assert.That(judgment.NoteId, Is.EqualTo("a"));
            Assert.That(judgment.Lane, Is.EqualTo(2));
            Assert.That(judgment.Part, Is.EqualTo(NotePart.Head));
            Assert.That(judgment.Beat, Is.EqualTo(1.0));
            Assert.That(judgment.Score, Is.EqualTo(Spec.DefaultPerfectScore));
            Assert.That(judgment.Combo, Is.EqualTo(1));
            Assert.That(judgment.Gauge, Is.EqualTo(Spec.DefaultStartGauge + Spec.DefaultPerfectGauge));
        }

        [Test]
        public void TheTempoOfTheChartTurnsBeatsIntoSeconds()
        {
            // 120 BPM では 1 拍が 0.5 秒なので、0.1 拍の遅れは 0.05 秒で great に入る。
            var chart = new Chart(TempoMap.Constant(120.0), 4, new[] { Tap("a", 0, 4.0) });
            var game = new Game(Spec.Default, chart);

            game.Press(0, 4.1);

            Assert.That(game.Judgments[0].Result.TierId, Is.EqualTo(_great));
            Assert.That(game.Judgments[0].Result.OffsetSeconds, Is.EqualTo(0.05).Within(1e-9));
        }

        [Test]
        public void AChartWithMoreLanesThanTheTuningIsRefused()
        {
            var chart = new Chart(TempoMap.Constant(60.0), 6, new[] { Tap("a", 5, 1.0) });

            var e = Assert.Throws<ArgumentException>(() => _ = new Game(Spec.Default, chart));

            Assert.That(e.ParamName, Is.EqualTo("chart"));
        }

        [Test]
        public void AChartWithProblemsIsRefused()
        {
            var chart = ChartOf(Tap("a", 0, 1.0), Tap("b", 0, 1.0));

            var e = Assert.Throws<ArgumentException>(() => _ = new Game(Spec.Default, chart));

            Assert.That(e.ParamName, Is.EqualTo("chart"));
            Assert.That(e.Message, Does.Contain("notes[1].beat"));
        }

        [Test]
        public void ALaneOutsideTheTuningIsRefused()
        {
            var game = new Game(Spec.Default, ChartOf(Tap("a", 0, 1.0)));

            Assert.Throws<ArgumentOutOfRangeException>(() => game.Press(4, 1.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.Release(-1, 1.0));
        }

        [Test]
        public void AnEmptyChartEndsOnTheFirstAdvance()
        {
            var game = new Game(Spec.Default, ChartOf());

            game.Advance(0.0);

            Assert.That(game.MaxScore, Is.Zero);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
        }

        private static Chart ChartOf(params ChartNote[] notes)
        {
            return new Chart(TempoMap.Constant(60.0), Spec.DefaultLaneCount, notes);
        }

        private static ChartNote Tap(string id, int lane, double beat)
        {
            return new ChartNote(id, lane, beat);
        }

        private static ChartNote Hold(string id, int lane, double beat, double holdBeats)
        {
            return new ChartNote(id, lane, beat, holdBeats);
        }
    }
}
