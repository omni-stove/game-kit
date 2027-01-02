using System;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StoryReadLogTests
    {
        private static readonly string[] _oldestDropped = { "c", "b" };

        [Test]
        public void ReadIsRememberedByScriptAndIndex()
        {
            var log = new StoryReadLog();

            Assert.That(log.MarkRead("cellar", 3), Is.True);
            Assert.That(log.MarkRead("cellar", 3), Is.False);

            Assert.That(log.IsRead("cellar", 3), Is.True);
            Assert.That(log.IsRead("cellar", 4), Is.False);
            Assert.That(log.IsRead("garden", 3), Is.False);
            Assert.That(log.Count, Is.EqualTo(1));
        }

        [Test]
        public void TheSaveWritesRunsOfReadCommandsAsRanges()
        {
            var log = new StoryReadLog();
            foreach (var index in new[] { 5, 0, 2, 1 })
            {
                log.MarkRead("a", index);
            }

            log.MarkRead("b", 3);

            Assert.That(
                log.ToJson(),
                Is.EqualTo("{\"version\":1,\"scripts\":[{\"id\":\"a\",\"ranges\":[{\"from\":0,\"to\":2},{\"from\":5,\"to\":5}]},{\"id\":\"b\",\"ranges\":[{\"from\":3,\"to\":3}]}]}"));
        }

        [Test]
        public void ASavedLogReadsBackTheSameReadCommands()
        {
            var log = new StoryReadLog();
            log.MarkRead("a", 0);
            log.MarkRead("a", 1);
            log.MarkRead("a", 9);
            log.MarkRead("b", 4);

            var restored = StoryReadLog.FromJson(log.ToJson());

            Assert.That(restored.Count, Is.EqualTo(4));
            Assert.That(restored.IsRead("a", 1), Is.True);
            Assert.That(restored.IsRead("a", 9), Is.True);
            Assert.That(restored.IsRead("a", 5), Is.False);
            Assert.That(restored.IsRead("b", 4), Is.True);
            Assert.That(restored.ToJson(), Is.EqualTo(log.ToJson()));
        }

        [Test]
        public void RestoringReplacesTheCurrentLog()
        {
            var saved = new StoryReadLog();
            saved.MarkRead("a", 1);
            var log = new StoryReadLog();
            log.MarkRead("z", 0);

            log.Restore(saved);

            Assert.That(log.IsRead("a", 1), Is.True);
            Assert.That(log.IsRead("z", 0), Is.False);
        }

        [Test]
        public void ASaveOfTheCurrentVersionIsWrittenBackToTheSameText()
        {
            const string saved = "{\"version\":1,\"scripts\":[{\"id\":\"a\",\"ranges\":[{\"from\":0,\"to\":2},{\"from\":5,\"to\":5}]},{\"id\":\"b\",\"ranges\":[{\"from\":3,\"to\":3}]}]}";

            Assert.That(StoryReadLog.FromJson(saved).ToJson(), Is.EqualTo(saved));
        }

        [Test]
        public void ANewerVersionIsRefusedWithTheVersionInTheMessage()
        {
            var e = Assert.Throws<FormatException>(() => StoryReadLog.FromJson("{\"version\":2,\"scripts\":[]}"));

            Assert.That(e.Message, Is.EqualTo("unsupported read log version: version 2 is newer than the current version 1"));
        }

        [TestCase("{\"version\":1,\"scripts\":[{\"id\":\"a\",\"ranges\":[{\"from\":3,\"to\":1}]}]}")]
        [TestCase("{\"version\":1,\"scripts\":[{\"id\":\"a\",\"ranges\":[{\"from\":-1,\"to\":1}]}]}")]
        [TestCase("{\"version\":1,\"scripts\":[{\"id\":\"a\",\"ranges\":[{\"from\":0,\"to\":2147483647}]}]}")]
        [TestCase("{\"version\":1,\"scripts\":[{\"id\":\"a\",\"ranges\":[]},{\"id\":\"a\",\"ranges\":[]}]}")]
        [TestCase("{\"version\":2,\"scripts\":[]}")]
        [TestCase("{\"version\":1,\"scripts\":[],\"extra\":0}")]
        [TestCase("not json")]
        public void ABrokenSaveIsRefused(string json)
        {
            Assert.Throws<FormatException>(() => StoryReadLog.FromJson(json));
        }

        [Test]
        public void TheBacklogDropsTheOldestEntryPastItsCapacity()
        {
            var backlog = new Backlog(2);

            backlog.Add("a");
            backlog.Add("b", "speaker.b");
            backlog.Add("c");

            Assert.That(backlog.Entries.Select(e => e.LineKey).ToArray(), Is.EqualTo(_oldestDropped));
            Assert.That(backlog[1].SpeakerKey, Is.EqualTo("speaker.b"));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = backlog[2]);

            backlog.Clear();
            Assert.That(backlog.Count, Is.Zero);
        }
    }
}
