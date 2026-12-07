using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TournamentJsonTests
    {
        private const string _source = "tournament.json";

        private const string _saveSource = "arena-tournament";

        private const string _bastionRound = "{ \"robotId\": \"robot.bastion\", \"stageId\": \"stage.open\" }";

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _swift = { RobotCatalog.SwiftId };

        private static readonly string[] _bastion = { RobotCatalog.BastionId };

        private static readonly string[] _bastionAndSwift = { RobotCatalog.BastionId, RobotCatalog.SwiftId };

        private static readonly Tournament _two = new Tournament(new[]
        {
            new TournamentRound(RobotCatalog.BastionId, StageSpec.OpenId, PartCatalog.GlideLegsId),
            new TournamentRound(RobotCatalog.SwiftId, StageSpec.PillarsId),
        });

        [Test]
        public void EveryItemOfARoundIsRead()
        {
            var tournament = TournamentJson.Parse(
                "{ \"rounds\": [ { \"robotId\": \"robot.swift\", \"stageId\": \"stage.pillars\", \"rewardPartId\": \"legs.glide\" }, " + _bastionRound + " ] }",
                _source,
                Content.Default);

            Assert.That(tournament.Rounds, Has.Count.EqualTo(2));
            Assert.That(tournament.Rounds[0].Opponents, Is.EqualTo(_swift), "robotId still reads as a single opponent");
            Assert.That(tournament.Rounds[0].Allies, Is.Empty);
            Assert.That(tournament.Rounds[0].StageId, Is.EqualTo(StageSpec.PillarsId));
            Assert.That(tournament.Rounds[0].RewardPartId, Is.EqualTo(PartCatalog.GlideLegsId));
            Assert.That(tournament.Rounds[1].Opponents, Is.EqualTo(_bastion));
            Assert.That(tournament.Rounds[1].HasReward, Is.False);
        }

        [Test]
        public void ARoundReadsItsOpponentsAndAllies()
        {
            var tournament = TournamentJson.Parse(
                "{ \"rounds\": [ { \"opponents\": [\"robot.bastion\", \"robot.swift\"], \"allies\": [\"robot.swift\"], \"stageId\": \"stage.crossfire\" }, "
                    + "{ \"robotId\": \"robot.swift\", \"allies\": [\"robot.bastion\"], \"stageId\": \"stage.crossfire\" } ] }",
                _source,
                Content.Default);

            Assert.That(tournament.Rounds[0].Opponents, Is.EqualTo(_bastionAndSwift));
            Assert.That(tournament.Rounds[0].Allies, Is.EqualTo(_swift));
            Assert.That(tournament.Rounds[0].PlayerTeamSize, Is.EqualTo(2));
            Assert.That(tournament.Rounds[1].Opponents, Is.EqualTo(_swift));
            Assert.That(tournament.Rounds[1].Allies, Is.EqualTo(_bastion), "robotId takes allies too");
        }

        [Test]
        public void RoundsLeftOutAreTheBuiltInTournament()
        {
            Assert.That(TournamentJson.Parse("{}", _source, Content.Default), Is.SameAs(Tournament.Default));
        }

        [Test]
        public void TheBuiltInTournamentNeedsTheBuiltInRobotsStagesAndParts()
        {
            var content = new Content(
                Spec.Default, PartCatalog.Default, RobotCatalog.Default, new[] { new StageSpec("stage.other", null, 40f, 40f, new[] { new Vector2(0f, -12f), new Vector2(0f, 12f) }) });

            var e = Assert.Throws<TuningJsonException>(() => TournamentJson.Parse("{}", _source, content));

            Assert.That(e.Item, Is.Null);
            Assert.That(e.Message, Does.Contain("write rounds"));
        }

        [TestCase("{ \"rounds\": [] }", "rounds")]
        [TestCase("{ \"rounds\": 1 }", "rounds")]
        [TestCase("{ \"round\": [] }", "round")]
        [TestCase("{ \"rounds\": [ { \"stageId\": \"stage.open\" } ] }", "rounds[0].robotId")]
        [TestCase("{ \"rounds\": [ { \"robotId\": \"robot.bastion\" } ] }", "rounds[0].stageId")]
        [TestCase("{ \"rounds\": [ { \"robotId\": \" \", \"stageId\": \"stage.open\" } ] }", "rounds[0].robotId")]
        [TestCase("{ \"rounds\": [ { \"robotId\": \"robot.bastion\", \"stageId\": \"\" } ] }", "rounds[0].stageId")]
        [TestCase("{ \"rounds\": [ { \"robotId\": 1, \"stageId\": \"stage.open\" } ] }", "rounds[0].robotId")]
        [TestCase("{ \"rounds\": [ " + _bastionRound + ", { \"robotId\": \"robot.none\", \"stageId\": \"stage.open\" } ] }", "rounds[1].robotId")]
        [TestCase("{ \"rounds\": [ { \"robotId\": \"robot.bastion\", \"stageId\": \"stage.none\" } ] }", "rounds[0].stageId")]
        [TestCase("{ \"rounds\": [ { \"robotId\": \"robot.bastion\", \"stageId\": \"stage.open\", \"rewardPartId\": \"legs.none\" } ] }", "rounds[0].rewardPartId")]
        [TestCase("{ \"rounds\": [ { \"robotId\": \"robot.bastion\", \"stageId\": \"stage.open\", \"reward\": \"legs.glide\" } ] }", "rounds[0].reward")]
        [TestCase("{ \"rounds\": [ { \"robotId\": \"robot.bastion\", \"opponents\": [\"robot.swift\"], \"stageId\": \"stage.open\" } ] }", "rounds[0].opponents")]
        [TestCase("{ \"rounds\": [ { \"opponents\": [], \"stageId\": \"stage.open\" } ] }", "rounds[0].opponents")]
        [TestCase("{ \"rounds\": [ { \"opponents\": [\"robot.bastion\", \" \"], \"stageId\": \"stage.crossfire\" } ] }", "rounds[0].opponents")]
        [TestCase("{ \"rounds\": [ { \"opponents\": [\"robot.bastion\", 1], \"stageId\": \"stage.crossfire\" } ] }", "rounds[0].opponents[1]")]
        [TestCase("{ \"rounds\": [ { \"opponents\": [\"robot.bastion\", \"robot.none\"], \"stageId\": \"stage.crossfire\" } ] }", "rounds[0].opponents[1]")]
        [TestCase("{ \"rounds\": [ { \"robotId\": \"robot.bastion\", \"allies\": [\"robot.none\"], \"stageId\": \"stage.crossfire\" } ] }", "rounds[0].allies[0]")]
        [TestCase("{ \"rounds\": [ { \"robotId\": \"robot.bastion\", \"allies\": \"robot.swift\", \"stageId\": \"stage.crossfire\" } ] }", "rounds[0].allies")]
        [TestCase("{ \"rounds\": [ { \"opponents\": [\"robot.bastion\", \"robot.swift\"], \"stageId\": \"stage.open\" } ] }", "rounds[0].stageId")]
        [TestCase("{ \"rounds\": [ { \"robotId\": \"robot.bastion\", \"allies\": [\"robot.swift\"], \"stageId\": \"stage.open\" } ] }", "rounds[0].stageId")]
        public void RoundsThatDoNotFitNameTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TournamentJson.Parse(json, _source, Content.Default));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void TheSameOpponentMayBeFoughtTwice()
        {
            var tournament = TournamentJson.Parse("{ \"rounds\": [ " + _bastionRound + ", " + _bastionRound + " ] }", _source, Content.Default);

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
            Assert.That(logs, Is.Empty);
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
        public void TheWonRewardAndTheProgressAreSavedAndLoadedTogether()
        {
            var storage = new MemoryStorage();
            var partsSaves = OwnedPartsJson.OpenSaves(storage, BackupSaveSpec.Default, PartCatalog.Default, _ => { });
            var progressSaves = TournamentJson.OpenSaves(storage, BackupSaveSpec.Default, _two, _ => { });
            var result = new TournamentProgress(_two).Win(OwnedParts.Starter);

            TournamentJson.SaveResult(partsSaves, progressSaves, result);

            Assert.That(OwnedPartsJson.TryLoad(partsSaves, PartCatalog.Default, out var owned), Is.True);
            Assert.That(owned.Owns(PartCatalog.GlideLegsId), Is.True);
            Assert.That(TournamentJson.TryLoad(progressSaves, _two, out var progress), Is.True);
            Assert.That(progress.Cleared, Is.EqualTo(1));
            Assert.That(progress.Current.Opponents[0], Is.EqualTo(RobotCatalog.SwiftId));
        }

        [Test]
        public void AStopBeforeTheProgressIsWrittenKeepsTheRewardAndRetriesTheRound()
        {
            var storage = new MemoryStorage();
            var partsSaves = OwnedPartsJson.OpenSaves(storage, BackupSaveSpec.Default, PartCatalog.Default, _ => { });
            var progressSaves = TournamentJson.OpenSaves(new FailingStorage(storage), BackupSaveSpec.Default, _two, _ => { });
            var result = new TournamentProgress(_two).Win(OwnedParts.Starter);

            Assert.Throws<InvalidOperationException>(() => TournamentJson.SaveResult(partsSaves, progressSaves, result));

            Assert.That(OwnedPartsJson.TryLoad(partsSaves, PartCatalog.Default, out var owned), Is.True);
            Assert.That(owned.Owns(PartCatalog.GlideLegsId), Is.True);
            Assert.That(TournamentJson.TryLoad(TournamentJson.OpenSaves(storage, BackupSaveSpec.Default, _two, _ => { }), _two, out _), Is.False);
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
            var result = new TournamentProgress(_two).Win(OwnedParts.Starter);

            Assert.Throws<ArgumentNullException>(() => TournamentJson.Parse("{}", _source, null));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.Write(null));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.Read(null, _saveSource, _two));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.Read("{}", _saveSource, null));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.OpenSaves(new MemoryStorage(), BackupSaveSpec.Default, null, _ => { }));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.Save(null, new TournamentProgress(_two)));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.Save(saves, null));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.SaveResult(null, saves, result));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.SaveResult(saves, null, result));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.SaveResult(saves, saves, null));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.TryLoad(null, _two, out _));
            Assert.Throws<ArgumentNullException>(() => TournamentJson.TryLoad(saves, null, out _));
            Assert.Throws<ArgumentException>(() => TournamentJson.Save(saves, new TournamentProgress(_two), "arena.tournament"));
            Assert.That(TournamentJson.CanRead(null, _two), Is.False);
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
