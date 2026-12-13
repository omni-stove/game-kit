using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class EffectReferenceTests
    {
        private static readonly Func<GameObject> MustNotBuild = () => throw new AssertionException("must not build the fallback");

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
        }

        [Test]
        public void AnEmptyReferencePlaysTheFallbackAtThePoseUnderTheParent()
        {
            var parent = Make("Parent");
            parent.transform.position = new Vector3(-4f, 0f, 0f);
            var shape = Make("Fallback");
            var rotation = Quaternion.Euler(30f, 0f, 0f);

            var handle = default(EffectReference).Play(new Vector3(1f, 1f, 1f), rotation, parent.transform, () => shape);

            Assert.That(default(EffectReference).IsSet, Is.False);
            Assert.That(handle, Is.SameAs(shape.GetComponent<PrefabEffectPlayback>()), "the fallback shape is used as it is, not copied");
            Assert.That(shape.transform.parent, Is.SameAs(parent.transform));
            Assert.That(Vector3.Distance(shape.transform.position, new Vector3(1f, 1f, 1f)), Is.LessThan(1e-4f));
            Assert.That(Quaternion.Angle(shape.transform.rotation, rotation), Is.LessThan(0.01f));
            Assert.That(handle.IsFinished, Is.False);
        }

        [Test]
        public void StoppingTheFallbackRemovesTheShape()
        {
            var shape = Make("Fallback");

            var handle = default(EffectReference).Play(Vector3.zero, Quaternion.identity, () => shape);
            handle.Stop(false);

            Assert.That(handle.IsFinished, Is.True);
            Assert.That(shape == null, Is.True);
        }

        [Test]
        public void AFallbackThatMakesNothingGivesAFinishedHandle()
        {
            var handle = default(EffectReference).Play(Vector3.zero, Quaternion.identity, () => null);

            Assert.That(handle, Is.SameAs(FinishedEffectHandle.Instance));
            Assert.That(handle.IsFinished, Is.True);
            Assert.DoesNotThrow(() => handle.Stop(true));
        }

        [Test]
        public void AMissingFallbackIsRejectedEvenWhenSet()
        {
            EffectReference prefabSlot = Make("Prefab");

            Assert.Throws<ArgumentNullException>(() => default(EffectReference).Play(Vector3.zero, Quaternion.identity, null));
            Assert.Throws<ArgumentNullException>(() => prefabSlot.Play(Vector3.zero, Quaternion.identity, null, null));
        }

        [Test]
        public void APrefabIsCopiedAndTheFallbackIsNotBuilt()
        {
            var prefab = Make("Prefab");
            var parent = Make("Parent");

            var handle = new EffectReference(prefab).Play(new Vector3(0f, 3f, 0f), Quaternion.identity, parent.transform, MustNotBuild);

            var playback = handle as PrefabEffectPlayback;
            Assert.That(playback, Is.Not.Null);
            _made.Add(playback.gameObject);
            Assert.That(playback.gameObject, Is.Not.SameAs(prefab));
            Assert.That(playback.gameObject.name, Is.EqualTo("Prefab(Clone)"));
            Assert.That(playback.transform.parent, Is.SameAs(parent.transform));
            Assert.That(Vector3.Distance(playback.transform.position, new Vector3(0f, 3f, 0f)), Is.LessThan(1e-4f));
        }

        [Test]
        public void AnAssetWinsOverThePrefabAndGetsThePose()
        {
            var asset = MakeRecordingAsset();
            var prefab = Make("Prefab");
            var parent = Make("Parent");
            var rotation = Quaternion.Euler(0f, 0f, 60f);

            var handle = new EffectReference(asset, prefab).Play(new Vector3(2f, 0f, 0f), rotation, parent.transform, MustNotBuild);

            Assert.That(asset.Plays, Is.EqualTo(1));
            Assert.That(handle, Is.SameAs(asset.LastHandle));
            Assert.That(asset.LastPosition, Is.EqualTo(new Vector3(2f, 0f, 0f)));
            Assert.That(asset.LastRotation, Is.EqualTo(rotation));
            Assert.That(asset.LastParent, Is.SameAs(parent.transform));
            Assert.That(parent.transform.childCount, Is.EqualTo(0), "the prefab is not copied when an asset is set");
        }

        [Test]
        public void StoppingAnAssetHandleIsPassedToTheAsset()
        {
            var asset = MakeRecordingAsset();

            var handle = new EffectReference(asset).Play(Vector3.zero, Quaternion.identity, MustNotBuild);
            handle.Stop(true);

            Assert.That(asset.LastHandle.Stops, Is.EqualTo(1));
            Assert.That(asset.LastHandle.LastImmediate, Is.True);
            Assert.That(handle.IsFinished, Is.True);
        }

        [Test]
        public void AnAssetThatCannotPlayFallsBackToThePrefabOrTheShape()
        {
            var asset = MakeRecordingAsset();
            asset.Playable = false;
            var prefab = Make("Prefab");
            var shape = Make("Fallback");

            var fromPrefab = new EffectReference(asset, prefab).Play(Vector3.zero, Quaternion.identity, MustNotBuild);
            _made.Add(((PrefabEffectPlayback)fromPrefab).gameObject);
            var fromShape = new EffectReference(asset).Play(Vector3.zero, Quaternion.identity, () => shape);

            Assert.That(asset.Plays, Is.EqualTo(0));
            Assert.That(new EffectReference(asset).IsSet, Is.False);
            Assert.That(((PrefabEffectPlayback)fromPrefab).gameObject.name, Is.EqualTo("Prefab(Clone)"));
            Assert.That(fromShape, Is.SameAs(shape.GetComponent<PrefabEffectPlayback>()));
        }

        [Test]
        public void APrefabEffectAssetWithoutAPrefabUsesTheFallback()
        {
            var asset = ScriptableObject.CreateInstance<PrefabEffectAsset>();
            _made.Add(asset);
            var shape = Make("Fallback");

            var handle = new EffectReference(asset).Play(Vector3.zero, Quaternion.identity, () => shape);

            Assert.That(handle, Is.SameAs(shape.GetComponent<PrefabEffectPlayback>()));
        }

        [Test]
        public void AnAssetThatReturnsNoHandleGivesAFinishedHandle()
        {
            var asset = MakeRecordingAsset();
            asset.ReturnsNull = true;

            var handle = new EffectReference(asset).Play(Vector3.zero, Quaternion.identity, MustNotBuild);

            Assert.That(handle, Is.SameAs(FinishedEffectHandle.Instance));
        }

        [Test]
        public void DestroyedReferencesCountAsEmpty()
        {
            var asset = ScriptableObject.CreateInstance<RecordingEffectAsset>();
            var prefab = new GameObject("Destroyed");
            var slot = new EffectReference(asset, prefab);
            Object.DestroyImmediate(asset);
            Object.DestroyImmediate(prefab);
            var shape = Make("Fallback");

            Assert.That(slot.IsSet, Is.False);
            Assert.That(ReferenceEquals(slot.Asset, null), Is.True);
            Assert.That(ReferenceEquals(slot.Prefab, null), Is.True);
            Assert.That(slot.Play(Vector3.zero, Quaternion.identity, () => shape), Is.SameAs(shape.GetComponent<PrefabEffectPlayback>()));
        }

        [Test]
        public void AssetsAndPrefabsConvertToSetReferencesAndCompareByBoth()
        {
            var asset = MakeRecordingAsset();
            var prefab = Make("Prefab");
            EffectReference fromAsset = asset;
            EffectReference fromPrefab = prefab;

            Assert.That(fromAsset.IsSet, Is.True);
            Assert.That(fromAsset.Asset, Is.SameAs(asset));
            Assert.That(fromPrefab.IsSet, Is.True);
            Assert.That(fromPrefab.Prefab, Is.SameAs(prefab));
            Assert.That(fromAsset, Is.EqualTo(new EffectReference(asset)));
            Assert.That(fromAsset, Is.Not.EqualTo(fromPrefab));
            Assert.That(new EffectReference(asset, prefab), Is.Not.EqualTo(fromAsset));
            Assert.That(default(EffectReference), Is.EqualTo(new EffectReference((GameObject)null)));
            Assert.That(new EffectReference(asset).GetHashCode(), Is.EqualTo(fromAsset.GetHashCode()));
        }

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }

        private RecordingEffectAsset MakeRecordingAsset()
        {
            var asset = ScriptableObject.CreateInstance<RecordingEffectAsset>();
            _made.Add(asset);
            return asset;
        }
    }
}
