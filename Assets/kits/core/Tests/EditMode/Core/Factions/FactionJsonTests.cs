using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FactionJsonTests
    {
        private const string _source = "factions.json";

        private const string _factions =
            "\"factions\": [{\"id\": \"player\", \"nameKey\": \"faction.player\"}, {\"id\": \"bandits\"}, {\"id\": \"wildlife\"}]";

        private static readonly string[] _expectedItemNames = { "factions", "relations", "unlistedRelation", "symmetric" };
        private static readonly string[] _expectedFactionItemNames = { "id", "nameKey" };
        private static readonly string[] _expectedRelationItemNames = { "from", "to", "relation" };

        [Test]
        public void ReadsEveryItem()
        {
            var table = FactionJson.Parse(
                "{" + _factions + ", \"relations\": ["
                + "{\"from\": \"player\", \"to\": \"bandits\", \"relation\": \"Hostile\"},"
                + " {\"from\": \"wildlife\", \"to\": \"player\", \"relation\": \"Friendly\"}],"
                + " \"unlistedRelation\": \"Hostile\", \"symmetric\": false}",
                _source);

            Assert.That(table.Factions.Count, Is.EqualTo(3));
            Assert.That(table.Factions[0].Id, Is.EqualTo("player"));
            Assert.That(table.Factions[0].NameKey, Is.EqualTo("faction.player"));
            Assert.That(table.Factions[1].NameKey, Is.EqualTo(string.Empty));
            Assert.That(table.Relations.Count, Is.EqualTo(2));
            Assert.That(table.Relations[0].From, Is.EqualTo("player"));
            Assert.That(table.Relations[0].To, Is.EqualTo("bandits"));
            Assert.That(table.Relations[0].Relation, Is.EqualTo(FactionRelation.Hostile));
            Assert.That(table.UnlistedRelation, Is.EqualTo(FactionRelation.Hostile));
            Assert.That(table.Symmetric, Is.False);

            Assert.That(table.Relation("player", "bandits"), Is.EqualTo(FactionRelation.Hostile));
            Assert.That(table.Relation("wildlife", "player"), Is.EqualTo(FactionRelation.Friendly));
            Assert.That(table.Relation("player", "wildlife"), Is.EqualTo(FactionRelation.Hostile));
            Assert.That(table.Relation("bandits", "player"), Is.EqualTo(FactionRelation.Hostile));
            Assert.That(table.Relation("bandits", "bandits"), Is.EqualTo(FactionRelation.Friendly));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = FactionJson.Parse("{}", _source);
            Assert.That(empty.Factions, Is.Empty);
            Assert.That(empty.Relations, Is.Empty);
            Assert.That(empty.UnlistedRelation, Is.EqualTo(FactionRelation.Neutral));
            Assert.That(empty.Symmetric, Is.True);

            var table = FactionJson.Parse(
                "{" + _factions + ", \"relations\": [{\"from\": \"player\", \"to\": \"bandits\", \"relation\": \"Hostile\"}]}", _source);
            Assert.That(table.Relation("bandits", "player"), Is.EqualTo(FactionRelation.Hostile));
            Assert.That(table.Relation("player", "wildlife"), Is.EqualTo(FactionRelation.Neutral));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(FactionJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(FactionJson.FactionItemNames, Is.EqualTo(_expectedFactionItemNames));
            Assert.That(FactionJson.RelationItemNames, Is.EqualTo(_expectedRelationItemNames));
            Assert.That(FactionJson.ResourcePath, Is.EqualTo("Tuning/factions"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var noId = Reject("{\"factions\": [{\"nameKey\": \"faction.player\"}]}");
            var blankId = Reject("{\"factions\": [{\"id\": \" \"}]}");
            var twiceFaction = Reject("{\"factions\": [{\"id\": \"player\"}, {\"id\": \"player\"}]}");
            var unknownFactionItem = Reject("{\"factions\": [{\"id\": \"player\", \"color\": \"red\"}]}");
            var noFrom = Reject("{" + _factions + ", \"relations\": [{\"to\": \"bandits\", \"relation\": \"Hostile\"}]}");
            var noTo = Reject("{" + _factions + ", \"relations\": [{\"from\": \"player\", \"relation\": \"Hostile\"}]}");
            var noRelation = Reject("{" + _factions + ", \"relations\": [{\"from\": \"player\", \"to\": \"bandits\"}]}");
            var badRelation = Reject("{" + _factions + ", \"relations\": [{\"from\": \"player\", \"to\": \"bandits\", \"relation\": \"Enemy\"}]}");
            var numberRelation = Reject("{" + _factions + ", \"relations\": [{\"from\": \"player\", \"to\": \"bandits\", \"relation\": \"0\"}]}");
            var self = Reject("{" + _factions + ", \"relations\": [{\"from\": \"player\", \"to\": \"player\", \"relation\": \"Hostile\"}]}");
            var unknownFaction = Reject("{" + _factions + ", \"relations\": [{\"from\": \"player\", \"to\": \"pirates\", \"relation\": \"Hostile\"}]}");
            var bothOrders = Reject(
                "{" + _factions + ", \"relations\": [{\"from\": \"player\", \"to\": \"bandits\", \"relation\": \"Hostile\"},"
                + " {\"from\": \"bandits\", \"to\": \"player\", \"relation\": \"Neutral\"}]}");
            var badUnlisted = Reject("{\"unlistedRelation\": \"Ally\"}");
            var badSymmetric = Reject("{\"symmetric\": \"yes\"}");
            var unknownTop = Reject("{\"teams\": []}");

            Assert.That(noId.Item, Is.EqualTo("factions[0].id"));
            Assert.That(blankId.Item, Is.EqualTo("factions[0].id"));
            Assert.That(twiceFaction.Item, Is.EqualTo("factions"));
            Assert.That(unknownFactionItem.Item, Is.EqualTo("factions[0].color"));
            Assert.That(noFrom.Item, Is.EqualTo("relations[0].from"));
            Assert.That(noTo.Item, Is.EqualTo("relations[0].to"));
            Assert.That(noRelation.Item, Is.EqualTo("relations[0].relation"));
            Assert.That(badRelation.Item, Is.EqualTo("relations[0].relation"));
            Assert.That(numberRelation.Item, Is.EqualTo("relations[0].relation"));
            Assert.That(self.Item, Is.EqualTo("relations[0].to"));
            Assert.That(unknownFaction.Item, Is.EqualTo("relations"));
            Assert.That(bothOrders.Item, Is.EqualTo("relations"));
            Assert.That(badUnlisted.Item, Is.EqualTo("unlistedRelation"));
            Assert.That(badSymmetric.Item, Is.EqualTo("symmetric"));
            Assert.That(unknownTop.Item, Is.EqualTo("teams"));
        }

        [Test]
        public void ADirectedTableAcceptsBothOrders()
        {
            var table = FactionJson.Parse(
                "{" + _factions + ", \"symmetric\": false, \"relations\": [{\"from\": \"player\", \"to\": \"bandits\", \"relation\": \"Hostile\"},"
                + " {\"from\": \"bandits\", \"to\": \"player\", \"relation\": \"Neutral\"}]}",
                _source);

            Assert.That(table.Relation("player", "bandits"), Is.EqualTo(FactionRelation.Hostile));
            Assert.That(table.Relation("bandits", "player"), Is.EqualTo(FactionRelation.Neutral));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => FactionJson.Parse("{\"factions\": [", _source));
            Assert.Throws<TuningJsonException>(() => FactionJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => FactionJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => FactionJson.Parse(json, _source));
        }
    }
}
