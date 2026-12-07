using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class VoiceCandidateJsonTests
    {
        private const string _kind = "voice candidate JSON";

        private static readonly string[] _gateAliases = { "North Gate" };
        private static readonly string[] _gateForms = { "gate", "northgate" };
        private static readonly string[] _keyedItems = { "key", "reading", "aliases" };

        [Test]
        public void ReadTakesTheIdFromTheCallerAndTheReadingAndAliasesFromTheEntry()
        {
            var candidate = ReadGiven(@"{""reading"": ""Gate"", ""aliases"": [""North Gate""]}", "@all");

            Assert.That(candidate.Id, Is.EqualTo("@all"));
            Assert.That(candidate.Reading, Is.EqualTo("Gate"));
            Assert.That(candidate.Aliases, Is.EqualTo(_gateAliases));
            Assert.That(candidate.Forms, Is.EqualTo(_gateForms));
        }

        [Test]
        public void ReadWithIdTakesTheIdFromTheNamedItem()
        {
            var candidate = SpecJsonReader.Read(
                @"{""key"": ""gate"", ""reading"": ""Gate""}",
                "candidate.json",
                _kind,
                new[] { "key", VoiceCandidateJson.ReadingItem, VoiceCandidateJson.AliasesItem },
                fields => VoiceCandidateJson.ReadWithId(fields, "key"));

            Assert.That(candidate.Id, Is.EqualTo("gate"));
            Assert.That(candidate.Aliases, Is.Empty);
        }

        [TestCase(@"{""aliases"": [""Gate""]}", "reading")]
        [TestCase(@"{""reading"": ""、""}", "reading")]
        [TestCase(@"{""reading"": ""Gate"", ""aliases"": [""!""]}", "aliases")]
        [TestCase(@"{""reading"": ""Gate"", ""aliases"": [3]}", "aliases[0]")]
        [TestCase(@"{""reading"": ""Gate"", ""note"": ""x""}", "note")]
        public void ReadRefusesAWrongEntryAtTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => ReadGiven(json, "gate"));

            Assert.That(e.Item, Is.EqualTo(item));
        }

        [TestCase(@"{""reading"": ""Gate""}", "id")]
        [TestCase(@"{""id"": "" "", ""reading"": ""Gate""}", "id")]
        [TestCase(@"{""id"": ""gate"", ""reading"": """"}", "reading")]
        public void ReadWithIdRefusesAWrongEntryAtTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => SpecJsonReader.Read(
                json, "candidate.json", _kind, VoiceCandidateJson.ItemNamesWithId, fields => VoiceCandidateJson.ReadWithId(fields)));

            Assert.That(e.Item, Is.EqualTo(item));
        }

        [Test]
        public void ReadWithIdRefusesABlankCustomIdItemAtThatItem()
        {
            var e = Assert.Throws<TuningJsonException>(() => SpecJsonReader.Read(
                @"{""key"": "" "", ""reading"": ""Gate""}", "candidate.json", _kind, _keyedItems,
                fields => VoiceCandidateJson.ReadWithId(fields, "key")));

            Assert.That(e.Item, Is.EqualTo("key"));
        }

        private static VoiceCandidate ReadGiven(string json, string id)
        {
            return SpecJsonReader.Read(json, "candidate.json", _kind, VoiceCandidateJson.ItemNames, fields => VoiceCandidateJson.Read(fields, id));
        }
    }
}
