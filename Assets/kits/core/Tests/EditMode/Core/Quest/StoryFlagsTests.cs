using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StoryFlagsTests
    {
        private static readonly string[] _ab = { "a", "b" };
        private static readonly string[] _defaultComparisons = { "atLeast", "atMost", "equal", "greater", "less", "notEqual" };
        private static readonly string[] _defaultOperations = { "add", "set" };

        [Test]
        public void AFlagThatWasNeverSetReadsAsTheDefault()
        {
            var flags = new StoryFlags();

            Assert.That(flags.Get("metKing"), Is.EqualTo(StoryFlags.DefaultValue));
            Assert.That(flags.IsSet("metKing"), Is.False);
        }

        [Test]
        public void SettingTheDefaultValueForgetsTheFlag()
        {
            var flags = new StoryFlags();
            flags.Set(" metKing ", 2);

            Assert.That(flags.Get("metKing"), Is.EqualTo(2));
            Assert.That(flags.IsSet("metKing"), Is.True);

            flags.Set("metKing", StoryFlags.DefaultValue);

            Assert.That(flags.IsSet("metKing"), Is.False);
            Assert.That(flags.Count, Is.Zero);
        }

        [Test]
        public void KeysAreListedInOrder()
        {
            var flags = new StoryFlags(new Dictionary<string, int> { ["b"] = 1, ["a"] = 5, ["zero"] = 0 });

            Assert.That(flags.Keys, Is.EqualTo(_ab));
            Assert.That(flags.ToDictionary()["a"], Is.EqualTo(5));
        }

        [Test]
        public void BlankKeysAreRefused()
        {
            var flags = new StoryFlags();

            Assert.Throws<ArgumentException>(() => flags.Set(" ", 1));
            Assert.Throws<ArgumentException>(() => flags.Get(null));
            Assert.Throws<ArgumentException>(() => new StoryFlags(new Dictionary<string, int> { ["a"] = 1, [" a"] = 2 }));
        }

        [Test]
        public void TheDefaultRulesKnowTheirKeys()
        {
            Assert.That(StoryFlagRules.Default.ComparisonKeys, Is.EqualTo(_defaultComparisons));
            Assert.That(StoryFlagRules.Default.OperationKeys, Is.EqualTo(_defaultOperations));
        }

        [TestCase(StoryFlagRules.EqualKey, 2, 2, true)]
        [TestCase(StoryFlagRules.EqualKey, 1, 2, false)]
        [TestCase(StoryFlagRules.NotEqualKey, 1, 2, true)]
        [TestCase(StoryFlagRules.AtLeastKey, 2, 2, true)]
        [TestCase(StoryFlagRules.AtLeastKey, 1, 2, false)]
        [TestCase(StoryFlagRules.AtMostKey, 2, 2, true)]
        [TestCase(StoryFlagRules.AtMostKey, 3, 2, false)]
        [TestCase(StoryFlagRules.GreaterKey, 2, 2, false)]
        [TestCase(StoryFlagRules.GreaterKey, 3, 2, true)]
        [TestCase(StoryFlagRules.LessKey, 1, 2, true)]
        [TestCase(StoryFlagRules.LessKey, 2, 2, false)]
        public void TheDefaultComparisonsCompareTheFlagWithTheValue(string comparison, int flag, int value, bool expected)
        {
            var flags = new StoryFlags();
            flags.Set("f", flag);

            Assert.That(StoryFlagRules.Default.Passes(flags, new StoryFlagCondition("f", comparison, value)), Is.EqualTo(expected));
        }

        [Test]
        public void AConditionWithOnlyAFlagNeedsTheFlagRaised()
        {
            var flags = new StoryFlags();
            var condition = new StoryFlagCondition("metKing");

            Assert.That(StoryFlagRules.Default.Passes(flags, condition), Is.False);
            StoryFlagRules.Default.Apply(flags, new StoryFlagChange("metKing"));
            Assert.That(StoryFlagRules.Default.Passes(flags, condition), Is.True);
        }

        [Test]
        public void AddingStopsAtTheEndsOfTheIntegerRange()
        {
            var flags = new StoryFlags();
            flags.Set("gold", int.MaxValue - 1);

            StoryFlagRules.Default.Apply(flags, new StoryFlagChange("gold", StoryFlagRules.AddKey, 5));
            Assert.That(flags.Get("gold"), Is.EqualTo(int.MaxValue));

            flags.Set("debt", int.MinValue + 1);
            StoryFlagRules.Default.Apply(flags, new StoryFlagChange("debt", StoryFlagRules.AddKey, -5));
            Assert.That(flags.Get("debt"), Is.EqualTo(int.MinValue));
        }

        [Test]
        public void TheGameCanAddItsOwnComparisonAndOperation()
        {
            var rules = StoryFlagRules.Default
                .WithComparison("hasBit", (flag, bit) => (flag & (1 << bit)) != 0)
                .WithOperation("setBit", (flag, bit) => flag | (1 << bit));
            var flags = new StoryFlags();

            rules.Apply(flags, new StoryFlagChange("doors", "setBit", 3));

            Assert.That(flags.Get("doors"), Is.EqualTo(8));
            Assert.That(rules.Passes(flags, new StoryFlagCondition("doors", "hasBit", 3)), Is.True);
            Assert.That(rules.Passes(flags, new StoryFlagCondition("doors", "hasBit", 2)), Is.False);
            Assert.That(StoryFlagRules.Default.HasComparison("hasBit"), Is.False);
            Assert.That(StoryFlagRules.Default.HasOperation("setBit"), Is.False);
        }

        [Test]
        public void AnUnknownKeyIsRefused()
        {
            var flags = new StoryFlags();

            Assert.Throws<ArgumentException>(() => StoryFlagRules.Default.Passes(flags, new StoryFlagCondition("f", "hasBit", 1)));
            Assert.Throws<ArgumentException>(() => StoryFlagRules.Default.Apply(flags, new StoryFlagChange("f", "setBit", 1)));
        }
    }
}
