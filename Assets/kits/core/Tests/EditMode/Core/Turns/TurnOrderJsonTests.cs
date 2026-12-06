using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TurnOrderJsonTests
    {
        private const string _source = "turn-order.json";

        private static readonly string[] _expectedItemNames = { "speedStatId", "tieBreak", "randomSpread", "joinersActThisRound" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = TurnOrderJson.Parse(
                "{\"speedStatId\": \" agility \", \"tieBreak\": \"RandomSpread\", \"randomSpread\": 2.5, \"joinersActThisRound\": true}",
                _source);

            Assert.That(spec.SpeedStatId, Is.EqualTo("agility"));
            Assert.That(spec.TieBreak, Is.EqualTo(TurnOrderTieBreak.RandomSpread));
            Assert.That(spec.RandomSpread, Is.EqualTo(2.5f));
            Assert.That(spec.JoinersActThisRound, Is.True);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = TurnOrderJson.Parse("{}", _source);

            Assert.That(spec.SpeedStatId, Is.EqualTo(TurnOrderSpec.DefaultSpeedStatId));
            Assert.That(spec.TieBreak, Is.EqualTo(TurnOrderSpec.DefaultTieBreak));
            Assert.That(spec.RandomSpread, Is.EqualTo(TurnOrderSpec.DefaultRandomSpread));
            Assert.That(spec.JoinersActThisRound, Is.EqualTo(TurnOrderSpec.DefaultJoinersActThisRound));
        }

        [Test]
        public void TheReadSpecOrdersParticipants()
        {
            var spec = TurnOrderJson.Parse("{\"speedStatId\": \"agility\", \"tieBreak\": \"Listed\"}", _source);
            var order = new TurnOrder(spec, 7);
            order.Join("slow", new StatSheet(new StatSheetSpec(stats: new[] { new StatSpec("agility", 2f) })));
            order.Join("quick", new StatSheet(new StatSheetSpec(stats: new[] { new StatSpec("agility", 6f) })));

            order.StartRound();

            Assert.That(order.TryNext(out var first), Is.True);
            Assert.That(first, Is.EqualTo("quick"));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(TurnOrderJson.ItemNames, Is.EqualTo(_expectedItemNames));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var spreadWithListed = Reject("{\"tieBreak\": \"Listed\", \"randomSpread\": 1}");
            var negative = Reject("{\"randomSpread\": -1}");
            var unknownTieBreak = Reject("{\"tieBreak\": \"Coin\"}");
            var emptyStat = Reject("{\"speedStatId\": \" \"}");
            var notBool = Reject("{\"joinersActThisRound\": 1}");
            var unknownItem = Reject("{\"speed\": \"agility\"}");

            Assert.That(spreadWithListed.Item, Is.EqualTo("randomSpread"));
            Assert.That(negative.Item, Is.EqualTo("randomSpread"));
            Assert.That(negative.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(unknownTieBreak.Item, Is.EqualTo("tieBreak"));
            Assert.That(emptyStat.Item, Is.EqualTo("speedStatId"));
            Assert.That(notBool.Item, Is.EqualTo("joinersActThisRound"));
            Assert.That(unknownItem.Item, Is.EqualTo("speed"));
            Assert.That(unknownItem.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void TextThatIsNotAnObjectIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => TurnOrderJson.Parse("{", _source));
            Assert.Throws<TuningJsonException>(() => TurnOrderJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => TurnOrderJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => TurnOrderJson.Parse(json, _source));
        }
    }
}
