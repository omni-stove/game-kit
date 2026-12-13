using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class VisualPrefabTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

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
        public void InstantiateStripsEveryColliderWhenAsked()
        {
            var prefab = CreatePrefab();
            var parent = Track(new GameObject("Parent")).transform;

            var instance = VisualPrefab.Instantiate(prefab, parent, "Visual", stripColliders: true);

            Assert.That(instance.name, Is.EqualTo("Visual"));
            Assert.That(instance.transform.parent, Is.SameAs(parent));
            Assert.That(instance.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(instance.GetComponentsInChildren<Renderer>(true), Has.Length.EqualTo(2), "the look stays");
            Assert.That(prefab.GetComponentsInChildren<Collider>(true), Has.Length.EqualTo(2), "the prefab is untouched");
        }

        [Test]
        public void InstantiateKeepsCollidersAndFallsBackToThePrefabName()
        {
            var prefab = CreatePrefab();

            var instance = Track(VisualPrefab.Instantiate(prefab, null, null, stripColliders: false));

            Assert.That(instance.name, Is.EqualTo(prefab.name));
            Assert.That(instance.GetComponentsInChildren<Collider>(true), Has.Length.EqualTo(2));
        }

        [Test]
        public void SetLayerReachesInactiveChildren()
        {
            var root = CreatePrefab();
            root.transform.GetChild(0).gameObject.SetActive(false);

            VisualPrefab.SetLayer(root, 2);

            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                Assert.That(child.gameObject.layer, Is.EqualTo(2), child.name);
            }
        }

        [Test]
        public void RejectsAMissingPrefabOrRoot()
        {
            Assert.That(
                Assert.Throws<ArgumentNullException>(() => VisualPrefab.Instantiate(null, null, "Visual", stripColliders: true)).ParamName,
                Is.EqualTo("prefab"));
            Assert.That(Assert.Throws<ArgumentNullException>(() => VisualPrefab.SetLayer(null, 2)).ParamName, Is.EqualTo("root"));
        }

        private GameObject CreatePrefab()
        {
            var root = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            root.name = "Look";
            var child = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            child.transform.SetParent(root.transform, false);
            return root;
        }

        private GameObject Track(GameObject go)
        {
            _created.Add(go);
            return go;
        }
    }
}
