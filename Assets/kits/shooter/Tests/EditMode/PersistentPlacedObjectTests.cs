using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // Edit Mode では Awake が走らないので、記録する部品は Bind を呼んでから使う。
    public sealed class PersistentPlacedObjectTests
    {
        private const string Scene = "Campaign01";

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (var i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
        }

        [Test]
        public void OpeningADoorRecordsItOpenAsSoonAsItStartsToMove()
        {
            var ledger = new WorldStateLedger();
            var door = NewDoor("door-1", out var persistent);
            persistent.Bind(ledger, Scene);

            Assert.That(door.Open(), Is.True);

            Assert.That(door.IsOpen, Is.False, "still moving");
            Assert.That(ledger.TryGet(Scene, "door-1", out var state), Is.True);
            Assert.That(state, Is.EqualTo(PersistentCoopDoor.OpenState));
        }

        [Test]
        public void ARestoredDoorStandsOpenWithoutMovingOrRecordingAgain()
        {
            var ledger = new WorldStateLedger();
            ledger.Set(Scene, "door-1", PersistentCoopDoor.OpenState);
            var door = NewDoor("door-1", out var persistent);
            var closed = door.Panel.localPosition;
            var opened = 0;
            door.Opening += _ => opened++;

            Assert.That(WorldStateRestorer.Restore(new[] { persistent }, Scene, ledger), Is.EqualTo(1));

            Assert.That(door.IsOpen, Is.True);
            Assert.That(door.Panel.localPosition, Is.EqualTo(closed + door.OpenOffset));
            Assert.That(opened, Is.Zero);
            Assert.That(door.Open(), Is.False, "pressing the pad again does not move it further");
        }

        [Test]
        public void TakingAOneTimePickupRecordsItTakenAndRestoringHidesIt()
        {
            var ledger = new WorldStateLedger();
            var point = NewPickup("pickup-1", 0f, out var persistent);
            persistent.Bind(ledger, Scene);
            var player = NewCollector();
            player.TakeDamage(10);

            Assert.That(point.Current.TryCollect(player, out _), Is.True);
            Assert.That(ledger.TryGet(Scene, "pickup-1", out var state), Is.True);
            Assert.That(state, Is.EqualTo(PersistentPickupSpawnPoint.TakenState));

            var reloaded = NewPickup("pickup-1", 0f, out var reloadedPersistent);
            Assert.That(WorldStateRestorer.Restore(new[] { reloadedPersistent }, Scene, ledger), Is.EqualTo(1));
            Assert.That(reloaded.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void ARespawningPickupIsNotRecorded()
        {
            var ledger = new WorldStateLedger();
            var point = NewPickup("pickup-ammo", 5f, out var persistent);
            persistent.Bind(ledger, Scene);
            var player = NewCollector();
            player.TakeDamage(10);

            Assert.That(point.Current.TryCollect(player, out _), Is.True);

            Assert.That(point.Respawns, Is.True);
            Assert.That(ledger.Count, Is.Zero);
        }

        [Test]
        public void KillingATargetRecordsItDefeatedAndRestoringHidesItWithoutAnotherDeath()
        {
            var ledger = new WorldStateLedger();
            var target = NewTarget("enemy-1", out var persistent);
            persistent.Bind(ledger, Scene);

            target.Kill();

            Assert.That(ledger.TryGet(Scene, "enemy-1", out var state), Is.True);
            Assert.That(state, Is.EqualTo(PersistentDamageable.DefeatedState));

            var reloaded = NewTarget("enemy-1", out var reloadedPersistent);
            var deaths = 0;
            reloaded.Died += _ => deaths++;
            Assert.That(WorldStateRestorer.Restore(new[] { reloadedPersistent }, Scene, ledger), Is.EqualTo(1));

            Assert.That(reloaded.gameObject.activeSelf, Is.False);
            Assert.That(deaths, Is.Zero, "a restored enemy does not count as killed again");
        }

        [Test]
        public void AnObjectThatAppearsAfterTheRestoreTakesTheRestoredStateWhenItBinds()
        {
            var ledger = new WorldStateLedger();
            ledger.Set(Scene, "enemy-1", PersistentDamageable.DefeatedState);
            var target = NewTarget("enemy-1", out var persistent, bind: false);

            WorldStateRestorer.Restore(new[] { persistent }, Scene, ledger);
            Assert.That(target.gameObject.activeSelf, Is.True, "nothing listened yet");

            Assert.That(target.GetComponent<PersistentDamageable>().Bind(), Is.True);
            Assert.That(target.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void AnUnknownStateLeavesTheObjectAsPlaced()
        {
            var ledger = new WorldStateLedger();
            ledger.Set(Scene, "door-1", "broken");
            var door = NewDoor("door-1", out var persistent);

            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, "[Save] 扉 'Door-door-1' に知らない状態 'broken' が記録されているため、閉じたままにします。");
            WorldStateRestorer.Restore(new[] { persistent }, Scene, ledger);

            Assert.That(door.IsOpen, Is.False);
        }

        private CoopDoor NewDoor(string id, out PersistentObject persistent)
        {
            var go = Track(new GameObject("Door-" + id));
            var panel = Track(new GameObject("Panel"));
            panel.transform.SetParent(go.transform, false);
            var door = go.AddComponent<CoopDoor>();
            door.Panel = panel.transform;
            persistent = go.AddComponent<PersistentObject>();
            persistent.Id = id;
            Assert.That(go.AddComponent<PersistentCoopDoor>().Bind(), Is.True);
            return door;
        }

        private PickupSpawnPoint NewPickup(string id, float respawnSeconds, out PersistentObject persistent)
        {
            var go = Track(new GameObject("Spawn-" + id));
            var point = go.AddComponent<PickupSpawnPoint>();
            point.Contents = PickupContents.ForHealth(25);
            point.RespawnSeconds = respawnSeconds;
            Assert.That(point.TrySpawn(), Is.True);
            persistent = go.AddComponent<PersistentObject>();
            persistent.Id = id;
            Assert.That(go.AddComponent<PersistentPickupSpawnPoint>().Bind(), Is.True);
            return point;
        }

        private Damageable NewTarget(string id, out PersistentObject persistent, bool bind = true)
        {
            var go = Track(new GameObject("Enemy-" + id, typeof(CapsuleCollider)));
            var target = go.AddComponent<Damageable>();
            target.Initialize(id, 100);
            persistent = go.AddComponent<PersistentObject>();
            persistent.Id = id;
            var recorder = go.AddComponent<PersistentDamageable>();
            if (bind)
            {
                Assert.That(recorder.Bind(), Is.True);
            }

            return target;
        }

        private Damageable NewCollector()
        {
            var go = Track(new GameObject("Player", typeof(CapsuleCollider)));
            var damageable = go.AddComponent<Damageable>();
            damageable.Initialize("Player", 100);
            return damageable;
        }

        private GameObject Track(GameObject created)
        {
            _created.Add(created);
            return created;
        }
    }
}
