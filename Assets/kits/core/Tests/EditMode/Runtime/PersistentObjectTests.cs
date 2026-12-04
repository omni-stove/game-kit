using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class PersistentObjectTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        [Test]
        public void ANewObjectHasNoStateAndNoLedger()
        {
            var door = Create("Door", "door-1");

            Assert.That(door.Id, Is.EqualTo("door-1"));
            Assert.That(door.State, Is.Null);
            Assert.That(door.HasState, Is.False);
            Assert.That(door.IsBound, Is.False);
            Assert.That(door.SceneId, Is.Null);
            Assert.That(door.RestoredEvent, Is.Not.Null);
        }

        [Test]
        public void SettingTheStateOfABoundObjectWritesTheLedger()
        {
            var ledger = new WorldStateLedger();
            var door = Create("Door", "door-1");
            door.Bind(ledger, "castle");

            door.SetState("open");

            Assert.That(door.State, Is.EqualTo("open"));
            Assert.That(door.SceneId, Is.EqualTo("castle"));
            Assert.That(ledger.TryGet("castle", "door-1", out var state), Is.True);
            Assert.That(state, Is.EqualTo("open"));
        }

        [Test]
        public void ClearingTheStateRemovesItFromTheLedger()
        {
            var ledger = new WorldStateLedger();
            var door = Create("Door", "door-1");
            door.Bind(ledger, "castle");
            door.SetState("open");

            door.ClearState();

            Assert.That(door.HasState, Is.False);
            Assert.That(ledger.Count, Is.EqualTo(0));
        }

        [Test]
        public void AnUnboundObjectKeepsTheStateButWarnsThatItIsNotSaved()
        {
            var door = Create("Door", "door-1");

            LogAssert.Expect(LogType.Warning, "[Save] 配置物 'Door' (Id 'door-1') は台帳に結び付いていないため、状態 'open' はセーブされません。");
            door.SetState("open");

            Assert.That(door.State, Is.EqualTo("open"));
        }

        [Test]
        public void AnObjectWithoutAnIdWarnsAndLeavesTheLedgerEmpty()
        {
            var ledger = new WorldStateLedger();
            var door = Create("Door", string.Empty);
            door.Bind(ledger, "castle");

            LogAssert.Expect(LogType.Warning, "[Save] 配置物 'Door' に Id が設定されていないため、状態 'open' はセーブされません。");
            door.SetState("open");

            Assert.That(ledger.Count, Is.EqualTo(0));
        }

        [Test]
        public void SettingAnEmptyStateIsRefused()
        {
            var door = Create("Door", "door-1");

            Assert.Throws<ArgumentNullException>(() => door.SetState(null));
            Assert.Throws<ArgumentException>(() => door.SetState(string.Empty));
            Assert.That(door.HasState, Is.False);
        }

        [Test]
        public void BindingNeedsALedgerAndASceneId()
        {
            var door = Create("Door", "door-1");

            Assert.Throws<ArgumentNullException>(() => door.Bind(null, "castle"));
            Assert.Throws<ArgumentException>(() => door.Bind(new WorldStateLedger(), " "));
            Assert.That(door.IsBound, Is.False);
        }

        [Test]
        public void RestoringRaisesBothEventsWithTheState()
        {
            var door = Create("Door", "door-1");
            var raised = new List<string>();
            door.Restored += (target, state) => raised.Add(target.Id + ":" + state);
            door.RestoredEvent.AddListener(state => raised.Add("inspector:" + state));

            door.ApplyRestored("open");

            Assert.That(door.State, Is.EqualTo("open"));
            Assert.That(raised, Is.EqualTo(new[] { "door-1:open", "inspector:open" }));
        }

        [Test]
        public void TheRestorerRestoresRecordedStatesAndBindsEveryObject()
        {
            var ledger = new WorldStateLedger();
            ledger.Set("castle", "door-1", "open");
            ledger.Set("castle", "wolf-7", "defeated");
            ledger.Set("forest", "chest-2", "taken");
            var door = Create("Door", "door-1");
            var wolf = Create("Wolf", "wolf-7");
            var chest = Create("Chest", "chest-2");
            var restored = new List<string>();
            foreach (var target in new[] { door, wolf, chest })
            {
                target.Restored += (t, state) => restored.Add(t.Id + ":" + state);
            }

            var count = WorldStateRestorer.Restore(new[] { door, wolf, chest }, "castle", ledger);

            Assert.That(count, Is.EqualTo(2));
            Assert.That(restored, Is.EqualTo(new[] { "door-1:open", "wolf-7:defeated" }));
            Assert.That(chest.HasState, Is.False, "the chest of the same id in another scene is not this chest");
            Assert.That(chest.IsBound, Is.True);

            chest.SetState("taken");
            Assert.That(ledger.InScene("castle").Count, Is.EqualTo(3));
            Assert.That(ledger.InScene("forest").Count, Is.EqualTo(1));
        }

        [Test]
        public void TheRestorerWarnsAboutADuplicateIdAndRestoresOnlyTheFirst()
        {
            var ledger = new WorldStateLedger();
            ledger.Set("castle", "door-1", "open");
            var first = Create("Door-a", "door-1");
            var second = Create("Door-b", "door-1");

            LogAssert.Expect(LogType.Warning, "[Save] シーン 'castle' に Id 'door-1' の配置物が複数あります ('Door-a', 'Door-b')。'Door-a' だけに状態を戻します。");
            var count = WorldStateRestorer.Restore(new[] { first, second }, "castle", ledger);

            Assert.That(count, Is.EqualTo(1));
            Assert.That(first.State, Is.EqualTo("open"));
            Assert.That(first.IsBound, Is.True);
            Assert.That(second.HasState, Is.False);
            Assert.That(second.IsBound, Is.False);
        }

        [Test]
        public void TheRestorerWarnsAboutAnObjectWithoutAnId()
        {
            var ledger = new WorldStateLedger();
            var blank = Create("Blank", "  ");

            LogAssert.Expect(LogType.Warning, "[Save] シーン 'castle' の配置物 'Blank' に Id が設定されていないため、状態を戻しません。");
            var count = WorldStateRestorer.Restore(new[] { blank }, "castle", ledger);

            Assert.That(count, Is.EqualTo(0));
            Assert.That(blank.IsBound, Is.False);
        }

        [Test]
        public void TheRestorerComponentRestoresInactiveObjectsOfItsScene()
        {
            var ledger = new WorldStateLedger();
            ledger.Set("castle", "key-3", "taken");
            var key = Create("Key", "key-3");
            key.gameObject.SetActive(false);
            var restorer = Track(new GameObject("Restorer")).AddComponent<WorldStateRestorer>();
            restorer.SceneId = "castle";

            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex(@"^\[Save\] シーン 'castle' の配置物 \d+ 個のうち 1 個に状態を戻しました。$"));
            var count = restorer.Restore(ledger);

            Assert.That(count, Is.EqualTo(1));
            Assert.That(key.State, Is.EqualTo("taken"));
        }

        [Test]
        public void TheRestorerTakesASourceThatIsNotAComponent()
        {
            var restorer = Track(new GameObject("Restorer")).AddComponent<WorldStateRestorer>();
            var source = new LedgerSource();

            restorer.Source = source;

            Assert.That(restorer.Source, Is.SameAs(source));
            Assert.That(restorer.RestoreOnStart, Is.True);
            Assert.That(restorer.SceneId, Is.Empty);
        }

        [Test]
        public void TheRestorerRefusesAMissingSceneIdOrLedger()
        {
            var door = Create("Door", "door-1");

            Assert.Throws<ArgumentException>(() => WorldStateRestorer.Restore(new[] { door }, "", new WorldStateLedger()));
            Assert.Throws<ArgumentNullException>(() => WorldStateRestorer.Restore(new[] { door }, "castle", null));
            Assert.Throws<ArgumentNullException>(() => WorldStateRestorer.Restore(null, "castle", new WorldStateLedger()));
        }

        [Test]
        public void ARecordedStateSurvivesASaveAndASceneReload()
        {
            var ledger = new WorldStateLedger();
            var door = Create("Door", "door-1");
            WorldStateRestorer.Restore(new[] { door }, "castle", ledger);
            door.SetState("open");
            var json = ledger.ToJson();

            var reloaded = Create("Door", "door-1");
            var count = WorldStateRestorer.Restore(new[] { reloaded }, "castle", WorldStateLedger.FromJson(json));

            Assert.That(count, Is.EqualTo(1));
            Assert.That(reloaded.State, Is.EqualTo("open"));
        }

        private PersistentObject Create(string name, string id)
        {
            var target = Track(new GameObject(name)).AddComponent<PersistentObject>();
            target.Id = id;
            return target;
        }

        private GameObject Track(GameObject gameObject)
        {
            _created.Add(gameObject);
            return gameObject;
        }

        private sealed class LedgerSource : IWorldStateSource
        {
            public WorldStateLedger WorldState { get; } = new WorldStateLedger();
        }
    }
}
