using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CooldownJsonTests
    {
        private const string _source = "cooldowns.json";

        private static readonly string[] _expectedItemNames = { "cooldowns" };
        private static readonly string[] _expectedCooldownItemNames = { "id", "maxCharges", "chargeSeconds", "cooldownSeconds" };

        [Test]
        public void ReadsEveryItem()
        {
            var cooldowns = CooldownJson.Parse(
                "{\"cooldowns\": [{\"id\": \"dash\", \"maxCharges\": 3, \"chargeSeconds\": 4.5, \"cooldownSeconds\": 0.25},"
                + " {\"id\": \"attack\", \"maxCharges\": 1, \"chargeSeconds\": 0.75, \"cooldownSeconds\": 0}]}",
                _source);

            Assert.That(cooldowns.Count, Is.EqualTo(2));
            var dash = CooldownSpec.Find(cooldowns, "dash");
            Assert.That(dash.MaxCharges, Is.EqualTo(3));
            Assert.That(dash.ChargeSeconds, Is.EqualTo(4.5f));
            Assert.That(dash.CooldownSeconds, Is.EqualTo(0.25f));

            var attack = CooldownSpec.Find(cooldowns, "attack");
            Assert.That(attack.MaxCharges, Is.EqualTo(1));
            Assert.That(attack.ChargeSeconds, Is.EqualTo(0.75f));
            Assert.That(attack.CooldownSeconds, Is.EqualTo(0f));

            Assert.That(CooldownSpec.Find(cooldowns, "missing"), Is.Null);
            Assert.That(CooldownSpec.Find(cooldowns, null), Is.Null);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            Assert.That(CooldownJson.Parse("{}", _source), Is.Empty);
            Assert.That(CooldownJson.Parse("{\"cooldowns\": []}", _source), Is.Empty);

            var bare = CooldownJson.Parse("{\"cooldowns\": [{\"id\": \" dash \"}]}", _source)[0];
            Assert.That(bare.Id, Is.EqualTo("dash"));
            Assert.That(bare.MaxCharges, Is.EqualTo(CooldownSpec.DefaultMaxCharges));
            Assert.That(bare.ChargeSeconds, Is.EqualTo(CooldownSpec.DefaultChargeSeconds));
            Assert.That(bare.CooldownSeconds, Is.EqualTo(CooldownSpec.DefaultCooldownSeconds));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(CooldownJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(CooldownJson.CooldownItemNames, Is.EqualTo(_expectedCooldownItemNames));
            Assert.That(CooldownJson.ResourcePath, Is.EqualTo("Tuning/cooldowns"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var noId = Reject("{\"cooldowns\": [{\"maxCharges\": 2}]}");
            var zeroCharges = Reject("{\"cooldowns\": [{\"id\": \"dash\", \"maxCharges\": 0}]}");
            var fractionCharges = Reject("{\"cooldowns\": [{\"id\": \"dash\", \"maxCharges\": 1.5}]}");
            var zeroChargeSeconds = Reject("{\"cooldowns\": [{\"id\": \"dash\", \"chargeSeconds\": 0}]}");
            var negativeWait = Reject("{\"cooldowns\": [{\"id\": \"dash\", \"cooldownSeconds\": -1}]}");
            var waitText = Reject("{\"cooldowns\": [{\"id\": \"dash\", \"cooldownSeconds\": \"1\"}]}");
            var twice = Reject("{\"cooldowns\": [{\"id\": \"dash\"}, {\"id\": \"dash\", \"maxCharges\": 2}]}");
            var unknownEntryItem = Reject("{\"cooldowns\": [{\"id\": \"dash\", \"windupSeconds\": 1}]}");
            var unknownItem = Reject("{\"dash\": {}}");
            var notArray = Reject("{\"cooldowns\": {\"id\": \"dash\"}}");

            Assert.That(noId.Item, Is.EqualTo("cooldowns[0].id"));
            Assert.That(zeroCharges.Item, Is.EqualTo("cooldowns[0].maxCharges"));
            Assert.That(zeroCharges.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(fractionCharges.Item, Is.EqualTo("cooldowns[0].maxCharges"));
            Assert.That(zeroChargeSeconds.Item, Is.EqualTo("cooldowns[0].chargeSeconds"));
            Assert.That(negativeWait.Item, Is.EqualTo("cooldowns[0].cooldownSeconds"));
            Assert.That(waitText.Item, Is.EqualTo("cooldowns[0].cooldownSeconds"));
            Assert.That(twice.Item, Is.EqualTo("cooldowns"));
            Assert.That(unknownEntryItem.Item, Is.EqualTo("cooldowns[0].windupSeconds"));
            Assert.That(unknownItem.Item, Is.EqualTo("dash"));
            Assert.That(unknownItem.SourceName, Is.EqualTo(_source));
            Assert.That(notArray.Item, Is.EqualTo("cooldowns"));
        }

        [Test]
        public void TextThatIsNotAnObjectIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => CooldownJson.Parse("{", _source));
            Assert.Throws<TuningJsonException>(() => CooldownJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => CooldownJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => CooldownJson.Parse(json, _source));
        }
    }
}
