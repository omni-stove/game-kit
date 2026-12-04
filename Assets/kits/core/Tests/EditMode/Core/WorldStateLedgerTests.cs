using System;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class WorldStateLedgerTests
    {
        private const string _sample =
            "{'version':1,'entries':["
            + "{'scene':'castle','id':'chest-2','state':'taken'},"
            + "{'scene':'castle','id':'door-1','state':'open'},"
            + "{'scene':'forest','id':'wolf-7','state':'defeated'}]}";

        private static readonly string[] _sampleEntries = { "castle/chest-2=taken", "castle/door-1=open", "forest/wolf-7=defeated" };
        private static readonly string[] _castleEntries = { "castle/chest-2=taken", "castle/door-1=open" };
        private static readonly string[] _forestEntries = { "forest/wolf-7=defeated" };

        [Test]
        public void TheDefaultSlotAndVersionsAreFixed()
        {
            Assert.That(WorldStateLedger.DefaultSlot, Is.EqualTo("world-state"));
            Assert.That(WorldStateLedger.CurrentVersion, Is.EqualTo(1));
            Assert.That(WorldStateLedger.OldestReadableVersion, Is.EqualTo(1));
        }

        [Test]
        public void ANewLedgerHasNoEntries()
        {
            var ledger = new WorldStateLedger();

            Assert.That(ledger.Count, Is.EqualTo(0));
            Assert.That(ledger.Entries, Is.Empty);
            Assert.That(ledger.TryGet("castle", "door-1", out var state), Is.False);
            Assert.That(state, Is.Null);
            Assert.That(ledger.ToJson(), Is.EqualTo("{\"version\":1,\"entries\":[]}"));
        }

        [Test]
        public void KeepsTheStateOfEachSceneAndObject()
        {
            var ledger = Sample();

            Assert.That(ledger.Count, Is.EqualTo(3));
            Assert.That(ledger.TryGet("castle", "door-1", out var door), Is.True);
            Assert.That(door, Is.EqualTo("open"));
            Assert.That(ledger.TryGet("forest", "wolf-7", out var wolf), Is.True);
            Assert.That(wolf, Is.EqualTo("defeated"));
            Assert.That(ledger.TryGet("forest", "door-1", out _), Is.False, "the same object id in another scene is another object");
        }

        [Test]
        public void SettingAgainReplacesTheState()
        {
            var ledger = new WorldStateLedger();
            ledger.Set("castle", "door-1", "open");
            ledger.Set("castle", "door-1", "locked");

            Assert.That(ledger.Count, Is.EqualTo(1));
            Assert.That(ledger.TryGet("castle", "door-1", out var state), Is.True);
            Assert.That(state, Is.EqualTo("locked"));
        }

        [Test]
        public void ListsEntriesInOrdinalOrderOfSceneThenObject()
        {
            Assert.That(Sample().Entries.Select(e => e.ToString()), Is.EqualTo(_sampleEntries));
            Assert.That(Sample().InScene("castle").Select(e => e.ToString()), Is.EqualTo(_castleEntries));
            Assert.That(Sample().InScene("forest").Select(e => e.ToString()), Is.EqualTo(_forestEntries));
            Assert.That(Sample().InScene("cave"), Is.Empty);
        }

        [Test]
        public void RemovingDropsOnlyThatObject()
        {
            var ledger = Sample();

            Assert.That(ledger.Remove("castle", "door-1"), Is.True);
            Assert.That(ledger.Remove("castle", "door-1"), Is.False);
            Assert.That(ledger.Remove("cave", "door-1"), Is.False);
            Assert.That(ledger.Count, Is.EqualTo(2));
            Assert.That(ledger.TryGet("castle", "chest-2", out _), Is.True);
        }

        [Test]
        public void RemovingTheLastObjectOfASceneLeavesNoSceneInTheJson()
        {
            var ledger = new WorldStateLedger();
            ledger.Set("cave", "bat-1", "defeated");
            ledger.Remove("cave", "bat-1");

            Assert.That(ledger.ToJson(), Is.EqualTo("{\"version\":1,\"entries\":[]}"));
        }

        [Test]
        public void ClearingASceneLeavesTheOtherScenes()
        {
            var ledger = Sample();

            Assert.That(ledger.ClearScene("castle"), Is.EqualTo(2));
            Assert.That(ledger.ClearScene("castle"), Is.EqualTo(0));
            Assert.That(ledger.Entries.Select(e => e.ToString()), Is.EqualTo(_forestEntries));
        }

        [Test]
        public void ClearingEmptiesTheSameLedger()
        {
            var ledger = Sample();
            ledger.Clear();

            Assert.That(ledger.Count, Is.EqualTo(0));
            ledger.Set("castle", "door-1", "open");
            Assert.That(ledger.Count, Is.EqualTo(1));
        }

        [Test]
        public void WritesVersionFirstOnOneLineInOrder()
        {
            Assert.That(Sample().ToJson(), Is.EqualTo(Json(_sample)));
        }

        [Test]
        public void RoundTripsThroughJson()
        {
            var json = Sample().ToJson();
            var loaded = WorldStateLedger.FromJson(json);

            Assert.That(loaded.Entries.Select(e => e.ToString()), Is.EqualTo(_sampleEntries));
            Assert.That(loaded.ToJson(), Is.EqualTo(json));
        }

        [Test]
        public void RoundTripsAwkwardStrings()
        {
            var ledger = new WorldStateLedger();
            ledger.Set("城 \"quoted\" \\ back/slash", "改行\nタブ\t制御\u0001絵文字😀", "状態:{}[],");

            var loaded = WorldStateLedger.FromJson(ledger.ToJson());

            Assert.That(loaded.TryGet("城 \"quoted\" \\ back/slash", "改行\nタブ\t制御\u0001絵文字😀", out var state), Is.True);
            Assert.That(state, Is.EqualTo("状態:{}[],"));
        }

        [Test]
        public void ReadsEntriesWrittenInAnyOrder()
        {
            var loaded = WorldStateLedger.FromJson(Json(
                "{'entries':[{'state':'defeated','id':'wolf-7','scene':'forest'},{'scene':'castle','id':'door-1','state':'open'}],'version':1}"));

            Assert.That(loaded.Count, Is.EqualTo(2));
            Assert.That(loaded.Entries[0].ToString(), Is.EqualTo("castle/door-1=open"));
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(-1)]
        [TestCase(99)]
        public void RejectsUnknownVersions(int version)
        {
            var json = Json(_sample.Replace("'version':1", "'version':" + version, StringComparison.Ordinal));

            var e = Assert.Throws<FormatException>(() => WorldStateLedger.FromJson(json));
            Assert.That(e.Message, Does.StartWith("unsupported world state version " + version));
        }

        [Test]
        public void ChecksTheVersionBeforeTheOtherKeys()
        {
            var e = Assert.Throws<FormatException>(() => WorldStateLedger.FromJson(Json("{'version':2,'objects':{}}")));

            Assert.That(e.Message, Is.EqualTo("unsupported world state version 2 (expected 1 to 1)"));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("{")]
        [TestCase("[]")]
        [TestCase("'text'")]
        [TestCase("{}")]
        [TestCase("{'version':'1','entries':[]}")]
        [TestCase("{'version':1}")]
        [TestCase("{'version':1,'entries':{}}")]
        [TestCase("{'version':1,'entries':['door-1']}")]
        [TestCase("{'version':1,'entries':[],'extra':0}")]
        [TestCase("{'version':1,'entries':[{'scene':'castle','id':'door-1'}]}")]
        [TestCase("{'version':1,'entries':[{'scene':'castle','id':'door-1','state':1}]}")]
        [TestCase("{'version':1,'entries':[{'scene':'castle','id':'door-1','state':'open','extra':''}]}")]
        [TestCase("{'version':1,'entries':[{'scene':'','id':'door-1','state':'open'}]}")]
        [TestCase("{'version':1,'entries':[{'scene':'castle','id':' ','state':'open'}]}")]
        [TestCase("{'version':1,'entries':[{'scene':'castle','id':'door-1','state':''}]}")]
        [TestCase("{'version':1,'entries':[{'scene':'castle','id':'door-1','state':'open'},{'scene':'castle','id':'door-1','state':'locked'}]}")]
        [TestCase("{'version':1,'entries':[]} x")]
        public void RejectsBrokenJson(string text)
        {
            Assert.Throws<FormatException>(() => WorldStateLedger.FromJson(Json(text)));
        }

        [Test]
        public void RejectsADuplicateEntryWithItsKey()
        {
            var json = Json("{'version':1,'entries':[{'scene':'castle','id':'door-1','state':'open'},{'scene':'castle','id':'door-1','state':'locked'}]}");

            var e = Assert.Throws<FormatException>(() => WorldStateLedger.FromJson(json));
            Assert.That(e.Message, Is.EqualTo("invalid save data: 'castle/door-1' is recorded twice"));
        }

        [Test]
        public void RejectsNullJson()
        {
            Assert.Throws<ArgumentNullException>(() => WorldStateLedger.FromJson(null));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void RejectsMissingIds(string id)
        {
            var ledger = new WorldStateLedger();

            Assert.Throws(Is.InstanceOf<ArgumentException>(), () => ledger.Set(id, "door-1", "open"));
            Assert.Throws(Is.InstanceOf<ArgumentException>(), () => ledger.Set("castle", id, "open"));
            Assert.Throws(Is.InstanceOf<ArgumentException>(), () => ledger.TryGet("castle", id, out _));
            Assert.Throws(Is.InstanceOf<ArgumentException>(), () => ledger.Remove(id, "door-1"));
            Assert.Throws(Is.InstanceOf<ArgumentException>(), () => ledger.ClearScene(id));
            Assert.That(ledger.Count, Is.EqualTo(0));
        }

        [Test]
        public void RejectsAnEmptyState()
        {
            var ledger = new WorldStateLedger();

            Assert.Throws<ArgumentNullException>(() => ledger.Set("castle", "door-1", null));
            Assert.Throws<ArgumentException>(() => ledger.Set("castle", "door-1", string.Empty));
            Assert.That(ledger.Count, Is.EqualTo(0));
        }

        private static WorldStateLedger Sample()
        {
            var ledger = new WorldStateLedger();
            ledger.Set("forest", "wolf-7", "defeated");
            ledger.Set("castle", "door-1", "open");
            ledger.Set("castle", "chest-2", "taken");
            return ledger;
        }

        private static string Json(string text)
        {
            return text.Replace('\'', '"');
        }
    }
}
