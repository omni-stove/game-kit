using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FactionTableTests
    {
        private static readonly FactionSpec[] _factions =
        {
            new FactionSpec("player"),
            new FactionSpec("guards"),
            new FactionSpec("bandits"),
            new FactionSpec("wildlife"),
        };

        [TestCase("player", "bandits", FactionRelation.Hostile)]
        [TestCase("player", "guards", FactionRelation.Friendly)]
        [TestCase("guards", "bandits", FactionRelation.Hostile)]
        public void AListedPairHasItsRelation(string from, string to, FactionRelation expected)
        {
            var table = Symmetric();

            Assert.That(table.Relation(from, to), Is.EqualTo(expected));
            Assert.That(table.TryGetRelation(from, to, out var relation), Is.True);
            Assert.That(relation, Is.EqualTo(expected));
        }

        [TestCase("player", "wildlife")]
        [TestCase("bandits", "wildlife")]
        public void AnUnlistedPairHasTheUnlistedRelation(string from, string to)
        {
            Assert.That(Symmetric().Relation(from, to), Is.EqualTo(FactionRelation.Neutral));

            var hostileByDefault = new FactionTable(_factions, Array.Empty<FactionRelationRule>(), FactionRelation.Hostile);
            Assert.That(hostileByDefault.UnlistedRelation, Is.EqualTo(FactionRelation.Hostile));
            Assert.That(hostileByDefault.Relation(from, to), Is.EqualTo(FactionRelation.Hostile));
        }

        [TestCase("player")]
        [TestCase("bandits")]
        [TestCase("wildlife")]
        public void AFactionIsAlwaysFriendlyToItself(string id)
        {
            var hostileByDefault = new FactionTable(_factions, null, FactionRelation.Hostile);

            Assert.That(hostileByDefault.Relation(id, id), Is.EqualTo(FactionRelation.Friendly));
            Assert.That(hostileByDefault.IsFriendly(id, id), Is.True);
            Assert.That(Directed().Relation(id, id), Is.EqualTo(FactionRelation.Friendly));
        }

        [TestCase("player", "bandits")]
        [TestCase("player", "guards")]
        [TestCase("guards", "bandits")]
        [TestCase("player", "wildlife")]
        public void ASymmetricTableGivesTheSameRelationInBothOrders(string a, string b)
        {
            var table = Symmetric();

            Assert.That(table.Symmetric, Is.True);
            Assert.That(table.Relation(b, a), Is.EqualTo(table.Relation(a, b)));
        }

        [Test]
        public void ADirectedTableReadsEachOrderOnItsOwn()
        {
            var table = Directed();

            Assert.That(table.Symmetric, Is.False);
            Assert.That(table.Relation("wildlife", "player"), Is.EqualTo(FactionRelation.Hostile));
            Assert.That(table.Relation("player", "wildlife"), Is.EqualTo(FactionRelation.Neutral));
            Assert.That(table.Relation("player", "guards"), Is.EqualTo(FactionRelation.Friendly));
            Assert.That(table.Relation("guards", "player"), Is.EqualTo(FactionRelation.Hostile));
        }

        [Test]
        public void TheQuestionsMatchTheRelation()
        {
            var table = Symmetric();

            Assert.That(table.IsHostile("player", "bandits"), Is.True);
            Assert.That(table.IsFriendly("player", "bandits"), Is.False);
            Assert.That(table.IsFriendly("player", "guards"), Is.True);
            Assert.That(table.IsNeutral("player", "wildlife"), Is.True);
            Assert.That(table.IsHostile("player", "wildlife"), Is.False);
        }

        [TestCase("player", "pirates", "to")]
        [TestCase("pirates", "player", "from")]
        [TestCase(null, "player", "from")]
        [TestCase("Player", "player", "from")]
        public void AnUnknownFactionIsRefused(string from, string to, string paramName)
        {
            var table = Symmetric();

            var e = Assert.Throws<ArgumentException>(() => table.Relation(from, to));
            Assert.That(e.ParamName, Is.EqualTo(paramName));
            Assert.That(table.TryGetRelation(from, to, out var relation), Is.False);
            Assert.That(relation, Is.EqualTo(FactionRelation.Neutral));
        }

        [Test]
        public void FactionsAreFoundById()
        {
            var table = new FactionTable(new[] { new FactionSpec(" player ", " faction.player ") });

            Assert.That(table.Contains("player"), Is.True);
            Assert.That(table.Contains("Player"), Is.False);
            Assert.That(table.Contains(null), Is.False);
            Assert.That(table.Find("player").NameKey, Is.EqualTo("faction.player"));
            Assert.That(table.Find("missing"), Is.Null);
            Assert.That(new FactionSpec("player").NameKey, Is.EqualTo(string.Empty));
        }

        [Test]
        public void TheDefaultTableIsEmptyAndSymmetric()
        {
            Assert.That(FactionTable.Default.Factions, Is.Empty);
            Assert.That(FactionTable.Default.Relations, Is.Empty);
            Assert.That(FactionTable.Default.UnlistedRelation, Is.EqualTo(FactionRelation.Neutral));
            Assert.That(FactionTable.Default.Symmetric, Is.True);
        }

        [Test]
        public void TheTableRefusesBadRules()
        {
            Assert.Throws<ArgumentException>(() => new FactionSpec(" "));
            Assert.Throws<ArgumentException>(() => new FactionRelationRule("player", " player ", FactionRelation.Hostile));
            Assert.Throws<ArgumentException>(() => new FactionRelationRule(null, "bandits", FactionRelation.Hostile));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FactionRelationRule("player", "bandits", (FactionRelation)42));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FactionTable(_factions, null, (FactionRelation)42));

            Assert.Throws<ArgumentException>(() => new FactionTable(new[] { new FactionSpec("player"), new FactionSpec("player") }));
            Assert.Throws<ArgumentException>(() => new FactionTable(new FactionSpec[] { null }));

            var unknown = Assert.Throws<ArgumentException>(() => new FactionTable(
                _factions, new[] { new FactionRelationRule("player", "pirates", FactionRelation.Hostile) }));
            Assert.That(unknown.ParamName, Is.EqualTo("relations"));

            Assert.Throws<ArgumentException>(() => new FactionTable(_factions, new FactionRelationRule[] { null }));
        }

        [Test]
        public void ASymmetricTableRefusesAPairWrittenInBothOrders()
        {
            var both = new[]
            {
                new FactionRelationRule("player", "bandits", FactionRelation.Hostile),
                new FactionRelationRule("bandits", "player", FactionRelation.Hostile),
            };

            var e = Assert.Throws<ArgumentException>(() => new FactionTable(_factions, both));
            Assert.That(e.ParamName, Is.EqualTo("relations"));

            var directed = new FactionTable(_factions, both, symmetric: false);
            Assert.That(directed.Relations.Count, Is.EqualTo(2));
        }

        [Test]
        public void ADirectedTableRefusesTheSameOrderTwice()
        {
            var twice = new[]
            {
                new FactionRelationRule("player", "bandits", FactionRelation.Hostile),
                new FactionRelationRule("player", "bandits", FactionRelation.Neutral),
            };

            var e = Assert.Throws<ArgumentException>(() => new FactionTable(_factions, twice, symmetric: false));
            Assert.That(e.ParamName, Is.EqualTo("relations"));
        }

        private static FactionTable Symmetric()
        {
            return new FactionTable(
                _factions,
                new[]
                {
                    new FactionRelationRule("player", "bandits", FactionRelation.Hostile),
                    new FactionRelationRule("guards", "player", FactionRelation.Friendly),
                    new FactionRelationRule("bandits", "guards", FactionRelation.Hostile),
                });
        }

        private static FactionTable Directed()
        {
            return new FactionTable(
                _factions,
                new[]
                {
                    new FactionRelationRule("wildlife", "player", FactionRelation.Hostile),
                    new FactionRelationRule("player", "guards", FactionRelation.Friendly),
                    new FactionRelationRule("guards", "player", FactionRelation.Hostile),
                },
                FactionRelation.Neutral,
                symmetric: false);
        }
    }
}
