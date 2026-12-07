using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Tests
{
    public sealed class BoneSpringTests
    {
        private const float Spacing = 0.1f;
        private const float Step = 1f / 60f;
        private const float Tolerance = 1e-4f;

        private readonly List<Object> _created = new List<Object>();
        private Vector3 _gravityBefore;
        private Transform _character;

        [SetUp]
        public void SetUp()
        {
            _gravityBefore = Physics.gravity;
            Physics.gravity = new Vector3(0f, -9.81f, 0f);
            var character = new GameObject("Character");
            _created.Add(character);
            _character = character.transform;
        }

        [TearDown]
        public void TearDown()
        {
            Physics.gravity = _gravityBefore;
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
        public void ABranchingTreeIsGatheredIntoOneChainPerBranch()
        {
            var root = Bone("Root", null, Vector3.zero);
            var a = Bone("A", root, Vector3.right * Spacing);
            var b = Bone("B", a, Vector3.right * Spacing);
            var c1 = Bone("C1", b, new Vector3(Spacing, Spacing, 0f));
            var d1 = Bone("D1", c1, Vector3.right * Spacing);
            var c2 = Bone("C2", b, new Vector3(Spacing, -Spacing, 0f));
            var spring = Spring(root, Setting());

            spring.Initialize();

            Assert.That(spring.Chains.Count, Is.EqualTo(3));
            AssertChain(spring.Chains[0], new[] { root, a, b }, rotatesHead: true, hasTip: false);
            AssertChain(spring.Chains[1], new[] { b, c1, d1 }, rotatesHead: false, hasTip: true);
            AssertChain(spring.Chains[2], new[] { b, c2 }, rotatesHead: false, hasTip: true);
            Assert.That(spring.Chains[1].State.BoneCount, Is.EqualTo(4));
            Assert.That(spring.Chains[0].State.BoneCount, Is.EqualTo(3));
        }

        [Test]
        public void ExcludedBonesAndTheirChildrenAreLeftOutOfTheChains()
        {
            var root = Bone("Root", null, Vector3.zero);
            var a = Bone("A", root, Vector3.right * Spacing);
            var b = Bone("B", a, Vector3.right * Spacing);
            var visual = Bone("Visual", a, Vector3.up * Spacing);
            Bone("Visual Child", visual, Vector3.up * Spacing);
            var spring = Spring(root, Setting());
            spring.SetExcludedBones(new[] { visual });

            spring.Initialize();

            Assert.That(spring.Chains.Count, Is.EqualTo(1));
            AssertChain(spring.Chains[0], new[] { root, a, b }, rotatesHead: true, hasTip: true);
        }

        [Test]
        public void ARootWithSeveralChildrenIsNotTurned()
        {
            var root = Bone("Root", null, Vector3.zero);
            var left = Bone("Left", root, Vector3.left * Spacing);
            var right = Bone("Right", root, Vector3.right * Spacing);
            var spring = Spring(root, Setting(stiffness: 0f));

            Run(spring, 30);

            Assert.That(spring.Chains.Count, Is.EqualTo(2));
            AssertChain(spring.Chains[0], new[] { root, left }, rotatesHead: false, hasTip: true);
            AssertChain(spring.Chains[1], new[] { root, right }, rotatesHead: false, hasTip: true);
            AssertRotation(root.localRotation, Quaternion.identity);
            Assert.That(left.TransformDirection(Vector3.left).y, Is.LessThan(-0.1f));
            Assert.That(right.TransformDirection(Vector3.right).y, Is.LessThan(-0.1f));
        }

        [Test]
        public void AFewStepsTurnTheTipTowardGravity()
        {
            var bones = Horizontal(4);
            var spring = Spring(bones[0], Setting(stiffness: 0f));

            Run(spring, 30);

            var tip = bones[3];
            AssertPoint(bones[0].position, Vector3.zero);
            Assert.That(tip.position.y, Is.LessThan(-0.05f));
            Assert.That(tip.TransformDirection(Vector3.right).y, Is.LessThan(-0.1f));
            Assert.That(bones[0].TransformDirection(Vector3.right).y, Is.LessThan(0f));
            for (var i = 1; i < bones.Length; i++)
            {
                Assert.That(Vector3.Distance(bones[i].position, bones[i - 1].position), Is.EqualTo(Spacing).Within(Tolerance));
            }
        }

        [Test]
        public void TheAnimatedPoseIsTheTarget()
        {
            var bones = Horizontal(4);
            var spring = Spring(bones[0], Setting(stiffness: 1f));
            Run(spring, 5);

            // アニメーションが根元の骨だけを真下へ向けたときの代わりに、回転を直に書く。
            bones[0].localRotation = Quaternion.Euler(0f, 0f, -90f);
            spring.Tick(Step);

            AssertPoint(bones[3].position, new Vector3(0f, -3f * Spacing, 0f));
            AssertRotation(bones[0].localRotation, Quaternion.Euler(0f, 0f, -90f));
            AssertRotation(bones[1].localRotation, Quaternion.identity);
        }

        [Test]
        public void ADisabledSpringKeepsTheAnimatedPose()
        {
            var bones = Horizontal(4);
            var spring = Spring(bones[0], Setting(stiffness: 0f));
            Run(spring, 30);
            Assert.That(bones[3].position.y, Is.LessThan(-0.05f));

            spring.enabled = false;
            spring.Tick(Step);

            foreach (var bone in bones)
            {
                AssertRotation(bone.localRotation, Quaternion.identity);
            }

            var animated = Quaternion.Euler(0f, 30f, 0f);
            bones[1].localRotation = animated;
            Run(spring, 10);

            AssertRotation(bones[1].localRotation, animated);
            AssertRotation(bones[2].localRotation, Quaternion.identity);
        }

        [Test]
        public void ResetPoseForgetsThePreviousPositions()
        {
            var bones = Horizontal(4);
            var spring = Spring(bones[0], Setting(stiffness: 0f));
            Run(spring, 30);
            var chain = spring.Chains[0];
            Assert.That(chain.State.PreviousPositions[3], Is.Not.EqualTo(chain.State.Positions[3]));

            spring.ResetPose();

            Assert.That(chain.State.IsInitialized, Is.False);
            foreach (var bone in bones)
            {
                AssertRotation(bone.localRotation, Quaternion.identity);
            }

            spring.Tick(Step);

            Assert.That(chain.State.IsInitialized, Is.True);
            for (var i = 0; i < chain.State.BoneCount; i++)
            {
                Assert.That(chain.State.Positions[i], Is.EqualTo(chain.Targets[i]));
                Assert.That(chain.State.PreviousPositions[i], Is.EqualTo(chain.Targets[i]));
            }

            AssertPoint(bones[3].position, new Vector3(3f * Spacing, 0f, 0f));
        }

        [Test]
        public void CollidersWithAnUnknownIdAreIgnored()
        {
            var bones = Horizontal(4);
            var head = Collider("head", new Vector3(0.2f, -0.3f, 0f));
            Collider("other", new Vector3(-0.2f, -0.3f, 0f));
            var setting = Setting(stiffness: 0f);
            setting.SetColliderIds(new[] { "missing", "head" });
            var spring = Spring(bones[0], setting);

            Run(spring, 30);

            Assert.That(spring.ColliderShapes.Count, Is.EqualTo(1));
            AssertPoint(spring.ColliderShapes[0].Start, head.transform.position);
            Assert.That(bones[3].position.y, Is.LessThan(-0.05f));
        }

        [Test]
        public void AColliderWithTheSameIdOnAnotherCharacterIsIgnored()
        {
            var other = new GameObject("Other Character");
            _created.Add(other);
            Collider("head", new Vector3(0.2f, -0.3f, 0f), other.transform);
            var bones = Horizontal(4);
            var setting = Setting(stiffness: 0f);
            setting.SetColliderIds(new[] { "head" });
            var spring = Spring(bones[0], setting);

            Run(spring, 5);

            Assert.That(spring.ColliderShapes.Count, Is.EqualTo(0));
        }

        [Test]
        public void TheCharacterRootSetByHandIsWhereTheCollidersAreFound()
        {
            var other = new GameObject("Other Character");
            _created.Add(other);
            var head = Collider("head", new Vector3(0.2f, -0.3f, 0f), other.transform);
            Collider("head", new Vector3(-0.2f, -0.3f, 0f));
            var bones = Horizontal(4);
            var setting = Setting(stiffness: 0f);
            setting.SetColliderIds(new[] { "head" });
            var spring = Spring(bones[0], setting);
            spring.CharacterRoot = other.transform;

            Run(spring, 5);

            Assert.That(spring.CharacterRoot, Is.SameAs(other.transform));
            Assert.That(spring.ColliderShapes.Count, Is.EqualTo(1));
            AssertPoint(spring.ColliderShapes[0].Start, head.transform.position);
        }

        [Test]
        public void OnlyUnknownIdsGiveTheSameSwingAsNoColliders()
        {
            var plain = Horizontal(4);
            var plainSpring = Spring(plain[0], Setting(stiffness: 0f));
            Run(plainSpring, 30);
            var expected = plain[3].position;
            Object.DestroyImmediate(plain[0].gameObject);

            Collider("other", new Vector3(0.2f, -0.1f, 0f));
            var bones = Horizontal(4);
            var setting = Setting(stiffness: 0f);
            setting.SetColliderIds(new[] { "missing" });
            var spring = Spring(bones[0], setting);

            Run(spring, 30);

            Assert.That(spring.ColliderShapes.Count, Is.EqualTo(0));
            AssertPoint(bones[3].position, expected);
        }

        [Test]
        public void ABoneIsKeptOutOfAColliderInTheSetting()
        {
            var bones = Horizontal(4);
            var sphere = Collider("body", new Vector3(0.3f, -0.15f, 0f));
            sphere.Radius = 0.1f;
            var setting = Setting(stiffness: 0f);
            setting.SetColliderIds(new[] { "body" });
            var spring = Spring(bones[0], setting);

            Run(spring, 60);

            // 骨は回転だけを書き戻すので、押し出した節の位置は骨の位置でなく計算の結果で見る。
            var limit = sphere.Radius + setting.Spec.CollisionRadius - Tolerance;
            var positions = spring.Chains[0].State.Positions;
            Assert.That(positions[3].y, Is.LessThan(0f));
            for (var i = 1; i < positions.Length; i++)
            {
                Assert.That(Vector3.Distance(positions[i], sphere.transform.position), Is.GreaterThan(limit), $"node {i}");
            }
        }

        [Test]
        public void MissingReferencesAndBadTimesAreRefused()
        {
            var bones = Horizontal(2);
            var noSetting = Spring(bones[0], null);
            var noRoot = Spring(null, Setting());

            Assert.Throws<InvalidOperationException>(() => noSetting.Tick(Step));
            Assert.Throws<InvalidOperationException>(() => noRoot.Initialize());
            Assert.Throws<ArgumentOutOfRangeException>(() => noRoot.Tick(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => noRoot.Tick(float.NaN));
            Assert.Throws<ArgumentException>(() => noRoot.SetExcludedBones(new Transform[] { null }));
        }

        [Test]
        public void ReplacingTheRootRebuildsTheChains()
        {
            var first = Horizontal(3);
            var second = Horizontal(5);
            var spring = Spring(first[0], Setting(stiffness: 0f));
            Run(spring, 10);

            spring.Root = second[0];

            Assert.That(spring.IsInitialized, Is.False);
            foreach (var bone in first)
            {
                AssertRotation(bone.localRotation, Quaternion.identity);
            }

            spring.Tick(Step);

            Assert.That(spring.Chains.Count, Is.EqualTo(1));
            Assert.That(spring.Chains[0].Bones.Count, Is.EqualTo(5));
        }

        private void Run(BoneSpring spring, int frames)
        {
            for (var i = 0; i < frames; i++)
            {
                spring.Tick(Step);
            }
        }

        private Transform[] Horizontal(int count)
        {
            var bones = new Transform[count];
            bones[0] = Bone("Bone 0", null, Vector3.zero);
            for (var i = 1; i < count; i++)
            {
                bones[i] = Bone("Bone " + i, bones[i - 1], Vector3.right * Spacing);
            }

            return bones;
        }

        private Transform Bone(string name, Transform parent, Vector3 localPosition)
        {
            var bone = new GameObject(name).transform;
            bone.SetParent(parent != null ? parent : _character, false);
            bone.localPosition = localPosition;
            return bone;
        }

        private BoneSpringSetting Setting(float stiffness = BoneSpringSpec.DefaultStiffness)
        {
            var setting = ScriptableObject.CreateInstance<BoneSpringSetting>();
            setting.Spec = new BoneSpringSpec { Stiffness = stiffness };
            _created.Add(setting);
            return setting;
        }

        private BoneSpring Spring(Transform root, BoneSpringSetting setting)
        {
            var host = new GameObject("Spring");
            host.transform.SetParent(_character, false);
            var spring = host.AddComponent<BoneSpring>();
            spring.Root = root;
            spring.Setting = setting;
            return spring;
        }

        private ClothCollider Collider(string id, Vector3 position, Transform character = null)
        {
            var host = new GameObject("Collider " + id);
            host.transform.SetParent(character != null ? character : _character, false);
            host.transform.position = position;
            var collider = host.AddComponent<ClothCollider>();
            collider.Id = id;
            return collider;
        }

        private static void AssertChain(BoneSpringChain chain, Transform[] bones, bool rotatesHead, bool hasTip)
        {
            Assert.That(chain.Bones, Is.EqualTo(bones));
            Assert.That(chain.RotatesHead, Is.EqualTo(rotatesHead));
            Assert.That(chain.HasTip, Is.EqualTo(hasTip));
        }

        private static void AssertPoint(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(Tolerance), $"expected {expected} but was {actual}");
        }

        private static void AssertRotation(Quaternion actual, Quaternion expected)
        {
            Assert.That(Quaternion.Angle(actual, expected), Is.LessThan(0.01f), $"expected {expected.eulerAngles} but was {actual.eulerAngles}");
        }
    }
}
