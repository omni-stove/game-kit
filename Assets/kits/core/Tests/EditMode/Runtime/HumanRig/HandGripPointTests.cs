using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class HandGripPointTests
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
        public void WithoutAPointItGripsItselfWithTheFingersForwardAndTheThumbUp()
        {
            var point = Track(new GameObject("Handle")).AddComponent<HandGripPoint>();
            point.transform.SetPositionAndRotation(new Vector3(1f, 2f, 3f), Quaternion.Euler(0f, 90f, 0f));

            Assert.That(point.Point, Is.SameAs(point.transform));
            Assert.That(point.Side, Is.EqualTo(HandGripSide.Either));
            Assert.That(point.FingerCurlDegrees, Is.Null, "the arm settings curl the fingers");
            Assert.That(Vector3.Distance(point.Grip.Position, new Vector3(1f, 2f, 3f)), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(point.Grip.Fingers, Vector3.right), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(point.Grip.Thumb, Vector3.up), Is.LessThan(1e-4f));
        }

        [Test]
        public void ASetPointIsGrippedInsteadAndFollowedWhenItMoves()
        {
            var point = Track(new GameObject("Door")).AddComponent<HandGripPoint>();
            var knob = Track(new GameObject("Knob")).transform;
            knob.SetPositionAndRotation(new Vector3(0f, 1f, 0f), Quaternion.Euler(-90f, 0f, 0f));
            point.Point = knob;

            Assert.That(point.Point, Is.SameAs(knob));
            Assert.That(Vector3.Distance(point.Grip.Fingers, Vector3.up), Is.LessThan(1e-4f));

            knob.position = new Vector3(0.5f, 1f, 0f);
            Assert.That(Vector3.Distance(point.Grip.Position, new Vector3(0.5f, 1f, 0f)), Is.LessThan(1e-4f));
        }

        [TestCase(HandGripSide.Either, true, true)]
        [TestCase(HandGripSide.Right, true, false)]
        [TestCase(HandGripSide.Left, false, true)]
        public void ItAcceptsOnlyTheHandsItIsFor(HandGripSide side, bool right, bool left)
        {
            var point = Track(new GameObject("Lever")).AddComponent<HandGripPoint>();
            point.Side = side;

            Assert.That(point.Accepts(true), Is.EqualTo(right));
            Assert.That(point.Accepts(false), Is.EqualTo(left));
        }

        [Test]
        public void TheFingerCurlIsOverriddenOnlyWhenSet()
        {
            var point = Track(new GameObject("Lever")).AddComponent<HandGripPoint>();

            point.FingerCurlDegrees = 10f;
            Assert.That(point.FingerCurlDegrees, Is.EqualTo(10f));
            point.FingerCurlDegrees = null;
            Assert.That(point.FingerCurlDegrees, Is.Null);
            Assert.Throws<ArgumentOutOfRangeException>(() => point.FingerCurlDegrees = 120f);
            Assert.That(point.FingerCurlDegrees, Is.Null, "a rejected angle does not turn the override on");
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
