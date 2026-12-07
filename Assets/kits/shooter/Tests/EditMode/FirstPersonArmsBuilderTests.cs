using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shooter.Editor;
using Shooter.Runtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    public sealed class FirstPersonArmsBuilderTests
    {
        private readonly List<Object> _created = new List<Object>();
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = "Assets/__FirstPersonArmsBuilderTests_" + Guid.NewGuid().ToString("N");
        }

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
            AssetDatabase.DeleteAsset(_folder);
        }

        [Test]
        public void TheArmsAreCutFromTheBodyAndTheBodyIsDropped()
        {
            var prefab = FirstPersonArmsBuilder.Build(CreateSkinnedHuman(), _folder + "/Arms.prefab", _folder + "/Meshes");

            var renderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Assert.That(renderers.Select(r => r.name), Is.EquivalentTo(new[]
            {
                FirstPersonArmsBuilder.DefaultRightArmName,
                FirstPersonArmsBuilder.DefaultLeftArmName,
            }));
            Assert.That(FirstPersonArmSide.Find(prefab.transform, true).name, Is.EqualTo(FirstPersonArmsBuilder.DefaultRightArmName), "the right arm is marked");
            Assert.That(FirstPersonArmSide.Find(prefab.transform, false).name, Is.EqualTo(FirstPersonArmsBuilder.DefaultLeftArmName), "the left arm is marked");
            foreach (var renderer in renderers)
            {
                Assert.That(renderer.sharedMesh.triangles, Is.Not.Empty, renderer.name);
                Assert.That(AssetDatabase.GetAssetPath(renderer.sharedMesh), Does.StartWith(_folder + "/Meshes/"), renderer.name);
                Assert.That(renderer.updateWhenOffscreen, Is.True, renderer.name);
            }

            Assert.That(prefab.GetComponent<Animator>().runtimeAnimatorController, Is.Null);
            Assert.That(prefab.GetComponent<Animator>().cullingMode, Is.EqualTo(AnimatorCullingMode.AlwaysAnimate));
        }

        [Test]
        public void TheCutAtTheShoulderIsDrawnOutPastIt()
        {
            var prefab = FirstPersonArmsBuilder.Build(CreateSkinnedHuman(), _folder + "/Arms.prefab", _folder + "/Meshes");

            var right = ((SkinnedMeshRenderer)FirstPersonArmSide.Find(prefab.transform, true)).sharedMesh;
            var left = ((SkinnedMeshRenderer)FirstPersonArmSide.Find(prefab.transform, false)).sharedMesh;

            // 肩は x = ±0.18、肘は ±0.46 にあり、切り口は肘から肩への向きにその 1.5 倍だけ伸びる。
            Assert.That(right.bounds.min.x, Is.LessThan(0.18f - 0.3f));
            Assert.That(left.bounds.max.x, Is.GreaterThan(-0.18f + 0.3f));
            Assert.That(right.bounds.max.x, Is.EqualTo(0.73f).Within(1e-3f), "the hand end, which was open before the cut, stays");
        }

        [Test]
        public void ARigWithoutAHumanoidOrASkinIsRefused()
        {
            var generic = Track(new GameObject("Generic"));
            generic.AddComponent<Animator>();

            Assert.Throws<InvalidOperationException>(() => FirstPersonArmsBuilder.Build(generic, _folder + "/Arms.prefab", _folder + "/Meshes"));
            Assert.Throws<ArgumentNullException>(() => FirstPersonArmsBuilder.Build(null, _folder + "/Arms.prefab", _folder + "/Meshes"));
        }

        private GameObject CreateSkinnedHuman() => TestHumanoid.Create(_created);

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
