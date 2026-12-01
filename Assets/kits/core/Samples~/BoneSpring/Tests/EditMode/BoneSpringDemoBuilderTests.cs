using System;
using System.Linq;
using GameKit.Cloth;
using GameKit.Samples.BoneSpringDemo.Editor;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace GameKit.Samples.BoneSpringDemo.Tests
{
    public sealed class BoneSpringDemoBuilderTests
    {
        // Assets の外に置くので、保存してもアセットにはならない。
        private const string BaseScenePath = "Temp/BoneSpringDemoTestBase.unity";
        private const float Step = 1f / 60f;
        private const float Tolerance = 1e-4f;

        private Scene _scene;
        private BoneSpringSetting _setting;

        [SetUp]
        public void SetUp()
        {
            _scene = NewAdditive();
            _setting = ScriptableObject.CreateInstance<BoneSpringSetting>();
            _setting.SetColliderIds(new[] { BoneSpringDemoBuilder.HeadColliderId, BoneSpringDemoBuilder.TorsoColliderId });
        }

        [TearDown]
        public void TearDown()
        {
            if (_scene.IsValid())
            {
                EditorSceneManager.CloseScene(_scene, true);
            }

            Object.DestroyImmediate(_setting);
        }

        [Test]
        public void TheSceneHasHairWithOneChainPerStrandAndARibbon()
        {
            var springs = BoneSpringDemoBuilder.PopulateScene(_scene, _setting);
            foreach (var spring in springs)
            {
                spring.Initialize();
            }

            Assert.That(springs.Length, Is.EqualTo(2));
            var hair = springs[0];
            Assert.That(hair.Root.name, Is.EqualTo(BoneSpringDemoBuilder.HairName));
            Assert.That(hair.Chains.Count, Is.EqualTo(BoneSpringDemoBuilder.HairDirections.Length));
            foreach (var chain in hair.Chains)
            {
                Assert.That(chain.Bones.Count, Is.EqualTo(BoneSpringDemoBuilder.HairBones + 1));
                Assert.That(chain.RotatesHead, Is.False);
                Assert.That(chain.HasTip, Is.True);
            }

            var ribbon = springs[1];
            Assert.That(ribbon.Chains.Count, Is.EqualTo(1));
            Assert.That(ribbon.Chains[0].Bones.Count, Is.EqualTo(BoneSpringDemoBuilder.RibbonBones + 1));
            Assert.That(ribbon.Chains[0].RotatesHead, Is.True);
            Assert.That(springs.SelectMany(spring => spring.Chains).SelectMany(chain => chain.Bones).Any(bone => bone.name == BoneSpringDemoBuilder.VisualName), Is.False);
        }

        [Test]
        public void TheBackStrandRestsOnTheHeadSphereWhileTheBodySways()
        {
            var springs = BoneSpringDemoBuilder.PopulateScene(_scene, _setting);
            var body = _scene.GetRootGameObjects().First(root => root.name == BoneSpringDemoBuilder.BodyName).transform;
            var head = body.Find(BoneSpringDemoBuilder.HeadName);
            var limit = BoneSpringDemoBuilder.HeadRadius + _setting.Spec.CollisionRadius;
            var closest = float.MaxValue;

            for (var frame = 0; frame < 240; frame++)
            {
                body.localPosition = Vector3.right * BoneSpringDemoSway.Offset(frame * Step, BoneSpringDemoSway.DefaultAmplitude, BoneSpringDemoSway.DefaultMoveSeconds, BoneSpringDemoSway.DefaultHoldSeconds);
                foreach (var spring in springs)
                {
                    spring.Tick(Step);
                }

                var back = springs[0].Chains[0].State.Positions;
                for (var i = 1; i < back.Length; i++)
                {
                    var distance = Vector3.Distance(back[i], head.position);
                    Assert.That(distance, Is.GreaterThan(limit - Tolerance), $"frame {frame} node {i}");
                    closest = Mathf.Min(closest, distance);
                }
            }

            Assert.That(springs[0].ColliderShapes.Count, Is.EqualTo(2));
            Assert.That(closest, Is.LessThan(limit + 0.005f));
        }

        [Test]
        public void TheBodyMovesOnceEachWayAndThenHolds()
        {
            const float amplitude = 0.8f;
            const float move = 2f;
            const float hold = 1f;

            Assert.That(BoneSpringDemoSway.Offset(0f, amplitude, move, hold), Is.EqualTo(0f).Within(Tolerance));
            Assert.That(BoneSpringDemoSway.Offset(0.5f, amplitude, move, hold), Is.EqualTo(amplitude).Within(Tolerance));
            Assert.That(BoneSpringDemoSway.Offset(1.5f, amplitude, move, hold), Is.EqualTo(-amplitude).Within(Tolerance));
            Assert.That(BoneSpringDemoSway.Offset(2.5f, amplitude, move, hold), Is.EqualTo(0f));
            Assert.That(BoneSpringDemoSway.Offset(3.5f, amplitude, move, hold), Is.EqualTo(amplitude).Within(Tolerance));
        }

        [Test]
        public void TheScenePathComesFromTheArgument()
        {
            var arg = BoneSpringDemoBuilder.ScenePathArgument;

            Assert.That(BoneSpringDemoBuilder.ResolveScenePath(new[] { "Unity", arg, "Assets/Demo/Swing.unity" }), Is.EqualTo("Assets/Demo/Swing.unity"));
            Assert.Throws<ArgumentException>(() => BoneSpringDemoBuilder.ResolveScenePath(new[] { arg }));
            Assert.Throws<ArgumentException>(() => BoneSpringDemoBuilder.ResolveScenePath(new[] { arg, "-quit" }));
            Assert.Throws<ArgumentException>(() => BoneSpringDemoBuilder.ResolveScenePath(new[] { arg, "Assets/A.unity", arg, "Assets/B.unity" }));
            Assert.Throws<ArgumentException>(() => BoneSpringDemoBuilder.ResolveScenePath(new[] { arg, "Assets/../A.unity" }));
            Assert.Throws<ArgumentException>(() => BoneSpringDemoBuilder.ResolveScenePath(new[] { arg, "Packages/A.unity" }));
        }

        [Test]
        public void ASceneThatIsNotEmptyIsRefused()
        {
            var stray = new GameObject("Stray");
            SceneManager.MoveGameObjectToScene(stray, _scene);

            Assert.Throws<InvalidOperationException>(() => BoneSpringDemoBuilder.PopulateScene(_scene, _setting));
            Assert.Throws<ArgumentNullException>(() => BoneSpringDemoBuilder.PopulateScene(_scene, null));
        }

        private static Scene NewAdditive()
        {
            // 保存されていない Untitled シーンがあると Additive の NewScene は例外を投げ、batchmode のテストは Untitled から始まる。
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                if (string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path))
                {
                    var baseScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    EditorSceneManager.SaveScene(baseScene, BaseScenePath);
                    break;
                }
            }

            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        }
    }
}
