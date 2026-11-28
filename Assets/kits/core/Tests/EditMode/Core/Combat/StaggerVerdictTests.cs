using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StaggerVerdictTests
    {
        [Test]
        public void KeepsTheGivenValues()
        {
            var verdict = new StaggerVerdict(StaggerOutcome.BelowThreshold, StaggerKind.Kneel, 1.5f, 25f, 30f);

            Assert.That(verdict.Outcome, Is.EqualTo(StaggerOutcome.BelowThreshold));
            Assert.That(verdict.Kind, Is.EqualTo(StaggerKind.Kneel), "the kind this hit could have caused is kept");
            Assert.That(verdict.Seconds, Is.EqualTo(1.5f));
            Assert.That(verdict.AccumulatedDamage, Is.EqualTo(25f));
            Assert.That(verdict.Threshold, Is.EqualTo(30f));
        }

        [TestCase(StaggerOutcome.NoReaction, false)]
        [TestCase(StaggerOutcome.BelowThreshold, false)]
        [TestCase(StaggerOutcome.Immune, false)]
        [TestCase(StaggerOutcome.Staggered, true)]
        public void OnlyTheStaggeredOutcomeStaggers(StaggerOutcome outcome, bool expected)
        {
            var verdict = new StaggerVerdict(outcome, StaggerKind.Flinch, 0.5f, 10f, 10f);

            Assert.That(verdict.Staggered, Is.EqualTo(expected));
        }

        [Test]
        public void TheDefaultVerdictIsNoReaction()
        {
            var verdict = default(StaggerVerdict);

            Assert.That(verdict.Outcome, Is.EqualTo(StaggerOutcome.NoReaction));
            Assert.That(verdict.Kind, Is.EqualTo(StaggerKind.None));
            Assert.That(verdict.Staggered, Is.False);
        }

        // 値は Animator の条件とスナップショットの byte にそのまま出るので、並びが変わったら気づけるようにする。
        [TestCase(StaggerKind.None, 0)]
        [TestCase(StaggerKind.Flinch, 1)]
        [TestCase(StaggerKind.Kneel, 2)]
        [TestCase(StaggerKind.Stumble, 3)]
        [TestCase(StaggerKind.Blast, 4)]
        public void StaggerKindKeepsItsValues(StaggerKind kind, int expected)
        {
            Assert.That((int)kind, Is.EqualTo(expected));
        }
    }
}
