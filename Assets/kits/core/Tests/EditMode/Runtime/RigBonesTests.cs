using System;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class RigBonesTests
    {
        private GameObject _root;
        private Transform _hip;
        private Transform _knee;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("RigBonesRoot");
            _hip = new GameObject("Hip").transform;
            _hip.SetParent(_root.transform, false);
            _knee = new GameObject("Knee").transform;
            _knee.SetParent(_hip, false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void ABoneIsFoundByItsPathUnderTheRoot()
        {
            Assert.That(RigBones.Find(_root.transform, "Hip/Knee", "膝", out var bone), Is.Null);
            Assert.That(bone, Is.SameAs(_knee));
        }

        [Test]
        public void AnEmptyOrWrongPathGivesTheReasonInsteadOfThrowing()
        {
            Assert.That(RigBones.Find(_root.transform, string.Empty, "膝", out var empty), Is.EqualTo("膝の骨のパスが空です"));
            Assert.That(empty, Is.Null);
            Assert.That(RigBones.Find(_root.transform, null, "膝", out _), Is.EqualTo("膝の骨のパスが空です"));
            Assert.That(RigBones.Find(_root.transform, "Hip/Ankle", "足首", out var missing), Is.EqualTo("足首の骨 'Hip/Ankle' が 'RigBonesRoot' の下に見つかりません"));
            Assert.That(missing, Is.Null);
            Assert.Throws<ArgumentNullException>(() => RigBones.Find(null, "Hip", "腰", out _));
        }

        [Test]
        public void AllAliveTurnsFalseOnceABoneIsDestroyed()
        {
            var bones = new[] { _hip, _knee };
            Assert.That(RigBones.AllAlive(bones), Is.True);
            Assert.That(RigBones.AllAlive(Array.Empty<Transform>()), Is.True);

            Object.DestroyImmediate(_knee.gameObject);

            Assert.That(RigBones.AllAlive(bones), Is.False);
            Assert.Throws<ArgumentNullException>(() => RigBones.AllAlive(null));
        }
    }
}
