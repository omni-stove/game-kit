using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SpecListsTests
    {
        private static readonly string[] _repeatedFarm = { "farm", "farm " };
        private static readonly string[] _farmThenBlank = { "farm", " " };
        private static readonly string[] _slimeTwice = { "slime", "slime" };
        private static readonly string[] _onlyA = { "a" };
        private static readonly string[] _paddedBarracksAndFarm = { " barracks", "farm " };
        private static readonly string[] _barracksAndFarm = { "barracks", "farm" };

        [Test]
        public void UniqueIdsReadsNoListAsEmpty()
        {
            var ids = SpecLists.UniqueIds(null, "requires");

            Assert.That(ids, Is.Not.Null);
            Assert.That(ids, Is.Empty);
        }

        [Test]
        public void UniqueIdsTrimsEachIdAndKeepsTheOrder()
        {
            var ids = SpecLists.UniqueIds(_paddedBarracksAndFarm, "requires");

            Assert.That(ids, Is.EqualTo(_barracksAndFarm));
        }

        [Test]
        public void UniqueIdsRejectsTheSameIdTwiceAfterTrimming()
        {
            var e = Assert.Throws<ArgumentException>(() => SpecLists.UniqueIds(_repeatedFarm, "requires"));

            Assert.That(e.ParamName, Is.EqualTo("requires"));
            Assert.That(e.Message, Does.StartWith("requires contains the id 'farm' twice"));
        }

        [Test]
        public void UniqueIdsRejectsAnEmptyId()
        {
            var e = Assert.Throws<ArgumentException>(() => SpecLists.UniqueIds(_farmThenBlank, "requires"));

            Assert.That(e.ParamName, Is.EqualTo("requires"));
            Assert.That(e.Message, Does.StartWith("requires must not be empty"));
        }

        [Test]
        public void IdsKeepsRepeatsOnlyWhenAllowed()
        {
            var source = new[] { "slime", " slime" };

            Assert.That(SpecLists.Ids(source, true, "enemies"), Is.EqualTo(_slimeTwice));
            Assert.Throws<ArgumentException>(() => SpecLists.Ids(source, false, "enemies"));
        }

        [Test]
        public void IdsIsACopyThatDoesNotFollowTheSource()
        {
            var source = new List<string> { "a" };

            var ids = SpecLists.UniqueIds(source, "ids");
            source[0] = "b";
            source.Add("c");

            Assert.That(ids, Is.EqualTo(_onlyA));
        }

        [Test]
        public void CopyReadsNoListAsEmpty()
        {
            var items = SpecLists.Copy<string>(null, "steps");

            Assert.That(items, Is.Not.Null);
            Assert.That(items, Is.Empty);
        }

        [Test]
        public void CopyKeepsTheItemsInOrderAndDoesNotFollowTheSource()
        {
            var first = new object();
            var second = new object();
            var source = new List<object> { first, second };

            var items = SpecLists.Copy(source, "steps");
            source.Clear();

            Assert.That(items.Count, Is.EqualTo(2));
            Assert.That(items[0], Is.SameAs(first));
            Assert.That(items[1], Is.SameAs(second));
        }

        [Test]
        public void CopyRejectsNull()
        {
            var e = Assert.Throws<ArgumentException>(() => SpecLists.Copy(new[] { new object(), null }, "steps"));

            Assert.That(e.ParamName, Is.EqualTo("steps"));
            Assert.That(e.Message, Does.StartWith("steps must not contain null"));
        }
    }
}
