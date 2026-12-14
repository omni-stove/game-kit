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
