using System.Collections.Generic;
using NUnit.Framework;
using Shooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    public sealed class FirstPersonArmsTests
    {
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
        public void EachArmIsFoundByItsMarkAndTheFirstMarkOfASideWins()
        {
            var root = Track(new GameObject("Arms"));
            var unrendered = Child(root.transform, "NoRenderer", right: true, withRenderer: false);
            var first = Child(root.transform, "Sleeve", right: true, withRenderer: true);
            var second = Child(root.transform, "OtherSleeve", right: true, withRenderer: true);
            var left = Child(root.transform, "Glove", right: false, withRenderer: true);
            new GameObject("RightArm", typeof(MeshRenderer)).transform.SetParent(root.transform, false);

            Assert.That(unrendered.GetComponent<Renderer>(), Is.Null);
            Assert.That(FirstPersonArmSide.Find(root.transform, true), Is.SameAs(first.GetComponent<Renderer>()), "a mark without a renderer is passed over and the first one is kept");
            Assert.That(second.GetComponent<Renderer>(), Is.Not.Null);
            Assert.That(FirstPersonArmSide.Find(root.transform, false), Is.SameAs(left.GetComponent<Renderer>()));
            Assert.That(FirstPersonArmSide.Find(null, true), Is.Null);
        }

        [Test]
        public void AnUnmarkedChildIsNotTakenForAnArmByItsName()
        {
            var root = Track(new GameObject("Arms"));
            new GameObject("RightArm", typeof(MeshRenderer)).transform.SetParent(root.transform, false);
            new GameObject("LeftArm", typeof(MeshRenderer)).transform.SetParent(root.transform, false);

            Assert.That(FirstPersonArmSide.Find(root.transform, true), Is.Null);
            Assert.That(FirstPersonArmSide.Find(root.transform, false), Is.Null);
        }

        [Test]
        public void TheHandHoldsTheMagazineBelowItsCenterByTheConfiguredShare()
        {
            var settings = Track(ScriptableObject.CreateInstance<FirstPersonArmsSettings>());
            var model = Track(new GameObject("Gun")).transform;
            var magazine = Track(GameObject.CreatePrimitive(PrimitiveType.Cube)).transform;
            magazine.SetParent(model, false);
            magazine.localPosition = new Vector3(0f, -0.1f, 0.2f);
            magazine.localScale = new Vector3(0.05f, 0.2f, 0.05f);

            AssertNear(FirstPersonArms.MagazineHold(settings, model, magazine), new Vector3(0f, -0.15f, 0.2f));

            settings.MagazineGripDrop = 0.5f;
            AssertNear(FirstPersonArms.MagazineHold(settings, model, magazine), new Vector3(0f, -0.2f, 0.2f));
        }

        [Test]
        public void AMagazineSocketWithoutAMeshIsHeldWhereItIs()
        {
            var settings = Track(ScriptableObject.CreateInstance<FirstPersonArmsSettings>());
            var model = Track(new GameObject("Gun")).transform;
            var socket = new GameObject(WeaponSockets.MagazineName).transform;
            socket.SetParent(model, false);
            socket.localPosition = new Vector3(0.01f, -0.08f, 0.15f);

            AssertNear(FirstPersonArms.MagazineHold(settings, model, socket), new Vector3(0.01f, -0.08f, 0.15f));
        }

        private static GameObject Child(Transform parent, string name, bool right, bool withRenderer)
        {
            var child = withRenderer ? new GameObject(name, typeof(MeshRenderer)) : new GameObject(name);
            child.transform.SetParent(parent, false);
            FirstPersonArmSide.Mark(child, right);
            return child;
        }

        private static void AssertNear(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(1e-5f), $"expected {expected} but was {actual}");
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
