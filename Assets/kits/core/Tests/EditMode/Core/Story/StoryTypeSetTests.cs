using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StoryTypeSetTests
    {
        private const string _what = "stage type";

        private static readonly string[] _reserved = { "id", "type" };
        private static readonly string[] _placeItems = { "placeId" };
        private static readonly string[] _noItems = Array.Empty<string>();
        private static readonly string[] _typeItem = { "type" };
        private static readonly string[] _sortedIds = { "ending", "novel", "trial" };
        private static readonly string[] _novelAndTrial = { "novel", "trial" };
        private static readonly string[] _commandReserved = { StoryScriptJson.TypeItem, StoryScriptJson.LabelItem };
        private static readonly string[] _emptyReserved = { "id", string.Empty };
        private static readonly Kind[] _nullKind = { null };

        [Test]
        public void TheIdsAreSortedAndEachTypeIsFoundById()
        {
            var novel = new Kind("novel", _placeItems);
            var set = Set(new Kind("trial", _noItems), novel, new Kind("ending", _noItems));

            Assert.That(set.Ids, Is.EqualTo(_sortedIds));
            Assert.That(set.Find("novel"), Is.SameAs(novel));
            Assert.That(set.Has("novel"), Is.True);
            Assert.That(set.Find("missing"), Is.Null);
            Assert.That(set.Find(null), Is.Null);
            Assert.That(set.Has(null), Is.False);
            Assert.That(set.What, Is.EqualTo(_what));
            Assert.That(set.ReservedItems, Is.EqualTo(_reserved));
        }

        [Test]
        public void WithAddsANewTypeAndReplacesOneWithTheSameIdWithoutChangingTheSet()
        {
            var set = Set(new Kind("novel", _noItems));
            var trial = new Kind("trial", _noItems);
            var ownNovel = new Kind("novel", _placeItems);

            var added = set.With(trial);
            var replaced = added.With(ownNovel);

            Assert.That(added.Ids, Is.EqualTo(_novelAndTrial));
            Assert.That(replaced.Find("novel"), Is.SameAs(ownNovel));
            Assert.That(replaced.Find("trial"), Is.SameAs(trial));
            Assert.That(set.Has("trial"), Is.False, "the first set is left as it was");
            Assert.That(replaced.What, Is.EqualTo(_what));
        }

        [Test]
        public void TheSameIdTwiceIsRefused()
        {
            var e = Assert.Throws<ArgumentException>(() => Set(new Kind("novel", _noItems), new Kind("novel", _placeItems)));

            Assert.That(e.Message, Does.StartWith("types contains the id 'novel' twice"));
            Assert.That(e.ParamName, Is.EqualTo("types"));
        }

        [Test]
        public void ATypeWithAReservedItemIsRefusedWithWhatItIs()
        {
            var e = Assert.Throws<ArgumentException>(() => Set(new Kind("clash", _typeItem)));
            Assert.That(e.Message, Does.StartWith("the stage type 'clash' cannot have its own 'type' item"));

            var added = Assert.Throws<ArgumentException>(() => Set(new Kind("novel", _noItems)).With(new Kind("clash", _typeItem)));
            Assert.That(added.ParamName, Is.EqualTo("type"));
        }

        [Test]
        public void ATypeWithoutItemNamesOrIdIsRefused()
        {
            var noNames = Assert.Throws<ArgumentException>(() => Set(new Kind("novel", null)));
            Assert.That(noNames.Message, Does.StartWith("the stage type 'novel' has no item names"));

            Assert.Throws<ArgumentException>(() => Set(new Kind(" ", _noItems)));
            Assert.Throws<ArgumentNullException>(() => Set(_nullKind));
            Assert.Throws<ArgumentNullException>(() => Set(new Kind("novel", _noItems)).With(null));
        }

        [Test]
        public void TheRulesMustBeGiven()
        {
            var types = new[] { new Kind("novel", _noItems) };

            Assert.Throws<ArgumentNullException>(() => new StoryTypeSet<Kind>(null, k => k.Id, k => k.ItemNames, _what, _reserved));
            Assert.Throws<ArgumentNullException>(() => new StoryTypeSet<Kind>(types, null, k => k.ItemNames, _what, _reserved));
            Assert.Throws<ArgumentNullException>(() => new StoryTypeSet<Kind>(types, k => k.Id, null, _what, _reserved));
            Assert.Throws<ArgumentException>(() => new StoryTypeSet<Kind>(types, k => k.Id, k => k.ItemNames, " ", _reserved));
            Assert.Throws<ArgumentNullException>(() => new StoryTypeSet<Kind>(types, k => k.Id, k => k.ItemNames, _what, null));
            Assert.Throws<ArgumentException>(() => new StoryTypeSet<Kind>(types, k => k.Id, k => k.ItemNames, _what, _emptyReserved));
        }

        [Test]
        public void TheCommandSetReservesTheItemsTheScriptReads()
        {
            var clash = new StoryCommandType<string>("present", _typeItem, (fields, rules) => null, (data, runner) => StoryStep.Next);

            var e = Assert.Throws<ArgumentException>(() => StoryCommandSet.Default.With(clash));

            Assert.That(StoryCommandSet.ReservedItems, Is.EqualTo(_commandReserved));
            Assert.That(StoryCommandSet.What, Is.EqualTo("command type"));
            Assert.That(e.Message, Does.StartWith("the command type 'present' cannot have its own 'type' item"));
            Assert.That(e.ParamName, Is.EqualTo("type"));
        }

        private static StoryTypeSet<Kind> Set(params Kind[] types)
        {
            return new StoryTypeSet<Kind>(types, k => k.Id, k => k.ItemNames, _what, _reserved);
        }

        private sealed class Kind
        {
            public Kind(string id, IReadOnlyList<string> itemNames)
            {
                Id = id;
                ItemNames = itemNames;
            }

            public string Id { get; }

            public IReadOnlyList<string> ItemNames { get; }
        }
    }
}
