using System;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class AssetOverrideTests
    {
        private GameObject _prefab;
        private GameObject _made;

        [TearDown]
        public void TearDown()
        {
            if (_prefab != null)
            {
                Object.DestroyImmediate(_prefab);
            }

            if (_made != null)
            {
                Object.DestroyImmediate(_made);
            }
        }

        [Test]
        public void AnEmptyOverrideResolvesToTheFallback()
        {
            var fallback = new GameObject("Fallback");
            _made = fallback;

            var resolved = default(AssetOverride<GameObject>).Resolve(() => fallback);

            Assert.That(resolved, Is.SameAs(fallback));
            Assert.That(default(AssetOverride<GameObject>).IsSet, Is.False);
            Assert.That(default(AssetOverride<GameObject>).Asset, Is.Null);
        }

        [Test]
        public void ASetOverrideWinsAndDoesNotBuildTheFallback()
        {
            _prefab = new GameObject("Prefab");
            var built = 0;

            var resolved = new AssetOverride<GameObject>(_prefab).Resolve(() =>
            {
                built++;
                return null;
            });

            Assert.That(resolved, Is.SameAs(_prefab));
            Assert.That(built, Is.EqualTo(0), "the fallback shape is built only when the slot is empty");
        }

        [Test]
        public void ADestroyedAssetCountsAsEmpty()
        {
            var destroyed = new GameObject("Destroyed");
            var slot = new AssetOverride<GameObject>(destroyed);
            Object.DestroyImmediate(destroyed);
            _made = new GameObject("Fallback");

            Assert.That(slot.IsSet, Is.False);
            Assert.That(ReferenceEquals(slot.Asset, null), Is.True, "a destroyed asset reads as a real null, so ?? works on it");
            Assert.That(slot.Resolve(() => _made), Is.SameAs(_made));
        }

        [Test]
        public void InstantiateCopiesTheAssetButUsesTheFallbackAsItIs()
        {
            _prefab = new GameObject("Prefab");
            _made = new AssetOverride<GameObject>(_prefab).Instantiate(() => throw new AssertionException("must not build the fallback"));

            Assert.That(_made, Is.Not.SameAs(_prefab));
            Assert.That(_made.name, Is.EqualTo("Prefab(Clone)"));

            var placeholder = new GameObject("Placeholder");
            var fromEmpty = default(AssetOverride<GameObject>).Instantiate(() => placeholder);
            Assert.That(fromEmpty, Is.SameAs(placeholder));
            Object.DestroyImmediate(placeholder);
        }

        [Test]
        public void InstantiateUnderAParentKeepsTheLocalPose()
        {
            _prefab = new GameObject("Prefab");
            _prefab.transform.localPosition = new Vector3(0f, 1f, 0f);
            var parent = new GameObject("Parent");
            parent.transform.position = new Vector3(10f, 0f, 0f);

            var copy = new AssetOverride<GameObject>(_prefab).Instantiate(parent.transform, () => null);

            Assert.That(copy.transform.parent, Is.SameAs(parent.transform));
            Assert.That(copy.transform.localPosition, Is.EqualTo(new Vector3(0f, 1f, 0f)));
            Object.DestroyImmediate(parent);
        }

        [Test]
        public void AMissingFallbackIsRejected()
        {
            var empty = default(AssetOverride<GameObject>);

            Assert.Throws<ArgumentNullException>(() => empty.Resolve(null));
            Assert.Throws<ArgumentNullException>(() => empty.Instantiate(null));
            Assert.Throws<ArgumentNullException>(() => empty.Instantiate(null, null));
        }

        [Test]
        public void AnAssetConvertsToASetOverrideAndCompareByTheAsset()
        {
            _prefab = new GameObject("Prefab");
            AssetOverride<GameObject> slot = _prefab;

            Assert.That(slot.IsSet, Is.True);
            Assert.That(slot.Asset, Is.SameAs(_prefab));
            Assert.That(slot, Is.EqualTo(new AssetOverride<GameObject>(_prefab)));
            Assert.That(slot, Is.Not.EqualTo(default(AssetOverride<GameObject>)));
            Assert.That(default(AssetOverride<GameObject>), Is.EqualTo(new AssetOverride<GameObject>(null)));
        }
    }
}
