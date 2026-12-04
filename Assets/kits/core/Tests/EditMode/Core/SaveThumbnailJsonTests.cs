using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SaveThumbnailJsonTests
    {
        private const string _source = "save-thumbnail.json";

        private static readonly string[] _itemNames = { "width", "height" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = SaveThumbnailJson.Parse("{\"width\": 256, \"height\": 144}", _source);

            Assert.That(spec.Width, Is.EqualTo(256));
            Assert.That(spec.Height, Is.EqualTo(144));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = SaveThumbnailJson.Parse("{}", _source);
            var onlyWidth = SaveThumbnailJson.Parse("{\"width\": 160}", _source);

            Assert.That(empty.Width, Is.EqualTo(320));
            Assert.That(empty.Height, Is.EqualTo(180));
            Assert.That(onlyWidth.Width, Is.EqualTo(160));
            Assert.That(onlyWidth.Height, Is.EqualTo(180));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(SaveThumbnailJson.ItemNames, Is.EqualTo(_itemNames));
            Assert.That(SaveThumbnailJson.ResourcePath, Is.EqualTo("Tuning/save-thumbnail"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            Assert.That(Reject("{\"width\": 0}").Item, Is.EqualTo("width"));
            Assert.That(Reject("{\"height\": 1025}").Item, Is.EqualTo("height"));
            Assert.That(Reject("{\"width\": \"wide\"}").Item, Is.EqualTo("width"));
            Assert.That(Reject("{\"size\": 10}").Item, Is.EqualTo("size"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => SaveThumbnailJson.Parse("{\"width\": ", _source));
            Assert.Throws<ArgumentNullException>(() => SaveThumbnailJson.Parse(null, _source));
        }

        [Test]
        public void TheSpecKeepsItsSizeWithinTheLimit()
        {
            Assert.That(new SaveThumbnailSpec(SaveThumbnailSpec.MaxSize, 1).Width, Is.EqualTo(1024));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SaveThumbnailSpec(-1, 180));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SaveThumbnailSpec(320, SaveThumbnailSpec.MaxSize + 1));
            Assert.That(SaveThumbnailSpec.Default.Width, Is.EqualTo(320));
            Assert.That(SaveThumbnailSpec.Default.Height, Is.EqualTo(180));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => SaveThumbnailJson.Parse(json, _source));
        }
    }
}
