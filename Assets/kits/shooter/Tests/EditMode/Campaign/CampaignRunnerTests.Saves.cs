using System;
using System.IO;
using System.Text.RegularExpressions;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Shooter.Runtime;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shooter.Tests.EditMode
{
    // チェックポイントのセーブに、配置物の状態・一覧情報・世代・オートセーブをつないだところを確かめる。
    public sealed partial class CampaignRunnerTests
    {
        private const string Door = "door-1";
        private const string Enemy = "enemy-1";
        private const string Autosave = "{\"intervalSeconds\": 10, \"minGapSeconds\": 0, \"blockingReasons\": [\"combat\", \"cutscene\"]}";

        [Test]
        public void ACheckpointWritesThePlacedObjectsAndTheInfoAndContinuingBringsThemBack()
        {
            var first = BuildScene();
            AddRestorer(first);
            var door = AddPlaced(first, Door);
            var enemy = AddPlaced(first, Enemy);
            BeginQuietly(first);
            Assert.That(first.Campaign.BoundWorldStateRestorer, Is.Not.Null);
            Assert.That(door.IsBound, Is.True, "the campaign binds the placed objects even without a save");

            door.SetState("open");
            enemy.SetState("defeated");
            first.Campaign.PlayTime.Advance(125.7);
            ExpectCampaign(new Regex($@"^\[Campaign\] saved mission={MissionName} checkpoint={CheckpointId} "));
            Assert.That(first.Checkpoint.HandleEnter(first.PlayerCollider), Is.True);

            Assert.That(_storage.TryRead(Slot, out var body), Is.True);
            Assert.That(_storage.TryRead(Slot + ".world", out var worldText), Is.True);
            var world = WorldStateLedger.FromJson(worldText);
            Assert.That(world.TryGet(MissionName, Door, out var doorState) ? doorState : null, Is.EqualTo("open"));
            Assert.That(world.TryGet(MissionName, Enemy, out var enemyState) ? enemyState : null, Is.EqualTo("defeated"));
            Assert.That(
                world.TryGet(SaveBundle.PairSceneId, SaveBundle.PairObjectId, out var stamp) ? stamp : null,
                Is.EqualTo(SaveBundle.PairStamp(body)),
                "the placed objects are paired with the save they were written with");

            var info = SaveSlotInfoStore.Read(_storage, Slot);
            Assert.That(info.Status, Is.EqualTo(SaveSlotInfoReadStatus.Read));
            Assert.That(info.Info.PlayTimeSeconds, Is.EqualTo(125));
            Assert.That(info.Info.LocationKey, Is.EqualTo("campaign.mission." + MissionName + ".name"));
            Assert.That(info.Info.HasThumbnail, Is.False, "Edit Mode has no screen to capture");
            Assert.That(info.Info.SavedAtUtc, Is.EqualTo(DateTime.UtcNow).Within(TimeSpan.FromMinutes(1)));

            first.Dispose();
            var second = BuildScene();
            AddRestorer(second);
            var secondDoor = AddPlaced(second, Door);
            var secondEnemy = AddPlaced(second, Enemy);
            var untouched = AddPlaced(second, "crate-1");
            ExpectCampaign($"started mission={MissionName}");
            ExpectCampaign(new Regex($@"^\[Campaign\] restored mission={MissionName} checkpoint={CheckpointId} "));
            ExpectCampaign($"restored mission={MissionName} placed=2 playTime=125s");
            second.Begin(_storage, () => _reloads++);

            Assert.That(secondDoor.State, Is.EqualTo("open"));
            Assert.That(secondEnemy.State, Is.EqualTo("defeated"));
            Assert.That(untouched.HasState, Is.False);
            Assert.That(second.Campaign.PlayTime.WholeSeconds, Is.EqualTo(125));
        }

        [Test]
        public void ABrokenSaveContinuesFromThePreviousGenerationWithItsPlacedObjects()
        {
            var first = BuildScene();
            AddRestorer(first);
            var door = AddPlaced(first, Door);
            var enemy = AddPlaced(first, Enemy);
            BeginQuietly(first);

            door.SetState("open");
            ExpectCampaign(new Regex($@"^\[Campaign\] saved mission={MissionName} checkpoint={CheckpointId} "));
            Assert.That(first.Campaign.SaveAt(CheckpointId), Is.True);
            enemy.SetState("defeated");
            ExpectCampaign(new Regex($@"^\[Campaign\] saved mission={MissionName} checkpoint=later "));
            Assert.That(first.Campaign.SaveAt("later"), Is.True);
            Assert.That(_storage.TryRead(Slot + "-backup1", out _), Is.True, "the first save is kept as a backup generation");

            _storage.Write(Slot, "{ broken");
            first.Dispose();

            var second = BuildScene();
            AddRestorer(second);
            var secondDoor = AddPlaced(second, Door);
            var secondEnemy = AddPlaced(second, Enemy);
            ExpectCampaign($"started mission={MissionName}");
            LogAssert.Expect(LogType.Warning, BackupSaveLog.Restored(Slot, 1, Slot + "-backup1"));
            LogAssert.Expect(LogType.Warning, SaveBundleLog.WorldStateFromGeneration(Slot, 1, Slot + ".world-backup1"));
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Campaign\] the save body came from a backup generation"));
            ExpectCampaign(new Regex($@"^\[Campaign\] restored mission={MissionName} checkpoint={CheckpointId} "));
            second.Begin(_storage, () => _reloads++);

            Assert.That(second.Campaign.LastCheckpointId, Is.EqualTo(CheckpointId));
            Assert.That(secondDoor.State, Is.EqualTo("open"));
            Assert.That(secondEnemy.HasState, Is.False, "the enemy was defeated after the generation that came back");
        }

        [Test]
        public void ContinuingFromThePreviousGenerationLetsTheLaterCheckpointSaveAgain()
        {
            const string secondCheckpointId = "cp2";

            var first = BuildScene();
            var firstSecond = AddCheckpoint(first, secondCheckpointId);
            BeginQuietly(first);
            ExpectCampaign(new Regex($@"^\[Campaign\] saved mission={MissionName} checkpoint={CheckpointId} "));
            Assert.That(first.Checkpoint.HandleEnter(first.PlayerCollider), Is.True);
            ExpectCampaign(new Regex($@"^\[Campaign\] saved mission={MissionName} checkpoint={secondCheckpointId} "));
            Assert.That(firstSecond.HandleEnter(first.PlayerCollider), Is.True);

            _storage.Write(Slot, "{ broken");
            first.Dispose();

            var second = BuildScene();
            var secondSecond = AddCheckpoint(second, secondCheckpointId);
            ExpectCampaign($"started mission={MissionName}");
            LogAssert.Expect(LogType.Warning, BackupSaveLog.Restored(Slot, 1, Slot + "-backup1"));
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Campaign\] the save body came from a backup generation"));
            ExpectCampaign(new Regex($@"^\[Campaign\] restored mission={MissionName} checkpoint={CheckpointId} "));
            second.Begin(_storage, () => _reloads++);

            Assert.That(second.Checkpoint.IsReached, Is.True, "the checkpoint of the generation that came back is passed");
            Assert.That(secondSecond.IsReached, Is.False, "the checkpoint passed after that generation is open again");

            ExpectCampaign(new Regex($@"^\[Campaign\] saved mission={MissionName} checkpoint={secondCheckpointId} "));
            Assert.That(secondSecond.HandleEnter(second.PlayerCollider), Is.True);
            Assert.That(_storage.TryRead(Slot, out var text), Is.True);
            Assert.That(ReadSave(text).CheckpointId, Is.EqualTo(secondCheckpointId));
            second.Dispose();

            var third = BuildScene();
            var thirdSecond = AddCheckpoint(third, secondCheckpointId);
            ExpectCampaign($"started mission={MissionName}");
            ExpectCampaign(new Regex($@"^\[Campaign\] restored mission={MissionName} checkpoint={secondCheckpointId} "));
            third.Begin(_storage, () => _reloads++);

            Assert.That(thirdSecond.IsReached, Is.True);
            Assert.That(third.Checkpoint.IsReached, Is.True, "the earlier checkpoint stays passed");
        }

        [Test]
        public void ABodyRestoredFromAGenerationCountsThePlayTimeFromZeroNotFromTheNewerInfo()
        {
            var first = BuildScene();
            AddRestorer(first);
            BeginQuietly(first);

            first.Campaign.PlayTime.Advance(100);
            ExpectCampaign(new Regex($@"^\[Campaign\] saved mission={MissionName} checkpoint={CheckpointId} "));
            Assert.That(first.Campaign.SaveAt(CheckpointId), Is.True);
            first.Campaign.PlayTime.Advance(200);
            ExpectCampaign(new Regex($@"^\[Campaign\] saved mission={MissionName} checkpoint=later "));
            Assert.That(first.Campaign.SaveAt("later"), Is.True);

            _storage.Write(Slot, "{ broken");
            first.Dispose();

            var second = BuildScene();
            AddRestorer(second);
            ExpectCampaign($"started mission={MissionName}");
            LogAssert.Expect(LogType.Warning, BackupSaveLog.Restored(Slot, 1, Slot + "-backup1"));
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Campaign\] the save body came from a backup generation"));
            ExpectCampaign(new Regex($@"^\[Campaign\] restored mission={MissionName} checkpoint={CheckpointId} "));
            ExpectCampaign($"restored mission={MissionName} placed=0 playTime=0s");
            second.Begin(_storage, () => _reloads++);

            Assert.That(second.Campaign.PlayTime.WholeSeconds, Is.EqualTo(0));
        }

        [Test]
        public void CompletingTheMissionDeletesTheSaveWithItsInfoPlacedObjectsAndBackups()
        {
            var scene = BuildScene();
            AddRestorer(scene);
            var door = AddPlaced(scene, Door);
            BeginQuietly(scene);
            door.SetState("open");
            ExpectCampaign(new Regex(@"^\[Campaign\] saved mission="));
            Assert.That(scene.Campaign.SaveAt(CheckpointId), Is.True);
            ExpectCampaign(new Regex(@"^\[Campaign\] saved mission="));
            Assert.That(scene.Campaign.SaveAt("later"), Is.True);
            Assert.That(Directory.GetFiles(_root, "*.json"), Has.Length.EqualTo(5), "body, backup, info, world state and its backup");

            scene.Missions.Progress("reach");
            scene.Missions.Progress("kill", 2);
            ExpectCampaign($"mission={MissionName} completed");
            ExpectCampaign($"deleted save slot={Slot}");
            scene.Missions.Progress("extract");

            Assert.That(Directory.GetFiles(_root), Is.Empty);
        }

        [Test]
        public void AutosaveFollowsTheMissionsPolicyAndWaitsOutCombatAndCutscenes()
        {
            _definition.Autosave = Autosave;
            var combat = false;
            var cutscene = false;
            var scene = BuildScene();
            scene.Campaign.CombatCheck = () => combat;
            scene.Campaign.CutsceneCheck = () => cutscene;
            BeginQuietly(scene);
            Assert.That(scene.Campaign.Autosave, Is.Not.Null);
            Assert.That(scene.Campaign.Autosave.Spec.IntervalSeconds, Is.EqualTo(10f));

            scene.Campaign.Tick(9f);
            Assert.That(_storage.TryRead(Slot, out _), Is.False, "not due yet");

            combat = true;
            LogAssert.Expect(LogType.Log, "[Save] autosave held by=combat since=11s requested=no");
            scene.Campaign.Tick(2f);
            Assert.That(_storage.TryRead(Slot, out _), Is.False, "no autosave while fighting");

            combat = false;
            cutscene = true;
            LogAssert.Expect(LogType.Log, "[Save] autosave held by=cutscene since=12s requested=no");
            scene.Campaign.Tick(1f);
            Assert.That(_storage.TryRead(Slot, out _), Is.False, "no autosave during a cutscene");

            cutscene = false;
            LogAssert.Expect(LogType.Log, "[Save] autosave save since=13s requested=no");
            ExpectCampaign($"autosaved mission={MissionName} checkpoint=(start) health=100 playTime=0s");
            scene.Campaign.Tick(1f);

            Assert.That(_storage.TryRead(Slot, out var text), Is.True);
            Assert.That(ReadSave(text).CheckpointId, Is.Empty, "the autosave restarts at the last checkpoint, here none");
            Assert.That(scene.Campaign.Autosave.SinceSaveSeconds, Is.Zero);
            Assert.That(scene.Checkpoint.IsReached, Is.False, "an autosave passes no checkpoint");
        }

        [Test]
        public void ACheckpointSaveRestartsTheAutosaveCount()
        {
            _definition.Autosave = Autosave;
            var scene = BuildScene();
            scene.Campaign.CombatCheck = () => false;
            scene.Campaign.CutsceneCheck = () => false;
            BeginQuietly(scene);

            scene.Campaign.Tick(9f);
            ExpectCampaign(new Regex(@"^\[Campaign\] saved mission="));
            Assert.That(scene.Checkpoint.HandleEnter(scene.PlayerCollider), Is.True);
            Assert.That(scene.Campaign.Autosave.SinceSaveSeconds, Is.Zero);

            scene.Campaign.Tick(9f);
            Assert.That(ReadSave(ReadBody()).CheckpointId, Is.EqualTo(CheckpointId), "the checkpoint save is not overwritten yet");
        }

        [Test]
        public void WithoutAnAutosavePolicyOnlyCheckpointsSave()
        {
            var scene = BuildScene();
            BeginQuietly(scene);

            Assert.That(scene.Campaign.Autosave, Is.Null);
            scene.Campaign.Tick(10000f);

            Assert.That(_storage.TryRead(Slot, out _), Is.False);
        }

        [Test]
        public void AnInvalidAutosavePolicyKeepsTheCampaignFromStarting()
        {
            _definition.Autosave = "{\"intervalSeconds\": -1}";
            var scene = BuildScene();

            Assert.Throws<ArgumentException>(() => scene.Begin(_storage, () => _reloads++));
            Assert.That(scene.Campaign.IsStarted, Is.False);
        }

        [Test]
        public void AMissionIdEndingLikeABackupGenerationCannotNameASave()
        {
            _definition.Id = "Mission-backup2";
            var scene = BuildScene();

            Assert.That(CampaignSaveFiles.IsUsableMissionId("Mission-backup2"), Is.False);
            Assert.That(CampaignSaveFiles.IsUsableMissionId("Mission-backup"), Is.True);
            Assert.That(CampaignSaveFiles.IsUsableMissionId("-backup1"), Is.False);
            Assert.Throws<ArgumentException>(() => scene.Begin(_storage, () => _reloads++));
        }

        private string ReadBody()
        {
            Assert.That(_storage.TryRead(Slot, out var text), Is.True);
            return text;
        }

        private static WorldStateRestorer AddRestorer(CampaignScene scene)
        {
            var restorer = Track(scene, new GameObject("WorldState")).AddComponent<WorldStateRestorer>();
            restorer.SceneId = MissionName;
            restorer.RestoreOnStart = false;
            scene.Campaign.WorldStateRestorer = restorer;
            return restorer;
        }

        private static PersistentObject AddPlaced(CampaignScene scene, string id)
        {
            var placed = Track(scene, new GameObject("Placed-" + id)).AddComponent<PersistentObject>();
            placed.Id = id;
            return placed;
        }
    }
}
