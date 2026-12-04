using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CodexRecordTests
    {
        private const string _savedJson =
            "{\"version\":1,\"entries\":[{\"id\":\"slime\",\"stage\":\"defeated\"},{\"id\":\"potion\",\"stage\":\"seen\"}]}";

        private static readonly CodexRecord _saved = new CodexRecord(new[]
        {
            new CodexMark("slime", "defeated"),
            new CodexMark("potion", "seen"),
        });

        [Test]
        public void TheRecordWritesItsMarksInOrder()
        {
            Assert.That(_saved.ToJson(), Is.EqualTo(_savedJson));
            Assert.That(CodexRecord.Empty.ToJson(), Is.EqualTo("{\"version\":1,\"entries\":[]}"));
        }

        [Test]
        public void TheRecordReadsBackWhatItWrote()
        {
            var read = CodexRecord.FromJson(_savedJson);

            Assert.That(read, Is.EqualTo(_saved));
            Assert.That(read.GetHashCode(), Is.EqualTo(_saved.GetHashCode()));
            Assert.That(read.StageOf("slime"), Is.EqualTo("defeated"));
            Assert.That(read.StageOf("bat"), Is.Null);
            Assert.That(read.StageOf(null), Is.Null);
            Assert.That(read.ToString(), Is.EqualTo("codex=[slime@defeated, potion@seen]"));
            Assert.That(CodexRecord.FromJson(CodexRecord.Empty.ToJson()), Is.EqualTo(CodexRecord.Empty));
        }

        [Test]
        public void WithStageReplacesInPlaceOrAppends()
        {
            var replaced = _saved.WithStage("potion", "obtained");
            var appended = _saved.WithStage(" bat ", " seen ");

            Assert.That(replaced.ToJson(), Is.EqualTo(
                "{\"version\":1,\"entries\":[{\"id\":\"slime\",\"stage\":\"defeated\"},{\"id\":\"potion\",\"stage\":\"obtained\"}]}"));
            Assert.That(appended.Marks.Count, Is.EqualTo(3));
            Assert.That(appended.Marks[2], Is.EqualTo(new CodexMark("bat", "seen")));
            Assert.That(_saved.WithStage("slime", "defeated"), Is.SameAs(_saved));
            Assert.That(_saved.StageOf("potion"), Is.EqualTo("seen"), "the record itself does not change");
        }

        [Test]
        public void TheRecordRejectsTheSameEntryTwice()
        {
            var twice = new[] { new CodexMark("a", "seen"), new CodexMark("a", "obtained") };

            Assert.Throws<ArgumentException>(() => new CodexRecord(twice));
            Assert.Throws<ArgumentException>(() => new CodexRecord(new CodexMark[] { null }));
            Assert.Throws<ArgumentException>(() => new CodexMark(" ", "seen"));
            Assert.Throws<ArgumentException>(() => new CodexMark("a", ""));
        }

        [TestCase("[]", "the root must be an object")]
        [TestCase("{\"entries\":[]}", "missing 'version'")]
        [TestCase("{\"version\":2,\"entries\":[]}", "unsupported codex data version 2")]
        [TestCase("{\"version\":1}", "missing 'entries'")]
        [TestCase("{\"version\":1,\"entries\":{}}", "'entries' must be an array")]
        [TestCase("{\"version\":1,\"entries\":[],\"extra\":1}", "unknown key 'extra'")]
        [TestCase("{\"version\":1,\"entries\":[1]}", "'entries[0]' must be an object")]
        [TestCase("{\"version\":1,\"entries\":[{\"id\":\"a\"}]}", "missing 'entries[0].stage'")]
        [TestCase("{\"version\":1,\"entries\":[{\"id\":\"a\",\"stage\":1}]}", "'entries[0].stage' must be a string")]
        [TestCase("{\"version\":1,\"entries\":[{\"id\":\"a\",\"stage\":\"seen\",\"at\":1}]}", "unknown key 'entries[0].at'")]
        [TestCase("{\"version\":1,\"entries\":[{\"id\":\" \",\"stage\":\"seen\"}]}", "'entries[0]': id must not be empty")]
        [TestCase("{\"version\":1,\"entries\":[{\"id\":\"a\",\"stage\":\"seen\"},{\"id\":\"a\",\"stage\":\"seen\"}]}", "'a' twice")]
        public void BrokenDataIsRefused(string json, string reason)
        {
            var error = Assert.Throws<FormatException>(() => CodexRecord.FromJson(json));

            Assert.That(error.Message, Does.Contain(reason));
        }

        [Test]
        public void NullIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => CodexRecord.FromJson(null));
        }
    }
}
