using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class PlatformOwnershipJsonTests
    {
        private const string _source = "ownership.json";

        private static readonly string[] _expectedItemNames = { "owned" };
        private static readonly string[] _expectedOwned = { "dlc-maps", "dlc-skins" };

        [Test]
        public void ReadsEveryOwnedProduct()
        {
            var spec = PlatformOwnershipJson.Parse("{\"owned\": [\"dlc-maps\", \" dlc-skins \"]}", _source);

            Assert.That(spec.Owned, Is.EqualTo(_expectedOwned));
            Assert.That(spec.Owns("dlc-maps"), Is.True);
            Assert.That(spec.Owns("dlc-skins"), Is.True);
            Assert.That(spec.Owns("dlc-weapons"), Is.False);
            Assert.That(spec.Owns("DLC-MAPS"), Is.False, "an id is matched exactly");
            Assert.That(spec.Owns(null), Is.False);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            Assert.That(PlatformOwnershipJson.Parse("{}", _source).Owned, Is.Empty);
            Assert.That(PlatformOwnershipJson.Parse("{\"owned\": []}", _source).Owned, Is.Empty);
            Assert.That(PlatformOwnershipSpec.Default.Owned, Is.Empty);
            Assert.That(PlatformOwnershipSpec.Default.Owns("dlc-maps"), Is.False);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(PlatformOwnershipJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(PlatformOwnershipJson.ResourcePath, Is.EqualTo("Tuning/ownership"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var notArray = Reject("{\"owned\": \"dlc-maps\"}");
            var notText = Reject("{\"owned\": [\"dlc-maps\", 3]}");
            var blank = Reject("{\"owned\": [\" \"]}");
            var twice = Reject("{\"owned\": [\"dlc-maps\", \"dlc-maps \"]}");
            var unknown = Reject("{\"own\": [\"dlc-maps\"]}");

            Assert.That(notArray.Item, Is.EqualTo("owned"));
            Assert.That(notText.Item, Is.EqualTo("owned[1]"));
            Assert.That(blank.Item, Is.EqualTo("owned"));
            Assert.That(blank.InnerException, Is.InstanceOf<ArgumentException>());
            Assert.That(twice.Item, Is.EqualTo("owned"), "ids that differ only in spaces are the same product");
            Assert.That(unknown.Item, Is.EqualTo("own"));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => PlatformOwnershipJson.Parse(json, _source));
        }
    }
}
