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
        public void WithoutBakedClipsTheSceneHasNoBakedSkirts()
        {
            _deformer = ClothDemoBuilder.PopulateScene(_scene, _mesh, _setting);

            Assert.That(_scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ClothBakedPlayer>(true)), Is.Empty);
        }

        [Test]
        public void TheBakedSkirtsStandRightOfTheClothSkirtAndPlayTheRawAndTheCompressedClip()
        {
            var raw = ScriptableObject.CreateInstance<ClothBakedClip>();
            var compressed = ScriptableObject.CreateInstance<ClothDctClip>();
            try
            {
                _deformer = ClothDemoBuilder.PopulateScene(_scene, _mesh, _setting, raw, compressed);
                var roots = _scene.GetRootGameObjects();
                var cloth = roots.Single(root => root.name == ClothDemoBuilder.ClothName);
                var vat = roots.Single(root => root.name == ClothDemoBuilder.BakedRawName);
                var dct = roots.Single(root => root.name == ClothDemoBuilder.BakedCompressedName);
                var vatPlayer = vat.GetComponentsInChildren<ClothBakedPlayer>(true).Single();
                var dctPlayer = dct.GetComponentsInChildren<ClothBakedPlayer>(true).Single();
                var clothSkirt = cloth.transform.Find(ClothDemoBuilder.SkirtName);

                Assert.That(vat.transform.position.x, Is.GreaterThan(cloth.transform.position.x));
                Assert.That(dct.transform.position.x, Is.GreaterThan(vat.transform.position.x));
                Assert.That(vatPlayer.Clip, Is.SameAs(raw));
                Assert.That(vatPlayer.CompressedClip, Is.Null);
                Assert.That(dctPlayer.CompressedClip, Is.SameAs(compressed));
                Assert.That(dctPlayer.Clip, Is.Null);
                Assert.That(vatPlayer.PlayOnEnable, Is.True);
                Assert.That(dctPlayer.PlayOnEnable, Is.True);
                foreach (var player in new[] { vatPlayer, dctPlayer })
                {
                    Assert.That(player.name, Is.EqualTo(ClothDemoBuilder.SkirtName));
                    Assert.That(player.transform.localPosition, Is.EqualTo(clothSkirt.localPosition));
                    Assert.That(player.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(_mesh));
                    Assert.That(player.transform.parent.Find(ClothDemoBuilder.HipsName).GetComponent<ClothDemoSway>(), Is.Not.Null);
                    Assert.That(player.GetComponent<ClothDeformer>(), Is.Null);
                }

                Assert.That(roots.SelectMany(root => root.GetComponentsInChildren<ClothDeformer>(true)), Is.EqualTo(new[] { _deformer }));
            }
            finally
            {
                Object.DestroyImmediate(compressed);
                Object.DestroyImmediate(raw);
            }
        }

        [Test]
        public void TheBakeSpecLoopsOneSwayPeriodAfterWarmingUp()
        {
            var spec = ClothDemoBuilder.CreateBakeSpec();

            // 1.6 秒の揺れを 30fps で焼くと 48 コマで 1 周し、ループは最後のコマから始めへ戻る 1 コマを足して 1 周期になる。
            Assert.That(spec.FrameRate, Is.EqualTo(ClothDemoBuilder.BakeFrameRate));
            Assert.That(spec.FrameCount, Is.EqualTo(48));
            Assert.That(ClothBakedTime.Duration(spec.FrameRate, spec.FrameCount, true), Is.EqualTo(ClothDemoSway.DefaultPeriodSeconds).Within(1e-5));
            Assert.That(spec.WarmUpFrameCount, Is.EqualTo(96));
            Assert.That(spec.TexelLayout, Is.EqualTo(ClothTexelLayoutKind.GeometryImage));
            Assert.That(spec.ToleranceMillimeters, Is.EqualTo(ClothDemoBuilder.BakeToleranceMillimeters));
        }

        [Test]
        public void TheSwayClipMovesTheHipsLikeTheSwayComponent()
        {
            var clip = ClothDemoBuilder.CreateSwayClip(ClothDemoSway.DefaultPeriodSeconds);
            var root = new GameObject("Sway Probe");
            try
            {
                var hips = new GameObject(ClothDemoBuilder.HipsName).transform;
                hips.SetParent(root.transform, false);
                foreach (var time in new[] { 0f, 0.1f, 0.4f, 0.77f, 1.2f, 1.6f })
                {
                    clip.SampleAnimation(root, time);
                    var expected = ClothDemoSway.Offset(time, ClothDemoSway.DefaultAmplitude, ClothDemoSway.DefaultPeriodSeconds);
                    Assert.That(hips.localPosition.x, Is.EqualTo(expected).Within(1e-3f), $"time {time}");
                }

                Assert.That(clip.legacy, Is.True);
                Assert.That(clip.length, Is.GreaterThanOrEqualTo(ClothDemoSway.DefaultPeriodSeconds));
                Assert.Throws<ArgumentOutOfRangeException>(() => ClothDemoBuilder.CreateSwayClip(-1f));
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void BakingTheSkirtLeavesNoRigAndLoopsWithoutAJump()
        {
            var spec = ClothDemoBuilder.CreateBakeSpec();
            using var result = ClothDemoBuilder.BakeSkirt(_scene, _mesh, _setting, spec);
            var clip = result.Clip;

            Assert.That(_scene.GetRootGameObjects(), Is.Empty);
            Assert.That(clip.FrameCount, Is.EqualTo(spec.FrameCount));
            Assert.That(clip.VertexCount, Is.EqualTo(_mesh.vertexCount));
            Assert.That(clip.PositionTexture, Is.SameAs(result.Positions));
            // UV の並びで置くので、腰の輪の縫い目の両側の頂点は同じテクセルに置かれる。
            Assert.That(clip.Texels[0], Is.EqualTo(clip.Texels[ClothDemoBuilder.SkirtSegments]));

            var frames = ClothBakedPositionReader.Read(clip);
            var largestStep = 0d;
            for (var f = 1; f < frames.Length; f++)
            {
                largestStep = Math.Max(largestStep, LargestMove(clip, frames[f - 1], frames[f]));
            }

            var loopStep = LargestMove(clip, frames[frames.Length - 1], frames[0]);
            Assert.That(largestStep, Is.GreaterThan(0.001d), "the baked skirt sways");
            Assert.That(loopStep, Is.LessThanOrEqualTo(largestStep * 3d), "the step from the last frame back to the first");
        }

        [Test]
        public void TheBakedSkirtCompressesWithinItsTolerance()
        {
            var spec = ClothDemoBuilder.CreateBakeSpec();
            using var result = ClothDemoBuilder.BakeSkirt(_scene, _mesh, _setting, spec);
            var compression = ClothDctCompressor.Compress(result.Clip, ClothBakedPositionReader.Read(result.Clip), spec);
            try
            {
                Assert.That(compression.WithinTolerance, Is.True, compression.Describe("raw", "compressed"));
                Assert.That(compression.Ratio, Is.GreaterThan(1d));
                Assert.That(compression.Describe("raw", "compressed"), Does.StartWith(ClothDemoBuilder.LogTag));
                Assert.That(compression.Clip.FrameCount, Is.EqualTo(result.Clip.FrameCount));
            }
            finally
            {
                Object.DestroyImmediate(compression.Clip);
            }
        }

        [Test]
        public void TheBakedClipsSitNextToTheScene()
        {
            Assert.That(ClothDemoBuilder.BakedClipPath("Assets/Demo/Skirt.unity"), Is.EqualTo("Assets/Demo/ClothDemoSkirt_baked.asset"));
            Assert.That(ClothDemoBuilder.CompressedClipPath("Assets/Demo/Skirt.unity"), Is.EqualTo("Assets/Demo/ClothDemoSkirt_baked_Dct.asset"));
            Assert.Throws<ArgumentException>(() => ClothDemoBuilder.BakedClipPath("Packages/Demo/Skirt.unity"));
        }

        [Test]
        public void BakingNeedsEveryInput()
        {
            var spec = ClothDemoBuilder.CreateBakeSpec();

            Assert.Throws<ArgumentNullException>(() => ClothDemoBuilder.BakeSkirt(_scene, null, _setting, spec));
            Assert.Throws<ArgumentNullException>(() => ClothDemoBuilder.BakeSkirt(_scene, _mesh, null, spec));
            Assert.Throws<ArgumentNullException>(() => ClothDemoBuilder.BakeSkirt(_scene, _mesh, _setting, null));
            Assert.Throws<ArgumentException>(() => ClothDemoBuilder.BakeSkirt(default, _mesh, _setting, spec));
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

        // 頂点のテクセルごとに、2 つのフレームの間で動いた長さの最大を m で返す。
        private static double LargestMove(ClothBakedClip clip, float[] from, float[] to)
        {
            var size = clip.BoundsMax - clip.BoundsMin;
            var largest = 0d;
            foreach (var texel in clip.Texels)
            {
                var sum = 0d;
                for (var c = 0; c < 3; c++)
                {
                    var index = ((texel.y * clip.TextureWidth) + texel.x) * 3 + c;
                    var diff = ((double)to[index] - from[index]) * size[c];
                    sum += diff * diff;
                }

                largest = Math.Max(largest, Math.Sqrt(sum));
            }

            return largest;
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
