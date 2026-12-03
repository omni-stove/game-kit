using System;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed class HumanSwayTests
    {
        private const float Tolerance = 1e-3f;

        // 1 歩で平均が半分だけ追いつく。
        private static readonly float _halfStep = Mathf.Log(2f);

        [Test]
        public void TheFirstPoseIsNotASway()
        {
            var sway = new HumanSway();
            sway.Step(new Vector3(1f, 2f, 3f), Quaternion.Euler(0f, 40f, 0f), 1f, 0.016f);

            Assert.That(sway.Offset(1f, 1f).magnitude, Is.LessThan(Tolerance));
            Assert.That(Quaternion.Angle(sway.Turn(1f, 90f), Quaternion.identity), Is.LessThan(0.1f));
        }

        [Test]
        public void TheSwayIsTheMoveAwayFromTheMeanTimesTheShare()
        {
            var sway = Moved();

            Assert.That(Vector3.Distance(sway.Offset(1f, 1f), new Vector3(0.05f, 0f, 0f)), Is.LessThan(Tolerance));
            Assert.That(Vector3.Distance(sway.Offset(0.5f, 1f), new Vector3(0.025f, 0f, 0f)), Is.LessThan(Tolerance));
            Assert.That(Quaternion.Angle(sway.Turn(1f, 90f), Quaternion.Euler(0f, 10f, 0f)), Is.LessThan(0.1f));
            Assert.That(Quaternion.Angle(sway.Turn(0.5f, 90f), Quaternion.Euler(0f, 5f, 0f)), Is.LessThan(0.1f));
        }

        [Test]
        public void TheSwayStopsAtTheLimits()
        {
            var sway = Moved();

            Assert.That(sway.Offset(1f, 0.02f).magnitude, Is.EqualTo(0.02f).Within(Tolerance));
            Assert.That(Quaternion.Angle(sway.Turn(1f, 3f), Quaternion.Euler(0f, 3f, 0f)), Is.LessThan(0.1f));
            Assert.That(sway.Offset(0f, 1f), Is.EqualTo(Vector3.zero));
            Assert.That(Quaternion.Angle(sway.Turn(0f, 90f), Quaternion.identity), Is.LessThan(0.1f));
        }

        [Test]
        public void APoseThatIsKeptStopsBeingASway()
        {
            var sway = Moved();
            sway.Step(new Vector3(0.1f, 0f, 0f), Quaternion.Euler(0f, 20f, 0f), 1f, 20f);

            Assert.That(sway.Offset(1f, 1f).magnitude, Is.LessThan(Tolerance));
            Assert.That(Quaternion.Angle(sway.Turn(1f, 90f), Quaternion.identity), Is.LessThan(0.1f));
        }

        [Test]
        public void ResetStartsFromTheNextPose()
        {
            var sway = Moved();
            sway.Reset();
            Assert.That(sway.Offset(1f, 1f), Is.EqualTo(Vector3.zero));

            sway.Step(Vector3.one, Quaternion.identity, 1f, 0.016f);

            Assert.That(sway.Offset(1f, 1f).magnitude, Is.LessThan(Tolerance));
        }

        [Test]
        public void AStepNeedsASharpnessAndATime()
        {
            var sway = new HumanSway();

            Assert.Throws<ArgumentOutOfRangeException>(() => sway.Step(Vector3.zero, Quaternion.identity, 0f, 0.016f));
            Assert.Throws<ArgumentOutOfRangeException>(() => sway.Step(Vector3.zero, Quaternion.identity, 1f, -1f));
        }

        private static HumanSway Moved()
        {
            var sway = new HumanSway();
            sway.Step(Vector3.zero, Quaternion.identity, 1f, 0.016f);
            sway.Step(new Vector3(0.1f, 0f, 0f), Quaternion.Euler(0f, 20f, 0f), 1f, _halfStep);
            return sway;
        }
    }
}
