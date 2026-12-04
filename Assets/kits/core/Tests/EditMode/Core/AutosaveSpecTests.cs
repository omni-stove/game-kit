using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class AutosaveSpecTests
    {
        private static readonly string[] _trimmedReasons = { "combat", "cutscene" };

        [Test]
        public void TheDefaultsSaveEveryFiveMinutesAtMostOncePerMinuteWithNoReasons()
        {
            var spec = AutosaveSpec.Default;

            Assert.That(spec.IntervalSeconds, Is.EqualTo(300f));
            Assert.That(spec.MinGapSeconds, Is.EqualTo(60f));
            Assert.That(spec.BlockingReasons, Is.Empty);
            Assert.That(spec.SavesOnInterval, Is.True);
        }

        [Test]
        public void ReasonsAreTrimmedAndDeduplicatedInOrder()
        {
            var spec = new AutosaveSpec(blockingReasons: new[] { " combat", "cutscene ", "combat" });

            Assert.That(spec.BlockingReasons, Is.EqualTo(_trimmedReasons));
            Assert.That(spec.Blocks("combat"), Is.True);
            Assert.That(spec.Blocks(" cutscene "), Is.True);
            Assert.That(spec.Blocks("Combat"), Is.False);
            Assert.That(spec.Blocks("falling"), Is.False);
            Assert.That(spec.Blocks(null), Is.False);
        }

        [Test]
        public void AZeroIntervalTurnsTheTimedSaveOff()
        {
            var spec = new AutosaveSpec(0f, 0f);

            Assert.That(spec.SavesOnInterval, Is.False);
        }

        [Test]
        public void BadValuesAreRefusedWithTheirName()
        {
            var negativeInterval = Assert.Throws<ArgumentOutOfRangeException>(() => new AutosaveSpec(-1f));
            var nanGap = Assert.Throws<ArgumentOutOfRangeException>(() => new AutosaveSpec(minGapSeconds: float.NaN));
            var infiniteInterval = Assert.Throws<ArgumentOutOfRangeException>(() => new AutosaveSpec(float.PositiveInfinity));
            var emptyReason = Assert.Throws<ArgumentException>(() => new AutosaveSpec(blockingReasons: new[] { "combat", " " }));

            Assert.That(negativeInterval.ParamName, Is.EqualTo("intervalSeconds"));
            Assert.That(nanGap.ParamName, Is.EqualTo("minGapSeconds"));
            Assert.That(infiniteInterval.ParamName, Is.EqualTo("intervalSeconds"));
            Assert.That(emptyReason.ParamName, Is.EqualTo("blockingReasons"));
        }
    }
}
