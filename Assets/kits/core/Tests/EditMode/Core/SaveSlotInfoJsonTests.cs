using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SaveSlotInfoJsonTests
    {
        private const string _expectedJson =
            "{\"version\":1,\"savedAtUtc\":\"2026-01-02T03:04:05.0006789Z\",\"playTimeSeconds\":3725,"
            + "\"locationKey\":\"location.harbor\",\"thumbnailPng\":\"iVBORw0KGgoBAgM=\"}";

        private static readonly string[] _keys = { "version", "savedAtUtc", "playTimeSeconds", "locationKey", "thumbnailPng" };

        private static readonly byte[] _png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01, 0x02, 0x03 };

        private static readonly DateTime _savedAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc).AddTicks(6789);

        [Test]
        public void WritesEveryFieldOnOneLine()
        {
            var info = new SaveSlotInfo(_savedAt, 3725, "location.harbor", _png);

            Assert.That(SaveSlotInfoJson.ToJson(info), Is.EqualTo(_expectedJson));
        }

        [Test]
        public void RoundTripsToTheSameValues()
        {
            var info = new SaveSlotInfo(_savedAt, 3725, "location.harbor", _png);

            var read = SaveSlotInfoJson.FromJson(SaveSlotInfoJson.ToJson(info));

            Assert.That(read.SavedAtUtc, Is.EqualTo(_savedAt));
            Assert.That(read.SavedAtUtc.Ticks, Is.EqualTo(_savedAt.Ticks));
            Assert.That(read.SavedAtUtc.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(read.PlayTimeSeconds, Is.EqualTo(3725));
            Assert.That(read.LocationKey, Is.EqualTo("location.harbor"));
            Assert.That(read.CopyThumbnailPng(), Is.EqualTo(_png));
            Assert.That(SaveSlotInfoJson.ToJson(read), Is.EqualTo(_expectedJson));
        }

        [Test]
        public void ASaveOfTheCurrentVersionIsWrittenBackToTheSameText()
        {
            Assert.That(SaveSlotInfoJson.ToJson(SaveSlotInfoJson.FromJson(_expectedJson)), Is.EqualTo(_expectedJson));
        }

        [Test]
        public void ANewerVersionIsRefusedWithTheVersionInTheMessage()
        {
            var e = Assert.Throws<FormatException>(() => SaveSlotInfoJson.FromJson(_expectedJson.Replace("\"version\":1", "\"version\":2")));

            Assert.That(e.Message, Is.EqualTo("unsupported save slot info version: version 2 is newer than the current version 1"));
        }

        [Test]
        public void RoundTripsWithoutAThumbnailOrPlace()
        {
            var info = new SaveSlotInfo(_savedAt, 0, string.Empty);

            var json = SaveSlotInfoJson.ToJson(info);
            var read = SaveSlotInfoJson.FromJson(json);

            Assert.That(json, Does.Contain("\"thumbnailPng\":\"\""));
            Assert.That(read.HasThumbnail, Is.False);
            Assert.That(read.ThumbnailLength, Is.EqualTo(0));
            Assert.That(read.LocationKey, Is.EqualTo(string.Empty));
            Assert.That(read.PlayTimeSeconds, Is.EqualTo(0));
        }

        [Test]
        public void KeepsTheKeyCharactersThatNeedEscaping()
        {
            var info = new SaveSlotInfo(_savedAt, 1, "place \"north\"\\gate\n");

            var read = SaveSlotInfoJson.FromJson(SaveSlotInfoJson.ToJson(info));

            Assert.That(read.LocationKey, Is.EqualTo("place \"north\"\\gate\n"));
        }

        [Test]
        public void TheKeysAreFixed()
        {
            Assert.That(SaveSlotInfoJson.Keys, Is.EqualTo(_keys));
            Assert.That(SaveSlotInfoJson.CurrentVersion, Is.EqualTo(1));
        }

        [TestCase("{\"version\":2,\"savedAtUtc\":\"2026-01-02T03:04:05.0000000Z\",\"playTimeSeconds\":1,\"locationKey\":\"\",\"thumbnailPng\":\"\"}")]
        [TestCase("{\"savedAtUtc\":\"2026-01-02T03:04:05.0000000Z\",\"playTimeSeconds\":1,\"locationKey\":\"\",\"thumbnailPng\":\"\"}")]
        [TestCase("{\"version\":1,\"playTimeSeconds\":1,\"locationKey\":\"\",\"thumbnailPng\":\"\"}")]
        [TestCase("{\"version\":1,\"savedAtUtc\":\"2026-01-02 03:04:05\",\"playTimeSeconds\":1,\"locationKey\":\"\",\"thumbnailPng\":\"\"}")]
        [TestCase("{\"version\":1,\"savedAtUtc\":\"2026-01-02T03:04:05.0000000Z\",\"playTimeSeconds\":-1,\"locationKey\":\"\",\"thumbnailPng\":\"\"}")]
        [TestCase("{\"version\":1,\"savedAtUtc\":\"2026-01-02T03:04:05.0000000Z\",\"playTimeSeconds\":\"1\",\"locationKey\":\"\",\"thumbnailPng\":\"\"}")]
        [TestCase("{\"version\":1,\"savedAtUtc\":\"2026-01-02T03:04:05.0000000Z\",\"playTimeSeconds\":1,\"locationKey\":null,\"thumbnailPng\":\"\"}")]
        [TestCase("{\"version\":1,\"savedAtUtc\":\"2026-01-02T03:04:05.0000000Z\",\"playTimeSeconds\":1,\"locationKey\":\"\",\"thumbnailPng\":\"not base64!\"}")]
        [TestCase("{\"version\":1,\"savedAtUtc\":\"2026-01-02T03:04:05.0000000Z\",\"playTimeSeconds\":1,\"locationKey\":\"\",\"thumbnailPng\":\"AQID\"}")]
        [TestCase("{\"version\":1,\"savedAtUtc\":\"2026-01-02T03:04:05.0000000Z\",\"playTimeSeconds\":1,\"locationKey\":\"\",\"thumbnailPng\":\"\",\"extra\":1}")]
        [TestCase("[]")]
        [TestCase("{\"version\":1,")]
        public void BrokenDataIsAFormatError(string json)
        {
            Assert.Throws<FormatException>(() => SaveSlotInfoJson.FromJson(json));
        }

        [Test]
        public void NullIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => SaveSlotInfoJson.FromJson(null));
            Assert.Throws<ArgumentNullException>(() => SaveSlotInfoJson.ToJson(null));
        }
    }
}
