using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SpecListsTests
    {
        private static readonly string[] s_repeatedFarm = { "farm", "farm " };
        private static readonly string[] s_farmThenBlank = { "farm", " " };
        private static readonly string[] s_slimeTwice = { "slime", "slime" };
        private static readonly string[] s_onlyA = { "a" };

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
            var ids = SpecLists.UniqueIds(new[] { " barracks", "farm " }, "requires");

            Assert.That(ids, Is.EqualTo(new[] { "barracks", "farm" }));
        }

        [Test]
        public void UniqueIdsRejectsTheSameIdTwiceAfterTrimming()
        {
            var e = Assert.Throws<ArgumentException>(() => SpecLists.UniqueIds(s_repeatedFarm, "requires"));

            Assert.That(e.ParamName, Is.EqualTo("requires"));
            Assert.That(e.Message, Does.StartWith("requires contains the id 'farm' twice"));
        }

        [Test]
        public void UniqueIdsRejectsAnEmptyId()
        {
            var e = Assert.Throws<ArgumentException>(() => SpecLists.UniqueIds(s_farmThenBlank, "requires"));

            Assert.That(e.ParamName, Is.EqualTo("requires"));
            Assert.That(e.Message, Does.StartWith("requires must not be empty"));
        }

        [Test]
        public void IdsKeepsRepeatsOnlyWhenAllowed()
        {
            var source = new[] { "slime", " slime" };

            Assert.That(SpecLists.Ids(source, true, "enemies"), Is.EqualTo(s_slimeTwice));
            Assert.Throws<ArgumentException>(() => SpecLists.Ids(source, false, "enemies"));
        }

        [Test]
        public void IdsIsACopyThatDoesNotFollowTheSource()
        {
            var source = new List<string> { "a" };

            var ids = SpecLists.UniqueIds(source, "ids");
            source[0] = "b";
            source.Add("c");

            Assert.That(ids, Is.EqualTo(s_onlyA));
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
