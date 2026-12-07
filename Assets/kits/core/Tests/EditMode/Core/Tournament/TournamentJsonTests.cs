using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TournamentJsonTests
    {
        private const string _source = "tournament.json";

        private const string _saveSource = "tournament";

        private const string _bastionRound = "{ \"opponentIds\": [ \"robot.bastion\" ], \"stageId\": \"stage.open\" }";

        private static readonly string[] _bastionOnly = { "robot.bastion" };

        private static readonly string[] _swiftOnly = { "robot.swift" };

        private static readonly string[] _swiftPair = { "robot.swift", "robot.swift" };

        private static readonly string[] _wingmanOnly = { "robot.wingman" };

        private static readonly Tournament _two = new Tournament(new[]
        {
            new TournamentRound(_bastionOnly, null, "stage.open", "legs.glide"),
            new TournamentRound(_swiftOnly, null, "stage.pillars"),
        });

        [Test]
        public void EveryItemOfARoundIsRead()
        {
            var tournament = TournamentJson.Parse(
                "{ \"rounds\": [ { \"opponentIds\": [ \"robot.swift\", \"robot.swift\" ], \"allyIds\": [ \"robot.wingman\" ], \"stageId\": \"stage.pillars\", "
                + "\"rewardItemId\": \"legs.glide\" }, " + _bastionRound + " ] }",
                _source,
                TournamentTests.Lookup());

            Assert.That(tournament.Rounds, Has.Count.EqualTo(2));
            Assert.That(tournament.Rounds[0].OpponentIds, Is.EqualTo(_swiftPair));
            Assert.That(tournament.Rounds[0].AllyIds, Is.EqualTo(_wingmanOnly));
            Assert.That(tournament.Rounds[0].StageId, Is.EqualTo("stage.pillars"));
            Assert.That(tournament.Rounds[0].RewardItemId, Is.EqualTo("legs.glide"));
            Assert.That(tournament.Rounds[1].OpponentIds, Is.EqualTo(_bastionOnly));
            Assert.That(tournament.Rounds[1].AllyIds, Is.Empty);
            Assert.That(tournament.Rounds[1].HasReward, Is.False);
        }

        [Test]
        public void TheItemNamesAreTheOnesTheRoundIsBuiltFrom()
        {
            Assert.That(TournamentJson.ItemNames, Is.EqualTo(new List<string> { "rounds" }));
            Assert.That(TournamentJson.RoundItemNames, Is.EqualTo(new List<string> { "opponentIds", "allyIds", "stageId", "rewardItemId" }));
            Assert.That(TournamentJson.SaveItemNames, Is.EqualTo(new List<string> { "version", "cleared" }));
        }

        [Test]
        public void RoundsLeftOutAreTheFallback()
        {
            Assert.That(TournamentJson.Parse("{}", _source, TournamentTests.Lookup(), _two), Is.SameAs(_two));
        }

        [Test]
        public void RoundsLeftOutWithoutAFallbackAreRefused()
        {
            var e = Assert.Throws<TuningJsonException>(() => TournamentJson.Parse("{}", _source, TournamentTests.Lookup()));

            Assert.That(e.Item, Is.EqualTo("rounds"));
        }

        [Test]
        public void AFallbackThatDoesNotFitAsksForRounds()
        {
            var lookup = new TournamentLookup(_ => true, _ => true, id => id == "stage.other", _ => true);

            var e = Assert.Throws<TuningJsonException>(() => TournamentJson.Parse("{}", _source, lookup, _two));

            Assert.That(e.Item, Is.Null);
            Assert.That(e.Message, Does.Contain("write rounds"));
        }

        [TestCase("{ \"rounds\": [] }", "rounds")]
        [TestCase("{ \"rounds\": 1 }", "rounds")]
        [TestCase("{ \"round\": [] }", "round")]
        [TestCase("{ \"rounds\": [ { \"stageId\": \"stage.open\" } ] }", "rounds[0].opponentIds")]
        [TestCase("{ \"rounds\": [ { \"opponentIds\": [], \"stageId\": \"stage.open\" } ] }", "rounds[0].opponentIds")]
        [TestCase("{ \"rounds\": [ { \"opponentIds\": \"robot.bastion\", \"stageId\": \"stage.open\" } ] }", "rounds[0].opponentIds")]
        [TestCase("{ \"rounds\": [ { \"opponentIds\": [ \" \" ], \"stageId\": \"stage.open\" } ] }", "rounds[0].opponentIds")]
        [TestCase("{ \"rounds\": [ { \"opponentIds\": [ \"robot.bastion\", 1 ], \"stageId\": \"stage.open\" } ] }", "rounds[0].opponentIds[1]")]
        [TestCase("{ \"rounds\": [ { \"opponentIds\": [ \"robot.bastion\" ], \"allyIds\": [ \"\" ], \"stageId\": \"stage.open\" } ] }", "rounds[0].allyIds")]
        [TestCase("{ \"rounds\": [ { \"opponentIds\": [ \"robot.bastion\" ] } ] }", "rounds[0].stageId")]
        [TestCase("{ \"rounds\": [ { \"opponentIds\": [ \"robot.bastion\" ], \"stageId\": \"\" } ] }", "rounds[0].stageId")]
        [TestCase("{ \"rounds\": [ " + _bastionRound + ", { \"opponentIds\": [ \"robot.bastion\", \"robot.none\" ], \"stageId\": \"stage.open\" } ] }", "rounds[1].opponentIds[1]")]
        [TestCase("{ \"rounds\": [ { \"opponentIds\": [ \"robot.bastion\" ], \"allyIds\": [ \"robot.none\" ], \"stageId\": \"stage.open\" } ] }", "rounds[0].allyIds[0]")]
        [TestCase("{ \"rounds\": [ { \"opponentIds\": [ \"robot.bastion\" ], \"stageId\": \"stage.none\" } ] }", "rounds[0].stageId")]
        [TestCase("{ \"rounds\": [ { \"opponentIds\": [ \"robot.bastion\" ], \"stageId\": \"stage.open\", \"rewardItemId\": \"legs.none\" } ] }", "rounds[0].rewardItemId")]
        [TestCase("{ \"rounds\": [ { \"opponentIds\": [ \"robot.bastion\" ], \"stageId\": \"stage.open\", \"reward\": \"legs.glide\" } ] }", "rounds[0].reward")]
        public void RoundsThatDoNotFitNameTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TournamentJson.Parse(json, _source, TournamentTests.Lookup()));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void TheSameOpponentMayBeFoughtTwice()
        {
            var tournament = TournamentJson.Parse("{ \"rounds\": [ " + _bastionRound + ", " + _bastionRound + " ] }", _source, TournamentTests.Lookup());

            Assert.That(tournament.Rounds, Has.Count.EqualTo(2));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void WrittenAndReadBackTheProgressIsTheSame(int cleared)
        {
            var text = TournamentJson.Write(new TournamentProgress(_two, cleared));

            var read = TournamentJson.Read(text, _saveSource, _two);

            Assert.That(read.Cleared, Is.EqualTo(cleared));
            Assert.That(read.Tournament, Is.SameAs(_two));
            Assert.That(text, Does.Contain("\"version\": 1"));
        }

        [Test]
        public void SavedThroughTheBundleAndLoadedBackTheProgressIsTheSame()
        {
            var storage = new MemoryStorage();
            var logs = new List<string>();
            var saves = TournamentJson.OpenSaves(storage, BackupSaveSpec.Default, _two, logs.Add);

            TournamentJson.Save(saves, new TournamentProgress(_two, 1));

            Assert.That(storage.Files.ContainsKey(TournamentJson.DefaultSlot), Is.True);
            Assert.That(TournamentJson.TryLoad(saves, _two, out var loaded), Is.True);
            Assert.That(loaded.Cleared, Is.EqualTo(1));
            Assert.That(loaded.Current.OpponentIds, Is.EqualTo(_swiftOnly));
            Assert.That(logs, Is.Empty);
        }

        [Test]
        public void AnotherSlotKeepsItsOwnProgress()
        {
            var saves = TournamentJson.OpenSaves(new MemoryStorage(), BackupSaveSpec.Default, _two, _ => { });

            TournamentJson.Save(saves, new TournamentProgress(_two, 1));
            TournamentJson.Save(saves, new TournamentProgress(_two, 2), "tournament-second");

            Assert.That(TournamentJson.TryLoad(saves, _two, out var first), Is.True);
            Assert.That(TournamentJson.TryLoad(saves, _two, out var second, "tournament-second"), Is.True);
            Assert.That(first.Cleared, Is.EqualTo(1));
            Assert.That(second.IsChampion, Is.True);
        }

        [Test]
        public void NoSaveLoadsNothing()
        {
            var saves = TournamentJson.OpenSaves(new MemoryStorage(), BackupSaveSpec.Default, _two, _ => { });

            Assert.That(TournamentJson.TryLoad(saves, _two, out var progress), Is.False);
            Assert.That(progress, Is.Null);
        }

        [Test]
        public void ABrokenSaveIsLoadedFromThePreviousGeneration()
        {
            var storage = new MemoryStorage();
            var logs = new List<string>();
            var saves = TournamentJson.OpenSaves(storage, BackupSaveSpec.Default, _two, logs.Add);
            TournamentJson.Save(saves, new TournamentProgress(_two, 1));
            TournamentJson.Save(saves, new TournamentProgress(_two, 2));

            storage.Files[TournamentJson.DefaultSlot] = "{";

            Assert.That(TournamentJson.TryLoad(saves, _two, out var loaded), Is.True);
            Assert.That(loaded.Cleared, Is.EqualTo(1));
            Assert.That(logs, Is.Not.Empty);
        }

        [Test]
        public void ASaveBeyondAShorterTournamentIsNotLoaded()
        {
            var storage = new MemoryStorage();
            TournamentJson.Save(TournamentJson.OpenSaves(storage, BackupSaveSpec.Default, _two, _ => { }), new TournamentProgress(_two, 2));
            var shorter = new Tournament(new[] { _two.Rounds[0] });
            var saves = TournamentJson.OpenSaves(storage, BackupSaveSpec.Default, shorter, _ => { });

            Assert.That(TournamentJson.TryLoad(saves, shorter, out var progress), Is.False);
            Assert.That(progress, Is.Null);
        }

        [Test]
        public void AStopWhileWritingKeepsThePreviousProgress()
        {
            var storage = new MemoryStorage();
            TournamentJson.Save(TournamentJson.OpenSaves(storage, BackupSaveSpec.Default, _two, _ => { }), new TournamentProgress(_two, 1));
            var failing = TournamentJson.OpenSaves(new FailingStorage(storage), BackupSaveSpec.Default, _two, _ => { });

            Assert.Throws<InvalidOperationException>(() => TournamentJson.Save(failing, new TournamentProgress(_two, 2)));

            Assert.That(TournamentJson.TryLoad(TournamentJson.OpenSaves(storage, BackupSaveSpec.Default, _two, _ => { }), _two, out var loaded), Is.True);
            Assert.That(loaded.Cleared, Is.EqualTo(1));
        }

        [TestCase("{ \"cleared\": 1 }", "version")]
        [TestCase("{ \"version\": 2, \"cleared\": 1 }", "version")]
        [TestCase("{ \"version\": \"1\", \"cleared\": 1 }", "version")]
        [TestCase("{ \"version\": 1 }", "cleared")]
        [TestCase("{ \"version\": 1, \"cleared\": -1 }", "cleared")]
        [TestCase("{ \"version\": 1, \"cleared\": 3 }", "cleared")]
        [TestCase("{ \"version\": 1, \"cleared\": \"1\" }", "cleared")]
        [TestCase("{ \"version\": 1, \"cleared\": 1, \"money\": 1 }", "money")]
        public void ASaveThatDoesNotFitNamesTheItem(string json, string item)
        {
            var e = Assert.Throws<FormatException>(() => TournamentJson.Read(json, _saveSource, _two));

            Assert.That(e.InnerException, Is.InstanceOf<ServerDataJsonException>());
            Assert.That(((ServerDataJsonException)e.InnerException).Item, Is.EqualTo(item));
            Assert.That(e.Message, Does.Contain(_saveSource));
            Assert.That(TournamentJson.CanRead(json, _two), Is.False);
        }

        [TestCase("{")]
        [TestCase("[]")]
        [TestCase("")]
        public void ASaveThatIsNotAnObjectIsRefused(string json)
        {
            Assert.Throws<FormatException>(() => TournamentJson.Read(json, _saveSource, _two));
            Assert.That(TournamentJson.CanRead(json, _two), Is.False);
        }

        [Test]
        public void MissingArgumentsAreRefused()
        {
            var saves = TournamentJson.OpenSaves(new MemoryStorage(), BackupSaveSpec.Default, _two, _ => { });

            Assert.Throws<ArgumentNullException>(() => TournamentJson.Parse("{}", _source, null));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.Parse(null, _source, TournamentTests.Lookup()));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.Write(null));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.Read(null, _saveSource, _two));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.Read("{}", _saveSource, null));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.OpenSaves(new MemoryStorage(), BackupSaveSpec.Default, null, _ => { }));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.Save(null, new TournamentProgress(_two)));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.Save(saves, null));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.TryLoad(null, _two, out _));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.TryLoad(saves, null, out _));
            Assert.Throws<ArgumentException>(() => TournamentJson.Save(saves, new TournamentProgress(_two), "game.tournament"));
            Assert.That(TournamentJson.CanRead(null, _two), Is.False);
        }

        private sealed class MemoryStorage : ISaveStorage
        {
            public Dictionary<string, string> Files { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

            public bool TryRead(string slot, out string text)
            {
                return Files.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                Files[slot] = text;
            }

            public void Delete(string slot)
            {
                Files.Remove(slot);
            }
        }

        // 書き込みの途中で止まったときを、書けないストレージで作る。
        private sealed class FailingStorage : ISaveStorage
        {
            private readonly MemoryStorage _inner;

            public FailingStorage(MemoryStorage inner)
            {
                _inner = inner;
            }

            public bool TryRead(string slot, out string text)
            {
                return _inner.TryRead(slot, out text);
            }

            public void Write(string slot, string text)
            {
                throw new InvalidOperationException("the storage stopped before '" + slot + "' was written");
            }

            public void Delete(string slot)
            {
                throw new InvalidOperationException("the storage stopped before '" + slot + "' was deleted");
            }
        }
    }
}
