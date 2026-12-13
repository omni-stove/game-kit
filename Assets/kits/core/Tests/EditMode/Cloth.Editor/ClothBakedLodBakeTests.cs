using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using GameKit.Cloth.Tests;
using GameKit.Meshes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Editor.Tests
{
    public sealed class ClothBakedLodBakeTests
    {
        private const string PartId = "plane";
        private const int Columns = ClothTestMeshes.DefaultPlaneColumns;
        private const float FrameRate = 10f;
        private const float Duration = 0.3f;

        private readonly List<Object> _created = new List<Object>();
        private ClothTestRig _rig;
        private ClothDeformer _deformer;

        [SetUp]
        public void SetUp()
        {
            var mesh = ClothTestMeshes.CreatePlane();
            _rig = ClothTestMeshes.CreateRig(mesh);
            _rig.Root.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var pins = new float[mesh.vertexCount];
            for (var vertex = 0; vertex < pins.Length; vertex++)
            {
                pins[vertex] = vertex / (Columns + 1) == 0 ? ClothPart.FixedWeight : ClothPart.FreeWeight;
            }

            var part = new ClothPart(PartId);
            part.SetPinWeights(pins);
            var setting = Track(ScriptableObject.CreateInstance<ClothSetting>());
            setting.Mesh = mesh;
            setting.SetParts(new[] { part });
            ClothCooker.Cook(setting);

            _deformer = _rig.Root.AddComponent<ClothDeformer>();
            _deformer.Setting = setting;
        }

        [TearDown]
        public void TearDown()
        {
            if (_deformer != null)
            {
                _deformer.Deactivate();
            }

            _rig?.Dispose();
            _rig = null;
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
        public void TheCommandLineSpecReadsTheLodField()
        {
            var spec = ClothBakeCommandLine.ParseSpec(
                "{\"_duration\":0.5,\"_lod\":{\"_levels\":[{\"_ratio\":0.4,\"_maxError\":0.03}],\"_libraryFolder\":\"Native/Meshopt\"}}", "lod.json");

            Assert.That(spec.Duration, Is.EqualTo(0.5f));
            Assert.That(spec.MakesLods, Is.True);
            Assert.That(spec.Lod.Levels, Has.Count.EqualTo(1));
            Assert.That(spec.Lod.Levels[0].Ratio, Is.EqualTo(0.4f));
            Assert.That(spec.Lod.Levels[0].MaxError, Is.EqualTo(0.03f));
            Assert.That(spec.Lod.LibraryFolder, Is.EqualTo("Native/Meshopt"));
            Assert.That(spec.Lod.OptimizeVertexCache, Is.EqualTo(MeshLodSpec.DefaultOptimizeVertexCache));
        }

        [Test]
        public void ACommandLineSpecWithoutTheLodFieldMakesNoLods()
        {
            var spec = ClothBakeCommandLine.ParseSpec("{\"_duration\":0.5}", "plain.json");

            Assert.That(spec.MakesLods, Is.False);
            Assert.That(spec.Lod.IsEmpty, Is.True);
        }

        [TestCase("{\"_lod\":{\"_levels\":[{\"_ratio\":1.5,\"_maxError\":0.01}]}}")]
        [TestCase("{\"_lod\":{\"_levels\":[{\"_ratio\":0.5,\"_maxError\":0.01}],\"_optimizeVertexFetch\":true}}")]
        public void ABadLodFieldIsAnError(string json)
        {
            var e = Assert.Throws<ArgumentException>(() => ClothBakeCommandLine.ParseSpec(json, "bad-lod.json"));

            StringAssert.Contains("'bad-lod.json'", e.Message);
        }

        [Test]
        public void WithoutTheLibraryTheClothIsBakedWithoutLods()
        {
            var spec = Spec();
            spec.Lod = MissingLibraryLod();

            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Mesh\] .*meshopt is unavailable"));
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Cloth\] '.*' is baked without LODs because meshopt is unavailable: .*make meshopt"));
            using var result = ClothBaker.Bake(_deformer, spec);

            Assert.That(result.Clip.Lods, Is.Empty);
            Assert.That(result.Clip.FrameCount, Is.EqualTo(spec.FrameCount));
            Assert.That(result.Positions, Is.Not.Null);
            Assert.DoesNotThrow(result.Clip.Validate);
        }

        [Test]
        public void WithoutTheLibraryBuildLodsGivesNothingAndSaysHowToInstallIt()
        {
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Mesh\] "));
            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape(MeshoptLibrary.InstallHint)));

            var lods = ClothBaker.BuildLods(_rig.Mesh, MissingLibraryLod());

            Assert.That(lods, Is.Empty);
        }

        [Test]
        public void AnEmptyLodSpecBuildsNothingWithoutLookingForTheLibrary()
        {
            var lods = ClothBaker.BuildLods(_rig.Mesh, MeshLodSpec.Empty());

            Assert.That(lods, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void BuildLodsRejectsALodThatReordersTheVertices()
        {
            var lod = new MeshLodSpec { OptimizeVertexFetch = true };

            Assert.Throws<ArgumentException>(() => ClothBaker.BuildLods(_rig.Mesh, lod));
        }

        [Test]
        public void WithTheLibraryEveryLevelStaysWithinTheBakedVertices()
        {
            var probe = new MeshLodSpec();
            if (MeshoptLibrary.Load(probe.LibraryFolder, out var failure) == null)
            {
                Assert.Ignore("meshopt is not built here: " + failure);
            }

            var spec = Spec();
            var lod = new MeshLodSpec();
            lod.SetLevels(new[] { new MeshLodLevel(0.5f, 0.05f), new MeshLodLevel(0.25f, 0.1f) });
            spec.Lod = lod;
            using var result = ClothBaker.Bake(_deformer, spec);
            var clip = result.Clip;
            var source = _rig.Mesh;

            Assert.That(clip.Lods, Has.Count.EqualTo(3));
            Assert.That(clip.Lods[0].TriangleCount, Is.EqualTo(source.triangles.Length / 3));
            for (var level = 0; level < clip.Lods.Count; level++)
            {
                var indices = clip.Lods[level].CopySubMeshIndices(0);
                Assert.That(indices.Length % 3, Is.EqualTo(0), $"LOD{level}");
                Assert.That(indices.Length / 3, Is.EqualTo(clip.Lods[level].TriangleCount), $"LOD{level}");
                foreach (var index in indices)
                {
                    Assert.That(index, Is.InRange(0, source.vertexCount - 1), $"LOD{level}");
                }

                if (level > 0)
                {
                    Assert.That(clip.Lods[level].TriangleCount, Is.LessThanOrEqualTo(clip.Lods[level - 1].TriangleCount), $"LOD{level}");
                    Assert.That(clip.Lods[level].TargetRatio, Is.EqualTo(lod.Levels[level - 1].Ratio), $"LOD{level}");
                }
            }

            Assert.That(clip.SourceMesh, Is.SameAs(source));
            Assert.That(clip.VertexCount, Is.EqualTo(source.vertexCount));
            Assert.DoesNotThrow(clip.Validate);
        }

        [Test]
        public void ToBakedLodsTakesTheIndicesOfEachLevel()
        {
            var source = _rig.Mesh;
            var half = Track(Object.Instantiate(source));
            var triangles = source.triangles;
            var kept = new int[triangles.Length / 6 * 3];
            Array.Copy(triangles, kept, kept.Length);
            half.SetIndices(kept, MeshTopology.Triangles, 0);
            var result = new MeshLodResult(
                new[] { new MeshLod(0, source, triangles.Length / 3, 0f, 1f), new MeshLod(1, half, kept.Length / 3, 0.02f, 0.5f) }, null);

            var lods = ClothBaker.ToBakedLods(result, source);

            Assert.That(lods, Has.Length.EqualTo(2));
            Assert.That(lods[0].CopySubMeshIndices(0), Is.EqualTo(triangles));
            Assert.That(lods[1].CopySubMeshIndices(0), Is.EqualTo(kept));
            Assert.That(lods[1].TriangleCount, Is.EqualTo(kept.Length / 3));
            Assert.That(lods[1].Error, Is.EqualTo(0.02f));
            Assert.That(lods[1].TargetRatio, Is.EqualTo(0.5f));
        }

        [Test]
        public void ToBakedLodsRejectsALevelWithOtherVertices()
        {
            var source = _rig.Mesh;
            var other = Track(new Mesh { name = "other", vertices = new Vector3[3], triangles = new[] { 0, 1, 2 } });
            var result = new MeshLodResult(new[] { new MeshLod(0, other, 1, 0f, 1f) }, null);

            Assert.Throws<InvalidOperationException>(() => ClothBaker.ToBakedLods(result, source));
        }

        [Test]
        public void TheLodLineGivesTheTrianglesOfTheLevel()
        {
            var lod = new ClothBakedLod(new[] { new[] { 0, 1, 2, 2, 1, 3 } }, 2, 0.0125f, 0.5f);

            Assert.That(
                ClothBaker.LodLine("Flag_baked", 1, lod, 8),
                Is.EqualTo("[Cloth] 'Flag_baked' LOD1: 2 triangles (25% of 8, target 50%), error 0.0125"));
        }

        [Test]
        public void TheNoLodLineSaysHowToInstallTheLibraryOnce()
        {
            var missing = "no meshopt library at /x/libgamekit_meshopt.so; " + MeshoptLibrary.InstallHint;
            var unsupported = "meshopt has no library for WebGLPlayer; LODs are left as the source mesh";

            var line = ClothBaker.NoLodLine("Flag", missing);
            Assert.That(line, Does.StartWith("[Cloth] 'Flag' is baked without LODs"));
            Assert.That(Regex.Matches(line, Regex.Escape(MeshoptLibrary.InstallHint)).Count, Is.EqualTo(1));
            Assert.That(ClothBaker.NoLodLine("Flag", unsupported), Does.Contain(MeshoptLibrary.InstallHint));
        }

        private static ClothBakeSpec Spec()
        {
            return new ClothBakeSpec { FrameRate = FrameRate, Duration = Duration };
        }

        // 無いフォルダーを指して、make meshopt でライブラリを置いた環境でも、ライブラリの無いときの道を通す。
        private static MeshLodSpec MissingLibraryLod()
        {
            var lod = new MeshLodSpec
            {
                LibraryFolder = Path.Combine(Path.GetTempPath(), "GameKitNoMeshopt_" + Guid.NewGuid().ToString("N")),
            };
            lod.SetLevels(new[] { new MeshLodLevel(0.5f, 0.05f) });
            return lod;
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
