using System;
using System.Linq;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Editor.Tests
{
    // シーンを保存する BuildScene はプロジェクトのファイルを書き換えるので、-executeMethod GameKit.Cloth.Editor.ClothDemoBuilder.Build で確かめる。
    public sealed class ClothDemoBuilderTests
    {
        // Assets の外に置くので、保存してもアセットにはならない。
        private const string BaseScenePath = "Temp/ClothDemoTestBase.unity";
        private const float Step = 1f / 60f;
        private const float Tolerance = 1e-3f;

        private Scene _scene;
        private Mesh _mesh;
        private ClothSetting _setting;
        private ClothDeformer _deformer;

        [SetUp]
        public void SetUp()
        {
            _scene = NewAdditive();
            _mesh = ClothDemoBuilder.CreateSkirtMesh();
            _setting = ClothDemoBuilder.CreateSetting(_mesh);
        }

        [TearDown]
        public void TearDown()
        {
            if (_deformer != null)
            {
                _deformer.Deactivate();
            }

            if (_scene.IsValid())
            {
                EditorSceneManager.CloseScene(_scene, true);
            }

            Object.DestroyImmediate(_setting);
            Object.DestroyImmediate(_mesh);
        }

        [Test]
        public void TheSceneHasAPlainSkirtOnTheLeftAndAClothSkirtOnTheRight()
        {
            _deformer = ClothDemoBuilder.PopulateScene(_scene, _mesh, _setting);
            var roots = _scene.GetRootGameObjects();
            var plain = roots.Single(root => root.name == ClothDemoBuilder.PlainName);
            var cloth = roots.Single(root => root.name == ClothDemoBuilder.ClothName);

            Assert.That(plain.transform.position.x, Is.LessThan(0f));
            Assert.That(cloth.transform.position.x, Is.GreaterThan(0f));
            Assert.That(plain.GetComponentsInChildren<ClothDeformer>(true), Is.Empty);
            Assert.That(cloth.GetComponentsInChildren<ClothDeformer>(true), Is.EqualTo(new[] { _deformer }));
            Assert.That(_deformer.Setting, Is.SameAs(_setting));
            Assert.That(_deformer.SolverKind, Is.EqualTo(ClothDeformer.DefaultSolverKind));
            Assert.That(plain.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh, Is.SameAs(_mesh));
            Assert.That(cloth.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh, Is.SameAs(_mesh));
            Assert.That(plain.transform.Find(ClothDemoBuilder.HipsName).GetComponent<ClothDemoSway>(), Is.Not.Null);
            Assert.That(cloth.transform.Find(ClothDemoBuilder.HipsName).GetComponent<ClothDemoSway>(), Is.Not.Null);
            Assert.That(roots.Count(root => root.GetComponent<ClothStatsLog>() != null), Is.EqualTo(1));
        }

        [Test]
        public void BothSkirtsHaveTheSameLegCollidersAndTheClothPartUsesThem()
        {
            _deformer = ClothDemoBuilder.PopulateScene(_scene, _mesh, _setting);
            var roots = _scene.GetRootGameObjects();
            var plain = roots.Single(root => root.name == ClothDemoBuilder.PlainName);
            var cloth = roots.Single(root => root.name == ClothDemoBuilder.ClothName);

            var plainIds = plain.GetComponentsInChildren<ClothCollider>(true).Select(collider => collider.Id).OrderBy(id => id, StringComparer.Ordinal);
            var ids = cloth.GetComponentsInChildren<ClothCollider>(true).Select(collider => collider.Id).OrderBy(id => id, StringComparer.Ordinal);
            Assert.That(ids, Is.EqualTo(new[] { ClothDemoBuilder.LeftLegColliderId, ClothDemoBuilder.RightLegColliderId }));
            Assert.That(plainIds, Is.EqualTo(ids));
            Assert.That(_setting.Parts, Has.Count.EqualTo(1));
            Assert.That(_setting.Parts[0].Collision.ColliderIds, Is.EquivalentTo(ids));
        }

        [Test]
        public void TheSkirtSettingIsCookedForTheSkirtMeshWithItsWaistFixed()
        {
            var part = _setting.Parts[0];
            var cooked = _setting.FindCooked(part.Id);

            Assert.That(part.Id, Is.EqualTo(ClothPresetDefaults.SkirtId));
            Assert.That(_setting.Mesh, Is.SameAs(_mesh));
            Assert.That(cooked.IsCookedFor(_mesh.vertexCount), Is.True);
            Assert.That(_mesh.vertexCount, Is.EqualTo((ClothDemoBuilder.SkirtSegments + 1) * (ClothDemoBuilder.SkirtRings + 1)));
            Assert.That(_mesh.bindposes, Is.EqualTo(new[] { Matrix4x4.identity }));
            for (var column = 0; column <= ClothDemoBuilder.SkirtSegments; column++)
            {
                Assert.That(part.PinWeightAt(column), Is.EqualTo(ClothPart.FixedWeight), $"waist vertex {column}");
                var hem = (ClothDemoBuilder.SkirtRings * (ClothDemoBuilder.SkirtSegments + 1)) + column;
                Assert.That(part.PinWeightAt(hem), Is.EqualTo(ClothPart.FreeWeight), $"hem vertex {hem}");
            }
        }

        [Test]
        public void TheClothSkirtSwaysBehindTheHipsAndStaysOutOfTheLegs()
        {
            _deformer = ClothDemoBuilder.PopulateScene(_scene, _mesh, _setting);
            _deformer.SolverKind = ClothSolverKind.Cpu;
            Assert.That(_deformer.Activate(), Is.True);
            var cloth = _scene.GetRootGameObjects().Single(root => root.name == ClothDemoBuilder.ClothName).transform;
            var hips = cloth.Find(ClothDemoBuilder.HipsName);
            var legs = cloth.GetComponentsInChildren<ClothCollider>();
            var thickness = _setting.Parts[0].Collision.Thickness;
            var origin = hips.localPosition;
            var hem = ClothDemoBuilder.SkirtRings * (ClothDemoBuilder.SkirtSegments + 1);
            var source = _mesh.vertices;
            var largestLag = 0f;

            for (var frame = 0; frame < 240; frame++)
            {
                var offset = ClothDemoSway.Offset(frame * Step, ClothDemoSway.DefaultAmplitude, ClothDemoSway.DefaultPeriodSeconds);
                hips.localPosition = origin + (Vector3.right * offset);
                _deformer.Advance(Step);

                var vertices = _deformer.DeformedMesh.vertices;
                var toWorld = _deformer.transform.localToWorldMatrix;
                foreach (var leg in legs)
                {
                    var shape = leg.GetWorldShape();
                    foreach (var vertex in vertices)
                    {
                        var world = (float3)toWorld.MultiplyPoint3x4(vertex);
                        var distance = math.distance(world, shape.ClosestPointOnAxis(world));
                        Assert.That(distance, Is.GreaterThan(shape.Radius + thickness - Tolerance), $"frame {frame}, leg '{leg.Id}'");
                    }
                }

                for (var column = 0; column <= ClothDemoBuilder.SkirtSegments; column++)
                {
                    var rigid = source[hem + column].x + offset;
                    largestLag = Mathf.Max(largestLag, Mathf.Abs(vertices[hem + column].x - rigid));
                }
            }

            Assert.That(largestLag, Is.GreaterThan(0.01f), "the hem sways apart from the rigid skirt");
        }

        [Test]
        public void TheScenePathComesFromTheArgument()
        {
            var arg = ClothDemoBuilder.ScenePathArgument;

            Assert.That(arg, Is.EqualTo("-clothDemoScenePath"));
            Assert.That(ClothDemoBuilder.ResolveScenePath(new[] { "Unity", "-batchmode" }), Is.EqualTo(ClothDemoBuilder.DefaultScenePath));
            Assert.That(ClothDemoBuilder.ResolveScenePath(new[] { "Unity", arg, "Assets/Demo/Skirt.unity" }), Is.EqualTo("Assets/Demo/Skirt.unity"));
            Assert.That(ClothDemoBuilder.ResolveScenePath(new[] { arg, "Assets\\Demo\\Skirt.unity" }), Is.EqualTo("Assets/Demo/Skirt.unity"));
            Assert.Throws<ArgumentException>(() => ClothDemoBuilder.ResolveScenePath(new[] { arg }));
            Assert.Throws<ArgumentException>(() => ClothDemoBuilder.ResolveScenePath(new[] { arg, "-quit" }));
            Assert.Throws<ArgumentException>(() => ClothDemoBuilder.ResolveScenePath(new[] { arg, "Assets/A.unity", arg, "Assets/B.unity" }));
            Assert.Throws<ArgumentException>(() => ClothDemoBuilder.ResolveScenePath(new[] { arg, "Assets/../A.unity" }));
            Assert.Throws<ArgumentException>(() => ClothDemoBuilder.ResolveScenePath(new[] { arg, "Packages/A.unity" }));
            Assert.Throws<ArgumentException>(() => ClothDemoBuilder.ResolveScenePath(new[] { arg, "Assets/A.asset" }));
        }

        [Test]
        public void TheAssetsSitNextToTheScene()
        {
            Assert.That(ClothDemoBuilder.SkirtMeshPath("Assets/Demo/Skirt.unity"), Is.EqualTo("Assets/Demo/ClothDemoSkirt.asset"));
            Assert.That(ClothDemoBuilder.SettingPath("Assets/Demo/Skirt.unity"), Is.EqualTo("Assets/Demo/ClothDemoSkirt_skirt.asset"));
            Assert.Throws<ArgumentException>(() => ClothDemoBuilder.SkirtMeshPath("Packages/Demo/Skirt.unity"));
            Assert.Throws<ArgumentException>(() => ClothDemoBuilder.SettingPath("Assets/Demo/../Skirt.unity"));
            Assert.Throws<ArgumentException>(() => ClothDemoBuilder.BuildScene("Assets/Demo/Skirt.asset"));
        }

        [Test]
        public void ASceneThatIsNotEmptyIsRefused()
        {
            var stray = new GameObject("Stray");
            SceneManager.MoveGameObjectToScene(stray, _scene);

            Assert.Throws<InvalidOperationException>(() => ClothDemoBuilder.PopulateScene(_scene, _mesh, _setting));
            Assert.Throws<ArgumentNullException>(() => ClothDemoBuilder.PopulateScene(_scene, null, _setting));
            Assert.Throws<ArgumentNullException>(() => ClothDemoBuilder.PopulateScene(_scene, _mesh, null));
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
