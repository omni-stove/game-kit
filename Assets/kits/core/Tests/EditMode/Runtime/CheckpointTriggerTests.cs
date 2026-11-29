using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class CheckpointTriggerTests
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
        public void TheDefaultsAreThePlayerTagAndAMetreAboveTheTrigger()
        {
            var trigger = CreateTrigger("a", new Vector3(3f, 0f, 4f));

            Assert.That(CheckpointTrigger.DefaultLogTag, Is.EqualTo("[Checkpoint]"));
            Assert.That(trigger.PlayerTag, Is.EqualTo("Player"));
            Assert.That(trigger.RespawnOffset, Is.EqualTo(new Vector3(0f, 1f, 0f)));
            Assert.That(trigger.RespawnPosition, Is.EqualTo(new Vector3(3f, 1f, 4f)));
            Assert.That(trigger.IsReached, Is.False);
        }

        [Test]
        public void EnteringSavesThroughTheWiredSaverOnce()
        {
            var saver = CreateSaver("[Stage]", true);
            var trigger = CreateTrigger("a", Vector3.zero);
            trigger.Saver = saver;
            var player = CreatePlayer();

            Assert.That(trigger.HandleEnter(player), Is.True);
            Assert.That(trigger.IsReached, Is.True);
            Assert.That(trigger.HandleEnter(player), Is.False, "a reached checkpoint does not save again");
            Assert.That(saver.SavedIds, Is.EqualTo(new[] { "a" }));
        }

        [Test]
        public void AFailedSaveLeavesTheCheckpointOpenForRetry()
        {
            var saver = CreateSaver("[Stage]", false);
            var trigger = CreateTrigger("a", Vector3.zero);
            trigger.Saver = saver;
            var player = CreatePlayer();

            Assert.That(trigger.HandleEnter(player), Is.False);
            Assert.That(trigger.IsReached, Is.False);

            saver.Accepts = true;
            Assert.That(trigger.HandleEnter(player), Is.True);
            Assert.That(saver.SavedIds, Is.EqualTo(new[] { "a", "a" }));
        }

        [Test]
        public void OtherCollidersDoNotSave()
        {
            var saver = CreateSaver("[Stage]", true);
            var trigger = CreateTrigger("a", Vector3.zero);
            trigger.Saver = saver;
            var stranger = Track(new GameObject("Stranger")).AddComponent<SphereCollider>();

            Assert.That(trigger.HandleEnter(stranger), Is.False);
            Assert.That(trigger.HandleEnter(null), Is.False);
            Assert.That(saver.SavedIds, Is.Empty);
        }

        [Test]
        public void AnEmptySaverIsFoundInTheScene()
        {
            var saver = CreateSaver("[Stage]", true);
            var trigger = CreateTrigger("a", Vector3.zero);

            Assert.That(trigger.Saver, Is.Null);
            Assert.That(trigger.HandleEnter(CreatePlayer()), Is.True);
            Assert.That(saver.SavedIds, Is.EqualTo(new[] { "a" }));
            Assert.That(trigger.LogTag, Is.EqualTo("[Stage]"));
        }

        [Test]
        public void WithoutASaverInTheSceneItLogsUnderTheDefaultTag()
        {
            var trigger = CreateTrigger("a", Vector3.zero);
            LogAssert.Expect(LogType.Error, "[Checkpoint] シーンに ICheckpointSaver がないため、チェックポイント 'a' でセーブできません。");

            Assert.That(trigger.HandleEnter(CreatePlayer()), Is.False);
            Assert.That(trigger.IsReached, Is.False);
            Assert.That(trigger.LogTag, Is.EqualTo(CheckpointTrigger.DefaultLogTag));
        }

        [Test]
        public void AnEmptyIdIsRejectedUnderTheSaversTag()
        {
            var saver = CreateSaver("[Stage]", true);
            var trigger = CreateTrigger(string.Empty, Vector3.zero);
            trigger.Saver = saver;
            LogAssert.Expect(LogType.Error, new Regex(@"^\[Stage\] CheckpointTrigger 'Checkpoint-' に CheckpointId が設定されていません。$"));

            Assert.That(trigger.HandleEnter(CreatePlayer()), Is.False);
            Assert.That(saver.SavedIds, Is.Empty);
        }

        [Test]
        public void ASaverWithoutATagFallsBackToTheDefaultTag()
        {
            var trigger = CreateTrigger("a", Vector3.zero);
            trigger.Saver = CreateSaver(string.Empty, true);

            Assert.That(trigger.LogTag, Is.EqualTo(CheckpointTrigger.DefaultLogTag));
        }

        [Test]
        public void AWiredComponentThatIsNotASaverIsNotReplacedByOneInTheScene()
        {
            var saver = CreateSaver("[Stage]", true);
            var trigger = CreateTrigger("a", Vector3.zero);
            var notASaver = Track(new GameObject("NotASaver")).AddComponent<NotASaver>();
            var serialized = new SerializedObject(trigger);
            serialized.FindProperty("_saver").objectReferenceValue = notASaver;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            LogAssert.Expect(LogType.Error, new Regex(@"^\[Checkpoint\] CheckpointTrigger 'Checkpoint-a' のセーブ先 'NotASaver' \(NotASaver\) が ICheckpointSaver を満たさないため"));

            Assert.That(trigger.Saver, Is.Null);
            Assert.That(trigger.HandleEnter(CreatePlayer()), Is.False);
            Assert.That(saver.SavedIds, Is.Empty);
        }

        [Test]
        public void TheSaverMustBeAComponentTheSceneCanKeep()
        {
            var trigger = CreateTrigger("a", Vector3.zero);

            Assert.Throws<ArgumentException>(() => trigger.Saver = new PlainSaver());
            Assert.That(trigger.Saver, Is.Null);
        }

        [Test]
        public void FindReturnsTheCheckpointWithTheId()
        {
            var a = CreateTrigger("a", Vector3.zero);
            var b = CreateTrigger("b", Vector3.one);

            Assert.That(CheckpointTrigger.Find("a"), Is.SameAs(a));
            Assert.That(CheckpointTrigger.Find("b"), Is.SameAs(b));
            Assert.That(CheckpointTrigger.Find("c"), Is.Null);
            Assert.That(CheckpointTrigger.Find(string.Empty), Is.Null);
            Assert.That(CheckpointTrigger.Find(null), Is.Null);
        }

        [Test]
        public void FindWarnsAboutADuplicateIdUnderTheSaversTag()
        {
            var saver = CreateSaver("[Stage]", true);
            var first = CreateTrigger("a", Vector3.zero);
            var second = CreateTrigger("a", Vector3.one);
            first.Saver = saver;
            second.Saver = saver;
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Stage\] チェックポイント 'a' が複数あります \('Checkpoint-a', 'Checkpoint-a'\)。'Checkpoint-a' を使います。$"));

            var found = CheckpointTrigger.Find("a");

            Assert.That(found, Is.SameAs(first).Or.SameAs(second));
        }

        [Test]
        public void MarkReachedStopsTheNextSave()
        {
            var saver = CreateSaver("[Stage]", true);
            var trigger = CreateTrigger("a", Vector3.zero);
            trigger.Saver = saver;

            trigger.MarkReached();

            Assert.That(trigger.IsReached, Is.True);
            Assert.That(trigger.HandleEnter(CreatePlayer()), Is.False);
            Assert.That(saver.SavedIds, Is.Empty);
        }

        private CheckpointTrigger CreateTrigger(string id, Vector3 position)
        {
            var gameObject = Track(new GameObject("Checkpoint-" + id));
            gameObject.transform.position = position;
            gameObject.AddComponent<BoxCollider>().isTrigger = true;
            var trigger = gameObject.AddComponent<CheckpointTrigger>();
            trigger.CheckpointId = id;
            return trigger;
        }

        private RecordingSaver CreateSaver(string logTag, bool accepts)
        {
            var saver = Track(new GameObject("Saver")).AddComponent<RecordingSaver>();
            saver.Tag = logTag;
            saver.Accepts = accepts;
            return saver;
        }

        private Collider CreatePlayer()
        {
            var player = Track(new GameObject("Player"));
            player.tag = CheckpointTrigger.DefaultPlayerTag;
            return player.AddComponent<CapsuleCollider>();
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }

        private sealed class PlainSaver : ICheckpointSaver
        {
            public string LogTag => "[Plain]";

            public bool SaveAt(string checkpointId) => true;
        }
    }

    public sealed class RecordingSaver : MonoBehaviour, ICheckpointSaver
    {
        public string Tag { get; set; } = string.Empty;

        public bool Accepts { get; set; }

        public List<string> SavedIds { get; } = new List<string>();

        public string LogTag => Tag;

        public bool SaveAt(string checkpointId)
        {
            SavedIds.Add(checkpointId);
            return Accepts;
        }
    }

    public sealed class NotASaver : MonoBehaviour
    {
    }
}
