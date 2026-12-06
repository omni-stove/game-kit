using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class LevelCurveSpecTests
    {
        private static readonly int[] _table = { 100, 200, 300 };
        private static readonly int[] _shortTable = { 100, 200 };
        private static readonly int[] _zeroStep = { 100, 0, 300 };
        private static readonly float[] _everyLevel = { 2f };
        private static readonly float[] _twoGains = { 1f, 2f };
        private static readonly float[] _perLevel = { 5f, 6f, 7f };
        private static readonly float[] _infiniteGain = { float.PositiveInfinity };
        private static readonly float[] _noGains = Array.Empty<float>();

        [Test]
        public void TheFormulaGivesTheExperiencePerLevel()
        {
            var curve = LevelCurveSpec.Default;

            Assert.That(curve.UsesTable, Is.False);
            Assert.That(curve.ExperienceTable, Is.Null);
            Assert.That(curve.TotalExperienceFor(1), Is.EqualTo(0L));
            Assert.That(curve.TotalExperienceFor(2), Is.EqualTo(10L));
            Assert.That(curve.TotalExperienceFor(3), Is.EqualTo(50L));
            Assert.That(curve.TotalExperienceFor(4), Is.EqualTo(140L));
            Assert.That(curve.ExperienceToNext(3), Is.EqualTo(90L));
            Assert.That(curve.ExperienceToNext(curve.MaxLevel), Is.EqualTo(0L));
        }

        [Test]
        public void TheBaseAndExponentShapeTheFormula()
        {
            var curve = new LevelCurveSpec(maxLevel: 10, baseExperience: 100f, exponent: 1.5f);

            // 100、100 × 2^1.5 = 282.8 → 283、100 × 3^1.5 = 519.6 → 520
            Assert.That(curve.ExperienceToNext(1), Is.EqualTo(100L));
            Assert.That(curve.ExperienceToNext(2), Is.EqualTo(283L));
            Assert.That(curve.ExperienceToNext(3), Is.EqualTo(520L));
            Assert.That(curve.TotalExperienceFor(4), Is.EqualTo(903L));
        }

        [Test]
        public void EveryStepOfTheFormulaNeedsAtLeastOne()
        {
            var curve = new LevelCurveSpec(maxLevel: 3, baseExperience: 0.1f, exponent: 0f);

            Assert.That(curve.TotalExperienceFor(3), Is.EqualTo(2L));
        }

        [Test]
        public void TheTableGivesTheExperiencePerLevel()
        {
            var curve = new LevelCurveSpec(maxLevel: 4, experienceTable: _table);

            Assert.That(curve.UsesTable, Is.True);
            Assert.That(curve.ExperienceTable, Is.EqualTo(_table));
            Assert.That(curve.TotalExperienceFor(4), Is.EqualTo(600L));
            Assert.That(curve.LevelFor(0), Is.EqualTo(1));
            Assert.That(curve.LevelFor(299), Is.EqualTo(2));
            Assert.That(curve.LevelFor(300), Is.EqualTo(3));
            Assert.That(curve.LevelFor(long.MaxValue), Is.EqualTo(4));
        }

        [Test]
        public void GrowthIsSummedBetweenLevels()
        {
            var curve = new LevelCurveSpec(
                maxLevel: 4,
                experienceTable: _table,
                growth: new[] { new LevelGrowthSpec("hp", _perLevel), new LevelGrowthSpec("attack", _everyLevel) });

            Assert.That(curve.GrowthBetween("hp", 1, 3), Is.EqualTo(11f));
            Assert.That(curve.GrowthBetween("hp", 3, 4), Is.EqualTo(7f));
            Assert.That(curve.GrowthBetween("attack", 1, 4), Is.EqualTo(6f));
            Assert.That(curve.GrowthBetween("mp", 1, 4), Is.EqualTo(0f));
            Assert.That(curve.GrowthBetween("hp", 2, 2), Is.EqualTo(0f));
            Assert.That(curve.FindGrowth("hp").GainOnReaching(1), Is.EqualTo(0f));
        }

        [Test]
        public void ALevelOutsideTheCurveIsRefused()
        {
            var curve = LevelCurveSpec.Default;

            Assert.Throws<ArgumentOutOfRangeException>(() => curve.TotalExperienceFor(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => curve.TotalExperienceFor(curve.MaxLevel + 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => curve.LevelFor(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => curve.GrowthBetween("hp", 3, 2));
        }

        [Test]
        public void BadCurvesAreRefused()
        {
            Assert.That(Refuse(() => new LevelCurveSpec(maxLevel: 0)), Is.EqualTo("maxLevel"));
            Assert.That(Refuse(() => new LevelCurveSpec(baseExperience: 0f)), Is.EqualTo("baseExperience"));
            Assert.That(Refuse(() => new LevelCurveSpec(exponent: -1f)), Is.EqualTo("exponent"));
            Assert.That(Refuse(() => new LevelCurveSpec(exponent: float.NaN)), Is.EqualTo("exponent"));
            Assert.That(Refuse(() => new LevelCurveSpec(baseExperience: 1e30f)), Is.EqualTo("exponent"));
            Assert.That(Refuse(() => new LevelCurveSpec(maxLevel: 4, experienceTable: _shortTable)), Is.EqualTo("experienceTable"));
            Assert.That(Refuse(() => new LevelCurveSpec(maxLevel: 4, experienceTable: _zeroStep)), Is.EqualTo("experienceTable"));
            Assert.That(
                Refuse(() => new LevelCurveSpec(maxLevel: 4, growth: new[] { new LevelGrowthSpec("hp", _twoGains) })),
                Is.EqualTo("growth"));
            Assert.That(
                Refuse(() => new LevelCurveSpec(growth: new[] { new LevelGrowthSpec("hp", _everyLevel), new LevelGrowthSpec(" hp ", _everyLevel) })),
                Is.EqualTo("growth"));
            Assert.That(Refuse(() => new LevelGrowthSpec("hp", _noGains)), Is.EqualTo("gains"));
            Assert.That(Refuse(() => new LevelGrowthSpec("hp", _infiniteGain)), Is.EqualTo("gains"));
            Assert.That(Refuse(() => new LevelGrowthSpec(" ", _everyLevel)), Is.EqualTo("statId"));
        }

        private static string Refuse(Func<object> build)
        {
            return Assert.Catch<ArgumentException>(() => build()).ParamName;
        }
    }
}
