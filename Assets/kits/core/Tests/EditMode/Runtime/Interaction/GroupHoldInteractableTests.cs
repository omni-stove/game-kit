using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // Edit Mode では Start/Update/OnTrigger* が走らず入力も読まないので、BeginHold/EndHold と Tick を直接呼んで確かめる。
    // 範囲の判定は Collider に問い合わせるので、置いたり動かしたりしたあとに SyncTransforms する。
    public sealed class GroupHoldInteractableTests
    {
        private const float HoldSeconds = 1f;

        private readonly List<Object> _created = new List<Object>();
        private GroupHoldInteractable _interactable;
        private GroupHoldDefinition _definition;
        private GameObject _holderA;
        private GameObject _holderB;

        [SetUp]
        public void SetUp()
        {
            var area = Track(new GameObject("HoldArea"));
            var trigger = area.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(4f, 2.5f, 4f);
            trigger.center = new Vector3(0f, 1.25f, 0f);

            _definition = Track(ScriptableObject.CreateInstance<GroupHoldDefinition>());
            _definition.RequiredCount = 2;
            _definition.HoldSeconds = HoldSeconds;
            _definition.ResetOnInterrupt = false;

            _interactable = area.AddComponent<GroupHoldInteractable>();
            _interactable.Configure(_definition);

            _holderA = CreateHolder("HolderA", new Vector3(-1f, 0f, 0f));
            _holderB = CreateHolder("HolderB", new Vector3(1f, 0f, 0f));
            Physics.SyncTransforms();
        }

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
        public void WithoutADefinitionItUsesTheCodeDefaults()
        {
            var fresh = Track(new GameObject("Fresh")).AddComponent<GroupHoldInteractable>();

            Assert.That(fresh.Definition, Is.Null);
            Assert.That(fresh.RequiredCount, Is.EqualTo(GroupHoldSpec.DefaultRequiredCount));
            Assert.That(fresh.HoldSeconds, Is.EqualTo(GroupHoldSpec.DefaultHoldSeconds));
            Assert.That(fresh.Spec.ResetOnInterrupt, Is.EqualTo(GroupHoldSpec.DefaultResetOnInterrupt));
            Assert.That(fresh.InteractActionPath, Is.EqualTo(GroupHoldDefinition.DefaultInteractActionPath));
        }

        [Test]
        public void AWiredDefinitionIsReadInsteadOfTheDefaults()
        {
            var asset = Track(ScriptableObject.CreateInstance<GroupHoldDefinition>());
            asset.RequiredCount = 4;
            asset.HoldSeconds = 6f;
            asset.ResetOnInterrupt = true;
            asset.InteractActionPath = "Gameplay/Use";

            var wired = Track(new GameObject("Wired")).AddComponent<GroupHoldInteractable>();
            var serialized = new SerializedObject(wired);
            serialized.FindProperty("_definition").objectReferenceValue = asset;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(wired.Definition, Is.SameAs(asset));
            Assert.That(wired.RequiredCount, Is.EqualTo(4));
            Assert.That(wired.HoldSeconds, Is.EqualTo(6f));
            Assert.That(wired.Spec.ResetOnInterrupt, Is.True);
            Assert.That(wired.InteractActionPath, Is.EqualTo("Gameplay/Use"));
        }

        [Test]
        public void ConfigureRejectsNullAndInvalidDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => _interactable.Configure((GroupHoldDefinition)null));
            Assert.Throws<ArgumentNullException>(() => _interactable.Configure((GroupHoldSpec)null));

            var bad = Track(ScriptableObject.CreateInstance<GroupHoldDefinition>());
            bad.RequiredCount = 0;
            Assert.Throws<InvalidOperationException>(() => _interactable.Configure(bad));
            Assert.That(_interactable.Definition, Is.SameAs(_definition), "an invalid definition is not taken");
            Assert.That(_interactable.RequiredCount, Is.EqualTo(2));
        }

        [Test]
        public void TooFewHoldersDoNotProgress()
        {
            ExpectHold("'HoldArea' hold begin holder=HolderA");
            ExpectHold("'HoldArea' holding 1/2");

            Assert.That(_interactable.BeginHold(_holderA), Is.True);
            _interactable.Tick(HoldSeconds * 2f);

            Assert.That(_interactable.HoldingCount, Is.EqualTo(1));
            Assert.That(_interactable.Progress, Is.Zero);
            Assert.That(_interactable.IsRunning, Is.False);
            Assert.That(_interactable.IsCompleted, Is.False);
        }

        [Test]
        public void EnoughHoldersProgressAndCompleteOnce()
        {
            var completed = 0;
            _interactable.Completed += _ => completed++;

            ExpectHold("'HoldArea' holding 2/2");
            ExpectHold("'HoldArea' started holding=2/2 elapsed=0.50/1.00");
            ExpectHold("'HoldArea' completed holding=2/2 elapsed=1.00/1.00");

            _interactable.BeginHold(_holderA);
            _interactable.BeginHold(_holderB);
            _interactable.Tick(HoldSeconds / 2f);

            Assert.That(_interactable.IsRunning, Is.True);
            Assert.That(_interactable.Progress, Is.EqualTo(0.5f));
            Assert.That(completed, Is.Zero);

            _interactable.Tick(HoldSeconds / 2f);
            _interactable.Tick(HoldSeconds);

            Assert.That(completed, Is.EqualTo(1));
            Assert.That(_interactable.IsCompleted, Is.True);
            Assert.That(_interactable.IsHeldBy(_holderA), Is.False, "holders are released on completion");
            Assert.That(_interactable.BeginHold(_holderA), Is.False, "cannot hold a completed one");
        }

        [Test]
        public void LosingAHolderStopsAndKeepsTheElapsed()
        {
            _interactable.BeginHold(_holderA);
            _interactable.BeginHold(_holderB);
            _interactable.Tick(HoldSeconds / 2f);

            ExpectHold("'HoldArea' hold end holder=HolderB");
            ExpectHold("'HoldArea' holding 1/2");
            ExpectHold("'HoldArea' interrupted holding=1/2 elapsed=0.50/1.00");

            Assert.That(_interactable.EndHold(_holderB), Is.True);
            Assert.That(_interactable.EndHold(_holderB), Is.False);
            _interactable.Tick(HoldSeconds);

            Assert.That(_interactable.IsRunning, Is.False);
            Assert.That(_interactable.IsCompleted, Is.False);
            Assert.That(_interactable.Progress, Is.EqualTo(0.5f));
        }

        [Test]
        public void LosingAHolderResetsTheElapsedWhenTheDefinitionSaysSo()
        {
            _definition.ResetOnInterrupt = true;
            _interactable.Configure(_definition);

            _interactable.BeginHold(_holderA);
            _interactable.BeginHold(_holderB);
            _interactable.Tick(HoldSeconds / 2f);

            ExpectHold("'HoldArea' interrupted holding=1/2 elapsed=0.00/1.00");
            _interactable.EndHold(_holderB);
            _interactable.Tick(0f);

            Assert.That(_interactable.ElapsedSeconds, Is.Zero);
            Assert.That(_interactable.Progress, Is.Zero);
        }

        [Test]
        public void TheHoldersAreThoseWhoHoldUntilItCompletes()
        {
            var holders = new List<GameObject> { _holderB };
            _interactable.GetHolders(holders);
            Assert.That(holders, Is.Empty, "the list is filled anew");

            _interactable.BeginHold(_holderA);
            _interactable.GetHolders(holders);
            Assert.That(holders, Is.EqualTo(new[] { _holderA }));
            Assert.That(_interactable.IsHeldBy(_holderA), Is.True);
            Assert.That(_interactable.IsHeldBy(_holderB), Is.False);
            Assert.That(_interactable.IsHeldBy(null), Is.False);

            _interactable.BeginHold(_holderB);
            _interactable.Tick(HoldSeconds);
            Assert.That(_interactable.IsCompleted, Is.True);
            _interactable.GetHolders(holders);
            Assert.That(holders, Is.Empty);
            Assert.Throws<ArgumentNullException>(() => _interactable.GetHolders(null));
        }

        [Test]
        public void APresserInsideIsNotHoldingWithoutTheKey()
        {
            var presser = CreateHolder("Presser", Vector3.zero);
            var resolver = _interactable.gameObject.AddComponent<LayerGroupHoldPresserResolver>();
            resolver.Layers = 1 << presser.layer;
            _interactable.PresserResolver = resolver;
            Assert.That(_interactable.HandleEnter(presser.AddComponent<SphereCollider>()), Is.True);

            var holders = new List<GameObject>();
            _interactable.GetHolders(holders);

            Assert.That(_interactable.IsHeldBy(presser), Is.False, "being inside is not holding");
            Assert.That(holders, Is.Empty);
        }

        [Test]
        public void WalkingOutOfRangeReleasesAndStopsTheProgress()
        {
            _interactable.BeginHold(_holderA);
            _interactable.BeginHold(_holderB);
            _interactable.Tick(HoldSeconds / 2f);

            _holderB.transform.position = new Vector3(10f, 0f, 0f);
            Physics.SyncTransforms();
            ExpectHold("'HoldArea' hold end holder=HolderB reason=left");
            ExpectHold("'HoldArea' interrupted holding=1/2 elapsed=0.50/1.00");

            _interactable.Tick(HoldSeconds);

            Assert.That(_interactable.IsHeldBy(_holderB), Is.False);
            Assert.That(_interactable.IsRunning, Is.False);
        }

        [Test]
        public void AHolderOutOfRangeIsRefusedAndTheSameHolderCountsOnce()
        {
            _holderA.transform.position = new Vector3(10f, 0f, 0f);
            Physics.SyncTransforms();
            ExpectHold("'HoldArea' hold refused holder=HolderA reason=out_of_range");

            Assert.That(_interactable.BeginHold(_holderA), Is.False);
            Assert.Throws<ArgumentNullException>(() => _interactable.BeginHold(null));

            Assert.That(_interactable.BeginHold(_holderB), Is.True);
            Assert.That(_interactable.BeginHold(_holderB), Is.True);
            _interactable.Tick(HoldSeconds);
            Assert.That(_interactable.HoldingCount, Is.EqualTo(1));
        }

        [Test]
        public void TheResolverDecidesWhoOffersToPress()
        {
            var tagged = Track(GameObject.CreatePrimitive(PrimitiveType.Capsule));
            tagged.tag = "Player";
            var collider = tagged.GetComponent<Collider>();

            Assert.That(_interactable.HandleEnter(collider), Is.False, "without a resolver nobody presses by input, whatever the tag");
            Assert.That(_interactable.OffersInteract, Is.False);

            var resolver = _interactable.gameObject.AddComponent<RecordingPresserResolver>();
            var other = Track(GameObject.CreatePrimitive(PrimitiveType.Capsule));
            Assert.That(_interactable.HandleEnter(other.GetComponent<Collider>()), Is.False);
            Assert.That(resolver.Calls, Is.EqualTo(1), "the resolver on the same GameObject is found");

            resolver.Pressers[collider] = tagged;
            Assert.That(_interactable.HandleEnter(collider), Is.True);
            Assert.That(_interactable.OffersInteract, Is.True);

            _interactable.HandleExit(collider);
            Assert.That(_interactable.OffersInteract, Is.False);
        }

        [Test]
        public void AWiredResolverIsUsedAndANonResolverIsRefused()
        {
            var presser = Track(GameObject.CreatePrimitive(PrimitiveType.Sphere));
            var collider = presser.GetComponent<Collider>();
            var holder = Track(new GameObject("ResolverHolder"));
            var wired = holder.AddComponent<RecordingPresserResolver>();
            wired.Pressers[collider] = presser;

            _interactable.PresserResolver = wired;
            Assert.That(_interactable.PresserResolver, Is.SameAs(wired));
            Assert.That(_interactable.HandleEnter(collider), Is.True);

            _interactable.PresserResolver = null;
            Assert.That(_interactable.PresserResolver, Is.Null);
            Assert.Throws<ArgumentException>(() => _interactable.PresserResolver = new PlainResolver());
        }

        [Test]
        public void ThePressersInsideDoNotCountWithoutTheInput()
        {
            var resolver = _interactable.gameObject.AddComponent<RecordingPresserResolver>();
            var presser = Track(GameObject.CreatePrimitive(PrimitiveType.Capsule));
            var collider = presser.GetComponent<Collider>();
            resolver.Pressers[collider] = presser;
            _interactable.HandleEnter(collider);

            _interactable.BeginHold(_holderA);
            _interactable.Tick(HoldSeconds);

            Assert.That(_interactable.HoldingCount, Is.EqualTo(1), "nothing reads the interact input in Edit Mode");
            Assert.That(_interactable.Progress, Is.Zero);
        }

        [Test]
        public void TheLayerResolverPicksTheLayerAndGroupsByRigidbody()
        {
            var resolver = Track(new GameObject("LayerResolver")).AddComponent<LayerGroupHoldPresserResolver>();
            resolver.Layers = 1 << 0;

            var body = Track(new GameObject("Body"));
            body.AddComponent<Rigidbody>();
            var part = Track(new GameObject("Part"));
            part.transform.SetParent(body.transform);
            part.AddComponent<BoxCollider>();

            Assert.That(resolver.TryResolvePresser(part.GetComponent<Collider>(), out var presser), Is.True);
            Assert.That(presser, Is.SameAs(body));

            var loose = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            Assert.That(resolver.TryResolvePresser(loose.GetComponent<Collider>(), out presser), Is.True);
            Assert.That(presser, Is.SameAs(loose));

            resolver.Layers = 1 << 1;
            Assert.That(resolver.TryResolvePresser(loose.GetComponent<Collider>(), out presser), Is.False);
            Assert.That(presser, Is.Null);
            Assert.That(resolver.TryResolvePresser(null, out _), Is.False);
        }

        [Test]
        public void ResetHoldAllowsAnotherCompletion()
        {
            var completed = 0;
            _interactable.Completed += _ => completed++;
            _interactable.BeginHold(_holderA);
            _interactable.BeginHold(_holderB);
            _interactable.Tick(HoldSeconds);

            ExpectHold("'HoldArea' reset");
            _interactable.ResetHold();
            Assert.That(_interactable.IsCompleted, Is.False);

            _interactable.BeginHold(_holderA);
            _interactable.BeginHold(_holderB);
            _interactable.Tick(HoldSeconds);

            Assert.That(completed, Is.EqualTo(2));
        }

        // Edit Mode では OnEnable/OnDisable が走らず、プロジェクト全体の Input Actions も差し替えたくないので、
        // 共有のアクションを欄に入れて Unity のメッセージを直に呼ぶ。
        [Test]
        public void DisablingOneDoorLeavesTheSharedInteractActionEnabledForTheOther()
        {
            SharedActionUsers.ResetForPlay();
            var shared = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            try
            {
                var other = Track(new GameObject("OtherArea")).AddComponent<GroupHoldInteractable>();
                UseAction(_interactable, shared);
                UseAction(other, shared);
                Invoke(_interactable, "OnEnable");
                Invoke(other, "OnEnable");
                Assert.That(shared.enabled, Is.True);

                Invoke(_interactable, "OnDisable");
                Assert.That(shared.enabled, Is.True, "the door enabled first must not stop the other door's input");
                Assert.That(other.InteractAction.enabled, Is.True);

                Invoke(other, "OnDisable");
                Assert.That(shared.enabled, Is.False);
            }
            finally
            {
                shared.Dispose();
                SharedActionUsers.ResetForPlay();
            }
        }

        private static void UseAction(GroupHoldInteractable interactable, InputAction action)
        {
            typeof(GroupHoldInteractable)
                .GetField("_interactAction", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(interactable, action);
        }

        private static void Invoke(GroupHoldInteractable interactable, string message)
        {
            typeof(GroupHoldInteractable)
                .GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(interactable, null);
        }

        private GameObject CreateHolder(string holderName, Vector3 position)
        {
            var holder = Track(new GameObject(holderName));
            holder.transform.position = position;
            return holder;
        }

        private static void ExpectHold(string message)
        {
            LogAssert.Expect(LogType.Log, new Regex("^" + Regex.Escape(GroupHoldInteractable.LogTag + " " + message) + "$"));
        }

        private T Track<T>(T obj)
            where T : Object
        {
            _created.Add(obj);
            return obj;
        }

        private sealed class PlainResolver : IGroupHoldPresserResolver
        {
            public bool TryResolvePresser(Collider other, out GameObject presser)
            {
                presser = null;
                return false;
            }
        }
    }
}
