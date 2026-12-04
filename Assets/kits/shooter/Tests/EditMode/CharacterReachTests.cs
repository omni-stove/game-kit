using System;
using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using Shooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // 骨の無い体なので、体の右にある点を右手に近いとみなす。手が届くことは HumanRigTests が確かめる。
    public sealed class CharacterReachTests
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
        public void ItAddsItselfToTheHandContactAndTheTouchTimeIsTunable()
        {
            var reach = CreateReach();

            Assert.That(reach.GetComponent<CharacterHandContact>(), Is.Not.Null);
            Assert.That(reach.TouchSeconds, Is.EqualTo(CharacterReach.DefaultTouchSeconds));
            Assert.That(CharacterReach.DefaultTouchSeconds, Is.EqualTo(0.4f));
            Assert.Throws<ArgumentOutOfRangeException>(() => reach.TouchSeconds = -1f);
        }

        [TestCase(0.5f, true)]
        [TestCase(-0.5f, false)]
        public void APointForEitherHandTakesTheNearerOne(float x, bool right)
        {
            var reach = CreateReach();
            var point = CreatePoint(new Vector3(x, 1f, 0.5f));

            Assert.That(reach.Begin(point), Is.True);

            Assert.That(reach.PointOf(right), Is.SameAs(point));
            Assert.That(reach.IsReaching(!right), Is.False);
        }

        [Test]
        public void AFreeHandIsTakenBeforeTheNearerBusyOne()
        {
            var reach = CreateReach();
            var door = CreatePoint(new Vector3(0.5f, 1f, 0.5f));
            var lever = CreatePoint(new Vector3(0.6f, 1f, 0.5f));

            reach.Begin(door);
            Assert.That(reach.Begin(lever), Is.True);

            Assert.That(reach.PointOf(true), Is.SameAs(door));
            Assert.That(reach.PointOf(false), Is.SameAs(lever));
        }

        [Test]
        public void ThePointsSideDecidesTheHand()
        {
            var reach = CreateReach();
            var lever = CreatePoint(new Vector3(0.5f, 1f, 0.5f));
            lever.Side = HandGripSide.Left;

            Assert.That(reach.Begin(lever), Is.True);

            Assert.That(reach.PointOf(false), Is.SameAs(lever));
            Assert.That(reach.IsReaching(true), Is.False);
        }

        [Test]
        public void TheRightHandThatHoldsTheWeaponIsNotTaken()
        {
            var reach = CreateReach();
            reach.ArmedOverride = right => right;
            var door = CreatePoint(new Vector3(0.5f, 1f, 0.5f));
            var trigger = CreatePoint(new Vector3(0.5f, 1f, 0.5f));
            trigger.Side = HandGripSide.Right;

            Assert.That(reach.Begin(door), Is.True);
            Assert.That(reach.PointOf(false), Is.SameAs(door), "the free left hand reaches even to the right");
            Assert.That(reach.IsReaching(true), Is.False);

            Assert.That(reach.Begin(trigger), Is.False, "a point only for the right hand waits for the weapon");
            Assert.That(reach.Touch(new HandGrip(new Vector3(0.5f, 1f, 0.5f), Vector3.forward, Vector3.up), HandGripSide.Right), Is.False);
            Assert.That(reach.IsReaching(true), Is.False);

            reach.ArmedOverride = _ => true;
            Assert.That(reach.Touch(CreatePoint(Vector3.forward)), Is.False, "two hands on a weapon take nothing");
        }

        [Test]
        public void AHandKeepsItsPointWhileReachingEvenIfTheOtherIsNearer()
        {
            var reach = CreateReach();
            var point = CreatePoint(new Vector3(0.5f, 1f, 0.5f));
            reach.Begin(point);

            point.transform.position = new Vector3(-0.5f, 1f, 0.5f);
            Assert.That(reach.Begin(point), Is.True);
            Assert.That(reach.Touch(point), Is.True);

            Assert.That(reach.PointOf(true), Is.SameAs(point));
            Assert.That(reach.IsReaching(false), Is.False);
        }

        [Test]
        public void BeginHoldsTheHandUntilEnd()
        {
            var reach = CreateReach();
            var contact = reach.GetComponent<CharacterHandContact>();
            var point = CreatePoint(new Vector3(0.5f, 1f, 0.5f));
            Assert.That(contact.TryGetGrip(true, out _, out _, out _), Is.False);

            reach.Begin(point);
            reach.Tick(10f);

            Assert.That(contact.TryGetGrip(true, out var grip, out var space, out _), Is.True);
            Assert.That(grip.Position, Is.EqualTo(point.transform.position));
            Assert.That(space, Is.SameAs(point.transform));

            reach.End(CreatePoint(Vector3.zero));
            Assert.That(reach.IsReaching(true), Is.True, "ending another point leaves the hand");
            reach.End(point);
            Assert.That(reach.IsReaching(true), Is.False);
            Assert.That(contact.TryGetGrip(true, out _, out _, out _), Is.False);
        }

        [Test]
        public void TouchLetsGoAfterItsSeconds()
        {
            var reach = CreateReach();
            reach.TouchSeconds = 0.2f;
            var button = CreatePoint(new Vector3(0.5f, 1f, 0.5f));
            var lever = CreatePoint(new Vector3(-0.5f, 1f, 0.5f));

            reach.Touch(button);
            reach.Touch(lever, 0.5f);
            reach.Tick(0.15f);
            Assert.That(reach.IsReaching(true), Is.True);
            Assert.That(reach.IsReaching(false), Is.True);

            reach.Tick(0.1f);
            Assert.That(reach.IsReaching(true), Is.False, "the default time came from the field");
            Assert.That(reach.IsReaching(false), Is.True);

            reach.Tick(0.3f);
            Assert.That(reach.IsReaching(false), Is.False);
        }

        [Test]
        public void TouchingAHeldPointKeepsItHeld()
        {
            var reach = CreateReach();
            var point = CreatePoint(new Vector3(0.5f, 1f, 0.5f));

            reach.Begin(point);
            reach.Touch(point, 0.1f);
            reach.Tick(1f);

            Assert.That(reach.PointOf(true), Is.SameAs(point));
        }

        [Test]
        public void TheHandLetsGoWhenThePointIsDestroyed()
        {
            var reach = CreateReach();
            var contact = reach.GetComponent<CharacterHandContact>();
            var held = CreatePoint(new Vector3(0.5f, 1f, 0.5f));
            var touched = CreatePoint(new Vector3(-0.5f, 1f, 0.5f));
            reach.Begin(held);
            reach.Touch(touched, 5f);

            Object.DestroyImmediate(held.gameObject);
            Assert.That(contact.TryGetGrip(true, out _, out _, out _), Is.False);
            Assert.That(reach.IsReaching(true), Is.False);

            Object.DestroyImmediate(touched.gameObject);
            reach.Tick(0f);
            Assert.That(reach.IsReaching(false), Is.False);
            Assert.That(reach.TryGetGrip(false, out _), Is.False);
        }

        [Test]
        public void TheGripFollowsAMovingPointAndItsFingerCurl()
        {
            var reach = CreateReach();
            var point = CreatePoint(new Vector3(0.5f, 1f, 0.5f));
            var handle = Track(new GameObject("Handle")).transform;
            handle.SetParent(point.transform, false);
            point.Point = handle;
            point.FingerCurlDegrees = 15f;
            reach.Begin(point);

            point.transform.SetPositionAndRotation(new Vector3(0.7f, 1.2f, 0.4f), Quaternion.Euler(0f, 90f, 0f));

            Assert.That(reach.TryGetGrip(true, out var grip, out var space, out var curl), Is.True);
            Assert.That(Vector3.Distance(grip.Position, new Vector3(0.7f, 1.2f, 0.4f)), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(grip.Fingers, Vector3.right), Is.LessThan(1e-4f));
            Assert.That(space, Is.SameAs(handle), "the hand moves with the handle");
            Assert.That(curl, Is.EqualTo(15f));
        }

        [Test]
        public void AWorldGripCanBeTouchedForAThingThatIsPickedUp()
        {
            var reach = CreateReach();
            var item = Track(new GameObject("Item")).transform;
            item.position = new Vector3(-0.4f, 0.2f, 0.5f);

            Assert.That(reach.Touch(new HandGrip(item.position, Vector3.down, Vector3.forward), HandGripSide.Either, 0.3f), Is.True);
            Object.DestroyImmediate(item.gameObject);

            Assert.That(reach.TryGetGrip(false, out var grip, out var space, out var curl), Is.True, "the grip outlives the thing");
            Assert.That(grip.Position, Is.EqualTo(new Vector3(-0.4f, 0.2f, 0.5f)));
            Assert.That(space, Is.Null);
            Assert.That(curl, Is.Null);
            Assert.That(reach.PointOf(false), Is.Null);

            reach.Tick(0.3f);
            Assert.That(reach.IsReaching(false), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => reach.Touch(default(HandGrip), HandGripSide.Either, -1f));
        }

        [Test]
        public void ADisabledReachTakesNoHand()
        {
            var reach = CreateReach();
            var point = CreatePoint(new Vector3(0.5f, 1f, 0.5f));
            reach.Begin(point);

            reach.enabled = false;

            Assert.That(reach.IsReaching(true), Is.False);
            Assert.That(reach.Begin(point), Is.False);
            Assert.Throws<ArgumentNullException>(() => reach.Begin(null));
            Assert.DoesNotThrow(() => reach.End(null));
        }

        private CharacterReach CreateReach()
        {
            var reach = Track(new GameObject("Body")).AddComponent<CharacterReach>();
            reach.GetComponent<CharacterHandContact>().Settings = Track(ScriptableObject.CreateInstance<CharacterHandContactSettings>());
            return reach;
        }

        private HandGripPoint CreatePoint(Vector3 position)
        {
            var point = Track(new GameObject("Point")).AddComponent<HandGripPoint>();
            point.transform.position = position;
            return point;
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
