using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StorySaveSlotJsonTests
    {
        private const string _saved = "{\"version\":1,\"savedAtUtc\":\"2026-01-02T03:04:05.0006789Z\",\"chapterId\":\"ch1\",\"data\":\"{}\"}";

        [Test]
        public void ASaveOfTheCurrentVersionIsWrittenBackToTheSameText()
        {
            var header = StorySaveSlotJson.FromJson(_saved, out var data);

            Assert.That(data, Is.EqualTo("{}"));
            Assert.That(header.ChapterId, Is.EqualTo("ch1"));
            Assert.That(StorySaveSlotJson.ToJson(header, data), Is.EqualTo(_saved));
        }

        [TestCase("{\"version\":2,\"savedAtUtc\":\"2026-01-02T03:04:05.0000000Z\",\"chapterId\":\"\",\"data\":\"{}\"}",
            "unsupported story save version: version 2 is newer than the current version 1")]
        [TestCase("{\"version\":0,\"savedAtUtc\":\"2026-01-02T03:04:05.0000000Z\",\"chapterId\":\"\",\"data\":\"{}\"}",
            "unsupported story save version: version 0 is older than the oldest readable version 1")]
        [TestCase("{\"savedAtUtc\":\"2026-01-02T03:04:05.0000000Z\",\"chapterId\":\"\",\"data\":\"{}\"}",
            "unsupported story save version: the save has no integer 'version'")]
        public void AnUnreadableVersionIsRefusedWithWhatWasWrong(string json, string expected)
        {
            var e = Assert.Throws<FormatException>(() => StorySaveSlotJson.FromJson(json, out _));

            Assert.That(e.Message, Is.EqualTo(expected));
        }
    }
}
