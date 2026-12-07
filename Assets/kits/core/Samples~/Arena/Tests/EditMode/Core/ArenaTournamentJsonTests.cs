using System;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ArenaTournamentJsonTests
    {
        private const string _source = "tournament.json";

        private const string _bastionRound = "{ \"robotId\": \"robot.bastion\", \"stageId\": \"stage.open\" }";

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _swift = { RobotCatalog.SwiftId };

        private static readonly string[] _bastion = { RobotCatalog.BastionId };

        private static readonly string[] _bastionAndSwift = { RobotCatalog.BastionId, RobotCatalog.SwiftId };

        private static readonly Tournament _two = new Tournament(new[]
        {
            new TournamentRound(_bastion, null, StageSpec.OpenId, Armory.GlideLegsId),
            new TournamentRound(_swift, null, StageSpec.PillarsId),
        });

        [Test]
        public void EveryItemOfARoundIsRead()
        {
            var tournament = ArenaTournamentJson.Parse(
                "{ \"rounds\": [ { \"robotId\": \"robot.swift\", \"stageId\": \"stage.pillars\", \"rewardPartId\": \"" + Armory.GlideLegsId + "\" }, " + _bastionRound + " ] }",
                _source,
                Content.Default);

            Assert.That(tournament.Rounds, Has.Count.EqualTo(2));
            Assert.That(tournament.Rounds[0].OpponentIds, Is.EqualTo(_swift), "robotId still reads as a single opponent");
            Assert.That(tournament.Rounds[0].AllyIds, Is.Empty);
            Assert.That(tournament.Rounds[0].StageId, Is.EqualTo(StageSpec.PillarsId));
            Assert.That(tournament.Rounds[0].RewardItemId, Is.EqualTo(Armory.GlideLegsId));
            Assert.That(tournament.Rounds[1].OpponentIds, Is.EqualTo(_bastion));
            Assert.That(tournament.Rounds[1].HasReward, Is.False);
        }

        [Test]
        public void ARoundReadsItsOpponentsAndAllies()
        {
            var tournament = ArenaTournamentJson.Parse(
                "{ \"rounds\": [ { \"opponents\": [\"robot.bastion\", \"robot.swift\"], \"allies\": [\"robot.swift\"], \"stageId\": \"stage.crossfire\" }, "
                    + "{ \"robotId\": \"robot.swift\", \"allies\": [\"robot.bastion\"], \"stageId\": \"stage.crossfire\" } ] }",
                _source,
                Content.Default);

            Assert.That(tournament.Rounds[0].OpponentIds, Is.EqualTo(_bastionAndSwift));
            Assert.That(tournament.Rounds[0].AllyIds, Is.EqualTo(_swift));
            Assert.That(ArenaTournament.PlayerTeamSize(tournament.Rounds[0]), Is.EqualTo(2));
            Assert.That(tournament.Rounds[1].OpponentIds, Is.EqualTo(_swift));
            Assert.That(tournament.Rounds[1].AllyIds, Is.EqualTo(_bastion), "robotId takes allies too");
        }

        [Test]
        public void RoundsLeftOutAreTheBuiltInTournament()
        {
            Assert.That(ArenaTournamentJson.Parse("{}", _source, Content.Default), Is.SameAs(ArenaTournament.Default));
        }

        [Test]
        public void TheBuiltInTournamentNeedsTheBuiltInRobotsStagesAndParts()
        {
            var content = new Content(
                Spec.Default, Armory.Default, RobotCatalog.Default, new[] { new StageSpec("stage.other", null, 40f, 40f, new[] { new Vector2(0f, -12f), new Vector2(0f, 12f) }) });

            var e = Assert.Throws<TuningJsonException>(() => ArenaTournamentJson.Parse("{}", _source, content));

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
        [TestCase("{ \"rounds\": [ { \"opponentIds\": [\"robot.bastion\"], \"stageId\": \"stage.open\" } ] }", "rounds[0].opponentIds")]
        [TestCase("{ \"rounds\": [ { \"robotId\": \"robot.bastion\", \"opponents\": [\"robot.swift\"], \"stageId\": \"stage.open\" } ] }", "rounds[0].opponents")]
        [TestCase("{ \"rounds\": [ { \"opponents\": [], \"stageId\": \"stage.open\" } ] }", "rounds[0].opponents")]
        [TestCase("{ \"rounds\": [ { \"opponents\": [\"robot.bastion\", \" \"], \"stageId\": \"stage.crossfire\" } ] }", "rounds[0].opponents")]
        [TestCase("{ \"rounds\": [ { \"opponents\": [\"robot.bastion\", 1], \"stageId\": \"stage.crossfire\" } ] }", "rounds[0].opponents[1]")]
        [TestCase("{ \"rounds\": [ { \"opponents\": [\"robot.bastion\", \"robot.none\"], \"stageId\": \"stage.crossfire\" } ] }", "rounds[0].opponents[1]")]
        [TestCase("{ \"rounds\": [ { \"robotId\": \"robot.bastion\", \"allies\": [\" \"], \"stageId\": \"stage.crossfire\" } ] }", "rounds[0].allies")]
        [TestCase("{ \"rounds\": [ { \"robotId\": \"robot.bastion\", \"allies\": [\"robot.none\"], \"stageId\": \"stage.crossfire\" } ] }", "rounds[0].allies[0]")]
        [TestCase("{ \"rounds\": [ { \"robotId\": \"robot.bastion\", \"allies\": \"robot.swift\", \"stageId\": \"stage.crossfire\" } ] }", "rounds[0].allies")]
        [TestCase("{ \"rounds\": [ { \"opponents\": [\"robot.bastion\", \"robot.swift\"], \"stageId\": \"stage.open\" } ] }", "rounds[0].stageId")]
        [TestCase("{ \"rounds\": [ { \"robotId\": \"robot.bastion\", \"allies\": [\"robot.swift\"], \"stageId\": \"stage.open\" } ] }", "rounds[0].stageId")]
        public void RoundsThatDoNotFitNameTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => ArenaTournamentJson.Parse(json, _source, Content.Default));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void TheSameOpponentMayBeFoughtTwice()
        {
            var tournament = ArenaTournamentJson.Parse("{ \"rounds\": [ " + _bastionRound + ", " + _bastionRound + " ] }", _source, Content.Default);

            Assert.That(tournament.Rounds, Has.Count.EqualTo(2));
        }

        [Test]
        public void TheProgressIsSavedInTheArenaSlotWithTheCoreFormat()
        {
            var storage = new MemoryStorage();
            var saves = TournamentJson.OpenSaves(storage, BackupSaveSpec.Default, _two, _ => { });

            TournamentJson.Save(saves, new TournamentProgress(_two, 1), ArenaTournamentJson.DefaultSlot);

            Assert.That(storage.Files.ContainsKey(ArenaTournamentJson.DefaultSlot), Is.True);
            Assert.That(storage.Files.ContainsKey(TournamentJson.DefaultSlot), Is.False);
            Assert.That(TournamentJson.TryLoad(saves, _two, out var loaded, ArenaTournamentJson.DefaultSlot), Is.True);
            Assert.That(loaded.Cleared, Is.EqualTo(1));
        }

        [Test]
        public void AProgressSavedBeforeTheMoveToCoreIsStillRead()
        {
            var progress = TournamentJson.Read("{ \"version\": 1, \"cleared\": 2 }", ArenaTournamentJson.DefaultSlot, _two);

            Assert.That(progress.IsChampion, Is.True);
        }

        [Test]
        public void TheWonRewardAndTheProgressAreSavedAndLoadedTogether()
        {
            var storage = new MemoryStorage();
            var partsSaves = HoldingsJson.OpenSaves(storage, BackupSaveSpec.Default, Armory.Default, _ => { });
            var progressSaves = TournamentJson.OpenSaves(storage, BackupSaveSpec.Default, _two, _ => { });
            var result = new TournamentProgress(_two).Win(Holdings.Starter.Owns);

            ArenaTournamentJson.SaveResult(partsSaves, progressSaves, Holdings.Starter.WithItem(result.RewardItemId), result.Progress);

            Assert.That(HoldingsJson.TryLoad(partsSaves, Armory.Default, out var owned), Is.True);
            Assert.That(owned.Owns(Armory.GlideLegsId), Is.True);
            Assert.That(TournamentJson.TryLoad(progressSaves, _two, out var progress, ArenaTournamentJson.DefaultSlot), Is.True);
            Assert.That(progress.Cleared, Is.EqualTo(1));
            Assert.That(progress.Current.OpponentIds[0], Is.EqualTo(RobotCatalog.SwiftId));
        }

        [Test]
        public void AStopBeforeTheProgressIsWrittenKeepsTheRewardAndRetriesTheRound()
        {
            var storage = new MemoryStorage();
            var partsSaves = HoldingsJson.OpenSaves(storage, BackupSaveSpec.Default, Armory.Default, _ => { });
            var progressSaves = TournamentJson.OpenSaves(new FailingStorage(storage), BackupSaveSpec.Default, _two, _ => { });
            var result = new TournamentProgress(_two).Win(Holdings.Starter.Owns);

            Assert.Throws<InvalidOperationException>(
                () => ArenaTournamentJson.SaveResult(partsSaves, progressSaves, Holdings.Starter.WithItem(result.RewardItemId), result.Progress));

            Assert.That(HoldingsJson.TryLoad(partsSaves, Armory.Default, out var owned), Is.True);
            Assert.That(owned.Owns(Armory.GlideLegsId), Is.True);
            Assert.That(
                TournamentJson.TryLoad(TournamentJson.OpenSaves(storage, BackupSaveSpec.Default, _two, _ => { }), _two, out _, ArenaTournamentJson.DefaultSlot),
                Is.False);
        }

        [Test]
        public void MissingArgumentsAreRefused()
        {
            var saves = TournamentJson.OpenSaves(new MemoryStorage(), BackupSaveSpec.Default, _two, _ => { });
            var progress = new TournamentProgress(_two);

            Assert.Throws<ArgumentNullException>(() => ArenaTournamentJson.Parse("{}", _source, null));
            Assert.Throws<ArgumentNullException>(() => ArenaTournamentJson.Parse(null, _source, Content.Default));
            Assert.Throws<ArgumentNullException>(() => ArenaTournamentJson.SaveResult(null, saves, Holdings.Starter, progress));
            Assert.Throws<ArgumentNullException>(() => ArenaTournamentJson.SaveResult(saves, null, Holdings.Starter, progress));
            Assert.Throws<ArgumentNullException>(() => ArenaTournamentJson.SaveResult(saves, saves, null, progress));
            Assert.Throws<ArgumentNullException>(() => ArenaTournamentJson.SaveResult(saves, saves, Holdings.Starter, null));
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
