using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SaveSlotInfoTests
    {
        private static readonly DateTime _savedAt = new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc);

        private static readonly byte[] _png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x07 };

        [Test]
        public void RefusesATimeThatIsNotUtc()
        {
            var local = new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Local);
            var unspecified = new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Unspecified);

            Assert.Throws<ArgumentException>(() => new SaveSlotInfo(local, 0, string.Empty));
            Assert.Throws<ArgumentException>(() => new SaveSlotInfo(unspecified, 0, string.Empty));
        }

        [Test]
        public void RefusesNegativePlayTimeAndANullPlace()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SaveSlotInfo(_savedAt, -1, string.Empty));
            Assert.Throws<ArgumentNullException>(() => new SaveSlotInfo(_savedAt, 0, null));
        }

        [Test]
        public void RefusesAThumbnailThatIsNotPng()
        {
            Assert.Throws<ArgumentException>(() => new SaveSlotInfo(_savedAt, 0, string.Empty, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0 }));
            Assert.Throws<ArgumentException>(() => new SaveSlotInfo(_savedAt, 0, string.Empty, new byte[] { 0x89, 0x50 }));
        }

        [Test]
        public void KeepsItsOwnCopyOfTheThumbnail()
        {
            var given = (byte[])_png.Clone();
            var info = new SaveSlotInfo(_savedAt, 0, string.Empty, given);

            given[8] = 0x55;
            var copy = info.CopyThumbnailPng();
            copy[8] = 0x66;

            Assert.That(info.CopyThumbnailPng()[8], Is.EqualTo(0x07));
            Assert.That(info.HasThumbnail, Is.True);
            Assert.That(info.ThumbnailLength, Is.EqualTo(9));
        }

        [Test]
        public void NoThumbnailIsEmpty()
        {
            var info = new SaveSlotInfo(_savedAt, 0, string.Empty, null);

            Assert.That(info.HasThumbnail, Is.False);
            Assert.That(info.CopyThumbnailPng(), Is.Empty);
        }

        [Test]
        public void TellsPngBySignature()
        {
            Assert.That(SaveSlotInfo.IsPng(_png), Is.True);
            Assert.That(SaveSlotInfo.IsPng(new byte[] { 0x89, 0x50, 0x4E, 0x47 }), Is.False);
            Assert.That(SaveSlotInfo.IsPng(null), Is.False);
        }
    }
}
