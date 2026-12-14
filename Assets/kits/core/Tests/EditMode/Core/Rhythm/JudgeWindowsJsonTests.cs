using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class JudgeWindowsJsonTests
    {
        private const string _source = "judge-windows.json";

        private static readonly string[] _expectedItemNames = { "tiers" };
        private static readonly string[] _expectedTierItemNames = { "id", "windowMs" };

        [Test]
        public void ReadsEveryTier()
        {
            var windows = JudgeWindowsJson.Parse(
                "{\"tiers\": [{\"id\": \"just\", \"windowMs\": 16.7}, {\"id\": \" near \", \"windowMs\": 50}]}",
                _source);

            Assert.That(windows.Tiers.Count, Is.EqualTo(2));
            Assert.That(windows.Tiers[0].Id, Is.EqualTo("just"));
            Assert.That(windows.Tiers[0].WindowMs, Is.EqualTo(16.7));
            Assert.That(windows.Tiers[1].Id, Is.EqualTo("near"));
            Assert.That(windows.Judge(0.0167).TierId, Is.EqualTo("just"));
            Assert.That(windows.Judge(0.0168).TierId, Is.EqualTo("near"));
            Assert.That(windows.Judge(0.0501).IsMiss, Is.True);
        }

        [Test]
        public void LeftOutTiersUseTheDefaults()
        {
            Assert.That(JudgeWindowsJson.Parse("{}", _source), Is.SameAs(JudgeWindows.Default));
        }

        [Test]
        public void WhatIsWrittenReadsBackTheSame()
        {
            var windows = new JudgeWindows(new[] { new JudgeTier("a", 12.5), new JudgeTier("b", 33.3) });

            var read = JudgeWindowsJson.Parse(JudgeWindowsJson.Write(windows), _source);

            Assert.That(read.Tiers.Count, Is.EqualTo(2));
            Assert.That(read.Tiers[0].Id, Is.EqualTo("a"));
            Assert.That(read.Tiers[0].WindowMs, Is.EqualTo(12.5));
            Assert.That(read.Tiers[1].Id, Is.EqualTo("b"));
            Assert.That(read.Tiers[1].WindowMs, Is.EqualTo(33.3));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(JudgeWindowsJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(JudgeWindowsJson.TierItemNames, Is.EqualTo(_expectedTierItemNames));
            Assert.That(JudgeWindowsJson.ResourcePath, Is.EqualTo("Tuning/judge-windows"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            Assert.That(Reject("{\"tiers\": []}").Item, Is.EqualTo("tiers"));
            Assert.That(Reject("{\"tiers\": [{\"windowMs\": 40}]}").Item, Is.EqualTo("tiers[0].id"));
            Assert.That(Reject("{\"tiers\": [{\"id\": \"a\"}]}").Item, Is.EqualTo("tiers[0].windowMs"));
            Assert.That(Reject("{\"tiers\": [{\"id\": \"a\", \"windowMs\": 0}]}").Item, Is.EqualTo("tiers[0].windowMs"));
            Assert.That(Reject("{\"tiers\": [{\"id\": \"a\", \"windowMs\": \"wide\"}]}").Item, Is.EqualTo("tiers[0].windowMs"));
            Assert.That(Reject("{\"tiers\": [{\"id\": \"a\", \"windowMs\": 40}, {\"id\": \"a\", \"windowMs\": 80}]}").Item, Is.EqualTo("tiers[1].id"));
            Assert.That(Reject("{\"tiers\": [{\"id\": \"a\", \"windowMs\": 80}, {\"id\": \"b\", \"windowMs\": 40}]}").Item, Is.EqualTo("tiers"));
            Assert.That(Reject("{\"tiers\": [{\"id\": \"a\", \"windowMs\": 40, \"early\": 10}]}").Item, Is.EqualTo("tiers[0].early"));
            Assert.That(Reject("{\"tier\": []}").Item, Is.EqualTo("tier"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => JudgeWindowsJson.Parse("{\"tiers\": [", _source));
            Assert.Throws<TuningJsonException>(() => JudgeWindowsJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => JudgeWindowsJson.Parse(null, _source));
            Assert.Throws<ArgumentNullException>(() => JudgeWindowsJson.Write(null));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => JudgeWindowsJson.Parse(json, _source));
        }
    }
}
