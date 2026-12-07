using System;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class StandInsTests
    {
        private GameObject _parent;
        private GameObject _prefab;

        [SetUp]
        public void SetUp()
        {
            _parent = new GameObject("StandInsTests");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_parent);
            if (_prefab != null)
            {
                Object.DestroyImmediate(_prefab);
            }
        }

        [Test]
        public void CreateMakesANamedChildWithTheComponent()
        {
            var standIn = StandIns.Create<AudioSource>(_parent.transform, "Menu (stand-in)");

            Assert.That(standIn, Is.Not.Null);
            Assert.That(standIn.name, Is.EqualTo("Menu (stand-in)"));
            Assert.That(standIn.transform.parent, Is.SameAs(_parent.transform));
        }

        [Test]
        public void AnEmptyPrefabMakesTheStandInType()
        {
            var view = StandIns.CreateOrPrefab<Behaviour, AudioSource>(default(AssetOverride<Behaviour>), _parent.transform, "Choices (stand-in)");

            Assert.That(view, Is.InstanceOf<AudioSource>());
            Assert.That(view.name, Is.EqualTo("Choices (stand-in)"));
            Assert.That(view.transform.parent, Is.SameAs(_parent.transform));
        }

        [Test]
        public void ASetPrefabIsCopiedUnderTheParent()
        {
            _prefab = new GameObject("MyView");
            var prefabView = _prefab.AddComponent<AudioListener>();

            var view = StandIns.CreateOrPrefab<Behaviour, AudioSource>(new AssetOverride<Behaviour>(prefabView), _parent.transform, "Choices (stand-in)");

            Assert.That(view, Is.InstanceOf<AudioListener>());
            Assert.That(view, Is.Not.SameAs(prefabView));
            Assert.That(view.transform.parent, Is.SameAs(_parent.transform));
            Assert.That(_parent.transform.Find("Choices (stand-in)"), Is.Null, "no stand-in is made when a prefab is set");
        }

        [Test]
        public void TheSingleTypeFormMakesTheSameType()
        {
            var view = StandIns.CreateOrPrefab(default(AssetOverride<AudioSource>), _parent.transform, "Sound (stand-in)");

            Assert.That(view, Is.InstanceOf<AudioSource>());
            Assert.That(view.transform.parent, Is.SameAs(_parent.transform));
        }

        [Test]
        public void ADestroyedPrefabCountsAsEmpty()
        {
            _prefab = new GameObject("Gone");
            var prefabView = _prefab.AddComponent<AudioSource>();
            var slot = new AssetOverride<AudioSource>(prefabView);
            Object.DestroyImmediate(_prefab);

            var view = StandIns.CreateOrPrefab(slot, _parent.transform, "Sound (stand-in)");

            Assert.That(view.name, Is.EqualTo("Sound (stand-in)"));
        }

        [Test]
        public void NoParentOrNameIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => StandIns.Create<AudioSource>(null, "x"));
            Assert.Throws<ArgumentException>(() => StandIns.Create<AudioSource>(_parent.transform, " "));
            Assert.Throws<ArgumentNullException>(() => StandIns.CreateOrPrefab(default(AssetOverride<AudioSource>), null, "x"));
            Assert.Throws<ArgumentException>(() => StandIns.CreateOrPrefab(default(AssetOverride<AudioSource>), _parent.transform, null));
            Assert.That(_parent.transform.childCount, Is.EqualTo(0));
        }
    }
}
