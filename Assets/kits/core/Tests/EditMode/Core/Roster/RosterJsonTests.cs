using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class RosterJsonTests
    {
        private const string _source = "roster.json";

        private static readonly string[] _expectedItemNames = { "maxMembers", "swapCooldownSeconds", "autoSwapOnDown" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = RosterJson.Parse("{\"maxMembers\": 3, \"swapCooldownSeconds\": 0.5, \"autoSwapOnDown\": false}", _source);

            Assert.That(spec.MaxMembers, Is.EqualTo(3));
            Assert.That(spec.SwapCooldownSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.AutoSwapOnDown, Is.False);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = RosterJson.Parse("{}", _source);

            Assert.That(spec.MaxMembers, Is.EqualTo(4));
            Assert.That(spec.SwapCooldownSeconds, Is.EqualTo(1f));
            Assert.That(spec.AutoSwapOnDown, Is.True);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(RosterJson.ItemNames, Is.EqualTo(_expectedItemNames));
        }

        [TestCase("{\"maxMembers\": 0}", "maxMembers")]
        [TestCase("{\"maxMembers\": 2.5}", "maxMembers")]
        [TestCase("{\"maxMembers\": \"4\"}", "maxMembers")]
        [TestCase("{\"swapCooldownSeconds\": -1}", "swapCooldownSeconds")]
        [TestCase("{\"swapCooldownSeconds\": \"1\"}", "swapCooldownSeconds")]
        [TestCase("{\"autoSwapOnDown\": 1}", "autoSwapOnDown")]
        [TestCase("{\"swapCooldown\": 1}", "swapCooldown")]
        public void ABadItemIsRefusedWithItsName(string text, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => RosterJson.Parse(text, _source));

            Assert.That(e.Item, Is.EqualTo(item), e.Message);
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void TextThatIsNotAnObjectIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => RosterJson.Parse("{", _source));
            Assert.Throws<TuningJsonException>(() => RosterJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => RosterJson.Parse(null, _source));
        }
    }
}
