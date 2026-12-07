using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SpecJsonReaderTests
    {
        private const string _source = "test.json";
        private const string _kind = "test JSON";

        private static readonly string[] _known = { "paths", "units" };
        private static readonly string[] _pathKnown = { "id", "value" };
        private static readonly string[] _unitKnown = { "unitId" };
        private static readonly string[] _names = { "a", "b" };

        [Test]
        public void ReadUniqueListReadsTheEntriesInOrder()
        {
            var list = ReadPaths("{\"paths\": [{\"id\": \"a\", \"value\": 1}, {\"id\": \"b\", \"value\": 2}]}", MissingList.Empty);

            Assert.That(list.Count, Is.EqualTo(2));
            Assert.That(list[0].Id, Is.EqualTo("a"));
            Assert.That(list[0].Value, Is.EqualTo(1));
            Assert.That(list[1].Id, Is.EqualTo("b"));
            Assert.That(list[1].Value, Is.EqualTo(2));
        }

        [Test]
        public void ReadUniqueListRejectsARepeatedIdAtTheSecondEntry()
        {
            var e = Assert.Throws<ServerDataJsonException>(
                () => ReadPaths("{\"paths\": [{\"id\": \"a\"}, {\"id\": \"b\"}, {\"id\": \"a\"}]}", MissingList.Empty));

            Assert.That(e.SourceName, Is.EqualTo(_source));
            Assert.That(e.Item, Is.EqualTo("paths[2].id"));
            Assert.That(e.Message, Is.EqualTo("test JSON 'test.json' item 'paths[2].id' is invalid: id 'a' is used by more than one path"));
        }

        [Test]
        public void ReadUniqueListReadsAMissingListAsEmpty()
        {
            var list = ReadPaths("{}", MissingList.Empty);

            Assert.That(list, Is.Not.Null);
            Assert.That(list, Is.Empty);
        }

        [Test]
        public void ReadUniqueListRejectsAMissingListThatIsRequired()
        {
            var e = Assert.Throws<ServerDataJsonException>(() => ReadPaths("{}", MissingList.Required));

            Assert.That(e.Item, Is.EqualTo("paths"));
            Assert.That(e.Message, Is.EqualTo("test JSON 'test.json' has no item 'paths'"));
        }

        [Test]
        public void ReadUniqueListAcceptsAnEmptyListThatIsRequired()
        {
            Assert.That(ReadPaths("{\"paths\": []}", MissingList.Required), Is.Empty);
        }

        [Test]
        public void ReadUniqueListReturnsNullForAMissingListThatFallsBackToTheDefault()
        {
            Assert.That(ReadPaths("{}", MissingList.UseDefault), Is.Null);
        }

        [Test]
        public void ReadUniqueListReadsAnEmptyListAsNoneEvenWhenItFallsBackToTheDefault()
        {
            var list = ReadPaths("{\"paths\": []}", MissingList.UseDefault);

            Assert.That(list, Is.Not.Null);
            Assert.That(list, Is.Empty);
        }

        [Test]
        public void ReadUniqueListNamesTheIdItemItIsGiven()
        {
            var fields = Fields("{\"units\": [{\"unitId\": \"w\"}, {\"unitId\": \"w\"}]}");

            var e = Assert.Throws<ServerDataJsonException>(() => SpecJsonReader.ReadUniqueList<string>(
                fields, "units", "unitId", _unitKnown, entry => SpecJsonReader.RequireText(entry, "unitId"), id => id, "entry of units", MissingList.UseDefault));

            Assert.That(e.Item, Is.EqualTo("units[1].unitId"));
            Assert.That(e.Message, Is.EqualTo("test JSON 'test.json' item 'units[1].unitId' is invalid: id 'w' is used by more than one entry of units"));
        }

        [Test]
        public void ReadUniqueListRefusesAnUndefinedMissingRule()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ReadPaths("{}", (MissingList)99));
        }

        [Test]
        public void ReadUniqueListRefusesMissingArguments()
        {
            var fields = Fields("{}");

            Assert.Throws<ArgumentNullException>(() => SpecJsonReader.ReadUniqueList<Path>(
                null, "paths", _pathKnown, ReadPath, p => p.Id, "path", MissingList.Empty));
            Assert.Throws<ArgumentNullException>(() => SpecJsonReader.ReadUniqueList<Path>(
                fields, "paths", _pathKnown, null, p => p.Id, "path", MissingList.Empty));
            Assert.Throws<ArgumentNullException>(() => SpecJsonReader.ReadUniqueList<Path>(
                fields, "paths", _pathKnown, ReadPath, null, "path", MissingList.Empty));
            Assert.Throws<ArgumentException>(() => SpecJsonReader.ReadUniqueList<Path>(
                fields, "paths", string.Empty, _pathKnown, ReadPath, p => p.Id, "path", MissingList.Empty));
        }

        [Test]
        public void ContainsComparesTheNamesExactly()
        {
            Assert.That(SpecJsonReader.Contains(_names, "a"), Is.True);
            Assert.That(SpecJsonReader.Contains(_names, "b"), Is.True);
            Assert.That(SpecJsonReader.Contains(_names, "A"), Is.False);
            Assert.That(SpecJsonReader.Contains(_names, "c"), Is.False);
            Assert.That(SpecJsonReader.Contains(_names, null), Is.False);
            Assert.Throws<ArgumentNullException>(() => SpecJsonReader.Contains(null, "a"));
        }

        [Test]
        public void HasMemberLooksAtTheKeysOfTheNode()
        {
            var node = ServerDataJson.ParseDocument("{\"speed\": 1, \"inner\": {\"depth\": 2}}", _source, _kind);

            Assert.That(SpecJsonReader.HasMember(node, "speed"), Is.True);
            Assert.That(SpecJsonReader.HasMember(node, "inner"), Is.True);
            Assert.That(SpecJsonReader.HasMember(node, "depth"), Is.False, "only the keys of this node count, not those of nested objects");
            Assert.That(SpecJsonReader.HasMember(node, "Speed"), Is.False);
            Assert.Throws<ArgumentNullException>(() => SpecJsonReader.HasMember(null, "speed"));
        }

        private static List<Path> ReadPaths(string text, MissingList missing)
        {
            return SpecJsonReader.ReadUniqueList<Path>(Fields(text), "paths", _pathKnown, ReadPath, p => p.Id, "path", missing);
        }

        private static Path ReadPath(ServerDataJson.Fields entry)
        {
            return new Path(SpecJsonReader.RequireText(entry, "id"), entry.ReadInt("value", 0));
        }

        private static ServerDataJson.Fields Fields(string text)
        {
            return new ServerDataJson.Fields(_source, _kind, ServerDataJson.ParseDocument(text, _source, _kind), string.Empty, _known);
        }

        private sealed class Path
        {
            public Path(string id, int value)
            {
                Id = id;
                Value = value;
            }

            public string Id { get; }

            public int Value { get; }
        }
    }
}
