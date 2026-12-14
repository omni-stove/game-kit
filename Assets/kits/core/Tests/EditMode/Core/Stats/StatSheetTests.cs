using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StatSheetTests
    {
        private const float _tolerance = 1e-4f;

        private const string _speed = "moveSpeed";

        [Test]
        public void StacksFlatThenPercentThenMultiply()
        {
            var sheet = Sheet(new StatSpec(_speed, 100f));
            sheet.Apply(new StatModifier(_speed, "boots", StatModifierKind.Flat, 10f));
            sheet.Apply(new StatModifier(_speed, "haste", StatModifierKind.PercentAdd, 0.2f));
            sheet.Apply(new StatModifier(_speed, "rage", StatModifierKind.Multiply, 1.5f));

            // (100 + 10) × (1 + 0.2) × 1.5 = 110 × 1.2 × 1.5 = 198
            Assert.That(sheet.Value(_speed), Is.EqualTo(198f).Within(_tolerance));
            Assert.That(sheet.BaseValue(_speed), Is.EqualTo(100f));
        }

        [Test]
        public void TheSpecOrderDecidesTheResult()
        {
            var spec = new StatSheetSpec(
                new[] { StatModifierKind.Multiply, StatModifierKind.Flat, StatModifierKind.PercentAdd },
                new[] { new StatSpec(_speed, 100f) });
            var sheet = new StatSheet(spec);
            sheet.Apply(new StatModifier(_speed, "boots", StatModifierKind.Flat, 10f));
            sheet.Apply(new StatModifier(_speed, "haste", StatModifierKind.PercentAdd, 0.2f));
            sheet.Apply(new StatModifier(_speed, "rage", StatModifierKind.Multiply, 1.5f));

            // 100 × 1.5 = 150、+ 10 = 160、× 1.2 = 192
            Assert.That(sheet.Value(_speed), Is.EqualTo(192f).Within(_tolerance));
        }

        [Test]
        public void SameKindsAddOrMultiplyTogether()
        {
            var sheet = Sheet(new StatSpec(_speed, 100f));
            sheet.Apply(new StatModifier(_speed, "a", StatModifierKind.Flat, 10f));
            sheet.Apply(new StatModifier(_speed, "b", StatModifierKind.Flat, 5f));
            sheet.Apply(new StatModifier(_speed, "c", StatModifierKind.Flat, -3f));

            // 100 + 10 + 5 - 3 = 112
            Assert.That(sheet.Value(_speed), Is.EqualTo(112f).Within(_tolerance));

            sheet.Clear();
            sheet.Apply(new StatModifier(_speed, "a", StatModifierKind.PercentAdd, 0.2f));
            sheet.Apply(new StatModifier(_speed, "b", StatModifierKind.PercentAdd, 0.3f));

            // 割合は足してから掛ける: 100 × (1 + 0.2 + 0.3) = 150。掛け合わせる 100 × 1.2 × 1.3 = 156 にはならない
            Assert.That(sheet.Value(_speed), Is.EqualTo(150f).Within(_tolerance));

            sheet.Clear();
            sheet.Apply(new StatModifier(_speed, "a", StatModifierKind.Multiply, 2f));
            sheet.Apply(new StatModifier(_speed, "b", StatModifierKind.Multiply, 1.5f));

            // 100 × 2 × 1.5 = 300
            Assert.That(sheet.Value(_speed), Is.EqualTo(300f).Within(_tolerance));
        }

        [Test]
        public void ModifiersOnlyTouchTheirOwnStat()
        {
            var sheet = Sheet(new StatSpec(_speed, 5f), new StatSpec("armor", 20f));
            sheet.Apply(new StatModifier(_speed, "boots", StatModifierKind.Flat, 1f));

            Assert.That(sheet.Value(_speed), Is.EqualTo(6f).Within(_tolerance));
            Assert.That(sheet.Value("armor"), Is.EqualTo(20f));
        }

        [Test]
        public void ReapplyingTheSameSourceReplacesInsteadOfStacking()
        {
            var sheet = Sheet(new StatSpec(_speed, 100f));
            sheet.Apply(new StatModifier(_speed, "buff", StatModifierKind.Flat, 10f));
            var again = sheet.Apply(new StatModifier(_speed, " buff ", StatModifierKind.Flat, 25f));

            Assert.That(sheet.Modifiers.Count, Is.EqualTo(1));
            Assert.That(again.Modifier.Value, Is.EqualTo(25f));

            // 100 + 25 = 125 (10 は置き換わって残らない)
            Assert.That(sheet.Value(_speed), Is.EqualTo(125f).Within(_tolerance));

            sheet.Apply(new StatModifier(_speed, "buff", StatModifierKind.PercentAdd, 0.5f));

            // 種類が違えば同じ出どころでも並ぶ: (100 + 25) × 1.5 = 187.5
            Assert.That(sheet.Modifiers.Count, Is.EqualTo(2));
            Assert.That(sheet.Value(_speed), Is.EqualTo(187.5f).Within(_tolerance));
        }

        [Test]
        public void RemovingASourceTakesAllOfItsModifiers()
        {
            var sheet = Sheet(new StatSpec(_speed, 100f), new StatSpec("armor", 20f));
            sheet.Apply(new StatModifier(_speed, "buff", StatModifierKind.Flat, 10f));
            sheet.Apply(new StatModifier(_speed, "buff", StatModifierKind.PercentAdd, 0.5f));
            sheet.Apply(new StatModifier("armor", "buff", StatModifierKind.Flat, 5f));
            sheet.Apply(new StatModifier(_speed, "boots", StatModifierKind.Flat, 2f));

            Assert.That(sheet.HasSource("buff"), Is.True);
            Assert.That(sheet.RemoveSource("buff"), Is.EqualTo(3));
            Assert.That(sheet.HasSource("buff"), Is.False);
            Assert.That(sheet.HasSource("boots"), Is.True);
            Assert.That(sheet.RemoveSource("buff"), Is.EqualTo(0));

            // 100 + 2 = 102、armor は 20 に戻る
            Assert.That(sheet.Value(_speed), Is.EqualTo(102f).Within(_tolerance));
            Assert.That(sheet.Value("armor"), Is.EqualTo(20f));
        }

        [Test]
        public void TimedModifiersFallOffWhenTheirTimeRunsOut()
        {
            var sheet = Sheet(new StatSpec(_speed, 100f));
            var timed = new StatModifier(_speed, "sprint", StatModifierKind.Flat, 10f, 0.5f);
            sheet.Apply(timed);
            sheet.Apply(new StatModifier(_speed, "rage", StatModifierKind.Multiply, 2f));
            var expired = new List<StatModifier>();

            // (100 + 10) × 2 = 220
            Assert.That(sheet.Value(_speed), Is.EqualTo(220f).Within(_tolerance));

            sheet.Tick(0.25f, expired);
            Assert.That(expired, Is.Empty);
            Assert.That(sheet.Modifiers[0].RemainingSeconds, Is.EqualTo(0.25f));
            Assert.That(sheet.Modifiers[1].RemainingSeconds, Is.EqualTo(float.PositiveInfinity));
            Assert.That(sheet.Value(_speed), Is.EqualTo(220f).Within(_tolerance));

            sheet.Tick(0.25f, expired);

            // 100 × 2 = 200
            Assert.That(expired, Is.EqualTo(new[] { timed }));
            Assert.That(sheet.Modifiers.Count, Is.EqualTo(1));
            Assert.That(sheet.Value(_speed), Is.EqualTo(200f).Within(_tolerance));

            sheet.Tick(1000f, expired);
            Assert.That(expired.Count, Is.EqualTo(1));
            Assert.That(sheet.Value(_speed), Is.EqualTo(200f).Within(_tolerance));
        }

        [Test]
        public void ReapplyingRestartsTheTimer()
        {
            var sheet = Sheet(new StatSpec(_speed, 100f));
            var expired = new List<StatModifier>();
            sheet.Apply(new StatModifier(_speed, "sprint", StatModifierKind.Flat, 10f, 2f));
            sheet.Tick(1.5f, expired);
            sheet.Apply(new StatModifier(_speed, "sprint", StatModifierKind.Flat, 10f, 2f));

            sheet.Tick(1f, expired);
            Assert.That(expired, Is.Empty);
            Assert.That(sheet.Modifiers[0].RemainingSeconds, Is.EqualTo(1f));

            sheet.Tick(1f, expired);
            Assert.That(expired.Count, Is.EqualTo(1));
            Assert.That(sheet.Value(_speed), Is.EqualTo(100f));
        }

        [Test]
        public void OnlyTheFinalValueIsClamped()
        {
            var sheet = Sheet(new StatSpec(_speed, 100f, 0f, 150f));
            sheet.Apply(new StatModifier(_speed, "rage", StatModifierKind.Multiply, 2f));

            // 100 × 2 = 200 → 上限 150
            Assert.That(sheet.Value(_speed), Is.EqualTo(150f));

            sheet.Apply(new StatModifier(_speed, "slow", StatModifierKind.Flat, -500f));

            // (100 - 500) × 2 = -800 → 下限 0
            Assert.That(sheet.Value(_speed), Is.EqualTo(0f));

            sheet.Clear();
            sheet.Apply(new StatModifier(_speed, "boots", StatModifierKind.Flat, 100f));
            sheet.Apply(new StatModifier(_speed, "weak", StatModifierKind.Multiply, 0.5f));

            // 途中の 200 では切らず、最後に (100 + 100) × 0.5 = 100
            Assert.That(sheet.Value(_speed), Is.EqualTo(100f).Within(_tolerance));
        }

        [Test]
        public void TheBaseValueCanBeOverridden()
        {
            var sheet = Sheet(new StatSpec(_speed, 100f, 0f, 150f));
            sheet.Apply(new StatModifier(_speed, "boots", StatModifierKind.Flat, 10f));
            sheet.SetBaseValue(_speed, 50f);

            // 50 + 10 = 60
            Assert.That(sheet.BaseValue(_speed), Is.EqualTo(50f));
            Assert.That(sheet.Value(_speed), Is.EqualTo(60f).Within(_tolerance));

            sheet.SetBaseValue(_speed, 400f);

            // 400 + 10 = 410 → 上限 150
            Assert.That(sheet.Value(_speed), Is.EqualTo(150f));
            Assert.Throws<ArgumentOutOfRangeException>(() => sheet.SetBaseValue(_speed, float.NaN));
        }

        [Test]
        public void ChangedFiresOnlyWhenSomethingChanged()
        {
            var sheet = Sheet(new StatSpec(_speed, 100f));
            var changes = 0;
            sheet.Changed += () => changes++;
            var expired = new List<StatModifier>();

            sheet.Apply(new StatModifier(_speed, "sprint", StatModifierKind.Flat, 10f, 1f));
            sheet.Tick(0.5f, expired);
            sheet.RemoveSource("missing");
            sheet.SetBaseValue(_speed, 100f);
            Assert.That(changes, Is.EqualTo(1));

            sheet.Tick(0.5f, expired);
            Assert.That(changes, Is.EqualTo(2));

            sheet.Clear();
            sheet.SetBaseValue(_speed, 90f);
            Assert.That(changes, Is.EqualTo(3));
        }

        [Test]
        public void UnknownStatsAreRefused()
        {
            var sheet = Sheet(new StatSpec(_speed, 100f));

            Assert.Throws<ArgumentException>(() => sheet.Value("armor"));
            Assert.Throws<ArgumentException>(() => sheet.BaseValue("armor"));
            Assert.Throws<ArgumentException>(() => sheet.SetBaseValue("armor", 1f));
            Assert.Throws<ArgumentException>(() => sheet.Apply(new StatModifier("armor", "buff", StatModifierKind.Flat, 1f)));
            Assert.That(sheet.Modifiers, Is.Empty);
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var sheet = Sheet(new StatSpec(_speed, 100f));

            Assert.Throws<ArgumentNullException>(() => new StatSheet(null));
            Assert.Throws<ArgumentNullException>(() => sheet.Apply(null));
            Assert.Throws<ArgumentNullException>(() => sheet.Tick(1f, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => sheet.Tick(-1f, new List<StatModifier>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => sheet.Tick(float.PositiveInfinity, new List<StatModifier>()));
            Assert.Throws<ArgumentException>(() => sheet.RemoveSource(" "));
        }

        [Test]
        public void TheModifierRefusesBadValues()
        {
            Assert.Throws<ArgumentException>(() => new StatModifier(" ", "buff", StatModifierKind.Flat, 1f));
            Assert.Throws<ArgumentException>(() => new StatModifier(_speed, null, StatModifierKind.Flat, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatModifier(_speed, "buff", (StatModifierKind)99, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatModifier(_speed, "buff", StatModifierKind.Flat, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatModifier(_speed, "buff", StatModifierKind.Flat, float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatModifier(_speed, "buff", StatModifierKind.Flat, 1f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatModifier(_speed, "buff", StatModifierKind.Flat, 1f, float.NaN));

            var permanent = new StatModifier(" moveSpeed ", " boots ", StatModifierKind.Flat, 1f);
            Assert.That(permanent.StatId, Is.EqualTo(_speed));
            Assert.That(permanent.SourceId, Is.EqualTo("boots"));
            Assert.That(permanent.Expires, Is.False);
            Assert.That(new StatModifier(_speed, "buff", StatModifierKind.Flat, 1f, 3f).Expires, Is.True);
        }

        [Test]
        public void TheSpecsRefuseBadValues()
        {
            Assert.Throws<ArgumentException>(() => new StatSpec(""));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatSpec(_speed, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatSpec(_speed, 0f, 10f, 5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatSpec(_speed, 20f, 0f, 10f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatSpec(_speed, 0f, float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StatSpec(_speed, 0f, StatSpec.DefaultMin, float.NegativeInfinity));
            Assert.Throws<ArgumentException>(() => new StatSheetSpec(new[] { StatModifierKind.Flat, StatModifierKind.Multiply }));
            Assert.Throws<ArgumentException>(() => new StatSheetSpec(
                new[] { StatModifierKind.Flat, StatModifierKind.Flat, StatModifierKind.Multiply }));
            Assert.Throws<ArgumentException>(() => new StatSheetSpec(stats: new[] { new StatSpec(_speed), new StatSpec(_speed) }));
            Assert.Throws<ArgumentException>(() => new StatSheetSpec(stats: new StatSpec[] { null }));
        }

        [Test]
        public void TheDefaultsHaveNoStatsAndTheFlatPercentMultiplyOrder()
        {
            var spec = StatSheetSpec.Default;
            var stat = new StatSpec(_speed);

            Assert.That(spec.Order, Is.EqualTo(new[] { StatModifierKind.Flat, StatModifierKind.PercentAdd, StatModifierKind.Multiply }));
            Assert.That(spec.Stats, Is.Empty);
            Assert.That(stat.BaseValue, Is.EqualTo(0f));
            Assert.That(stat.Min, Is.EqualTo(float.NegativeInfinity));
            Assert.That(stat.Max, Is.EqualTo(float.PositiveInfinity));
        }

        [Test]
        public void PointsDropTheFractionAndStayWithinZeroAndIntMax()
        {
            var sheet = Sheet(new StatSpec("hp", 12.9f), new StatSpec("mp", -3f), new StatSpec("huge", 1e12f), new StatSpec("one", 1f));
            sheet.Apply(new StatModifier("one", "curse", StatModifierKind.Multiply, 0.99f));

            Assert.That(sheet.Points("hp"), Is.EqualTo(12));
            Assert.That(sheet.Points("mp"), Is.EqualTo(0));
            Assert.That(sheet.Points("huge"), Is.EqualTo(int.MaxValue));
            Assert.That(sheet.Points("one"), Is.EqualTo(0), "0.99 does not round up to 1");
            Assert.Throws<ArgumentException>(() => sheet.Points("missing"));
        }

        [Test]
        public void ACloneCopiesBaseValuesModifiersAndTheirRemainingTime()
        {
            var sheet = Sheet(new StatSpec(_speed, 100f));
            sheet.SetBaseValue(_speed, 120f);
            sheet.Apply(new StatModifier(_speed, "boots", StatModifierKind.Flat, 10f));
            sheet.Apply(new StatModifier(_speed, "haste", StatModifierKind.Multiply, 2f, 1f));
            sheet.Tick(0.25f, new List<StatModifier>());

            var copy = sheet.Clone();

            Assert.That(copy.Spec, Is.SameAs(sheet.Spec));
            Assert.That(copy.BaseValue(_speed), Is.EqualTo(120f));
            // (120 + 10) × 2 = 260
            Assert.That(copy.Value(_speed), Is.EqualTo(260f).Within(_tolerance));
            Assert.That(copy.Modifiers.Count, Is.EqualTo(2));
            Assert.That(copy.Modifiers[1].Modifier, Is.SameAs(sheet.Modifiers[1].Modifier));
            Assert.That(copy.Modifiers[1].RemainingSeconds, Is.EqualTo(0.75f));
            Assert.That(copy.Modifiers[1], Is.Not.SameAs(sheet.Modifiers[1]));
        }

        [Test]
        public void ChangingACloneLeavesTheOriginalAndItsListenersAlone()
        {
            var sheet = Sheet(new StatSpec(_speed, 100f));
            sheet.Apply(new StatModifier(_speed, "boots", StatModifierKind.Flat, 10f, 1f));
            var changes = 0;
            sheet.Changed += () => changes++;

            var copy = sheet.Clone();
            copy.SetBaseValue(_speed, 50f);
            copy.RemoveSource("boots");
            copy.Apply(new StatModifier(_speed, "rage", StatModifierKind.Multiply, 3f));
            copy.Tick(5f, new List<StatModifier>());

            Assert.That(changes, Is.EqualTo(0));
            Assert.That(sheet.BaseValue(_speed), Is.EqualTo(100f));
            Assert.That(sheet.Value(_speed), Is.EqualTo(110f).Within(_tolerance));
            Assert.That(sheet.Modifiers.Count, Is.EqualTo(1));
            Assert.That(sheet.Modifiers[0].RemainingSeconds, Is.EqualTo(1f));
            Assert.That(copy.Value(_speed), Is.EqualTo(150f).Within(_tolerance));
        }

        private static StatSheet Sheet(params StatSpec[] stats)
        {
            return new StatSheet(new StatSheetSpec(stats: stats));
        }
    }
}
