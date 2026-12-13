using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityObject = UnityEngine.Object;

namespace GameKit.Meshes.Tests
{
    public sealed class MeshLodBuilderTests
    {
        private readonly List<UnityObject> _made = new List<UnityObject>();
        private string _emptyFolder;

        [SetUp]
        public void SetUp()
        {
            _emptyFolder = Path.Combine(Path.GetTempPath(), "gamekit-meshopt-" + Path.GetRandomFileName());
            Directory.CreateDirectory(_emptyFolder);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var made in _made)
            {
                if (made)
                {
                    UnityObject.DestroyImmediate(made);
                }
            }

            _made.Clear();
            Directory.Delete(_emptyFolder, true);
        }

        [Test]
        public void WithoutTheLibraryTheSourceMeshComesBackAndTheWayToInstallIsLogged()
        {
            var sphere = Keep(MeshTestShapes.Sphere(24, 12));
            var spec = new MeshLodSpec { LibraryFolder = _emptyFolder };
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Mesh\] 'TestSphere' is kept as it is because meshopt is unavailable: no meshopt library at .*; run make meshopt"));

            var result = MeshLodBuilder.Build(sphere, spec);

            Assert.IsFalse(result.Simplified);
            Assert.AreEqual(1, result.Levels.Count);
            Assert.AreSame(sphere, result.Levels[0].Mesh);
            Assert.AreEqual(0, result.Levels[0].Level);
            Assert.AreEqual(24 * 12 * 2, result.Levels[0].TriangleCount);
            Assert.AreEqual(0f, result.Levels[0].Error);
            StringAssert.Contains(MeshoptLibrary.InstallHint, result.Failure);
            StringAssert.Contains(MeshoptPaths.LibraryFileName(MeshoptPaths.Current), result.Failure);
        }

        [Test]
        public void WithoutTheLibraryTheSourceMeshIsLeftUntouched()
        {
            var sphere = Keep(MeshTestShapes.Sphere(16, 8));
            var before = sphere.triangles;
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Mesh\] "));

            MeshLodBuilder.Build(sphere, new MeshLodSpec { LibraryFolder = _emptyFolder });

            CollectionAssert.AreEqual(before, sphere.triangles);
        }

        [Test]
        public void EachLevelHasFewerTrianglesAndKeepsTheSameVertices()
        {
            var native = LoadOrIgnore();
            var sphere = Keep(MeshTestShapes.Sphere(64, 32));
            var sourceTriangles = 64 * 32 * 2;

            var result = MeshLodBuilder.Build(sphere, new MeshLodSpec(), native);
            foreach (var lod in result.Levels)
            {
                Keep(lod.Mesh);
            }

            Assert.IsTrue(result.Simplified);
            Assert.AreEqual(4, result.Levels.Count);
            Assert.AreEqual(sourceTriangles, result.Levels[0].TriangleCount);
            Assert.AreEqual(0f, result.Levels[0].Error);
            Assert.AreEqual("TestSphere_LOD0", result.Levels[0].Mesh.name);
            for (var i = 1; i < result.Levels.Count; i++)
            {
                var lod = result.Levels[i];
                Assert.AreEqual(i, lod.Level);
                Assert.AreEqual($"TestSphere_LOD{i}", lod.Mesh.name);
                Assert.Less(lod.TriangleCount, result.Levels[i - 1].TriangleCount, $"LOD{i} has no fewer triangles than LOD{i - 1}");
                Assert.Greater(lod.TriangleCount, 0);
                Assert.AreEqual(lod.TriangleCount, lod.Mesh.triangles.Length / 3);
                Assert.LessOrEqual(lod.Error, new MeshLodSpec().Levels[i - 1].MaxError + 1e-6f);
            }

            // 細かい球は誤差の上限の中でほぼ割合まで減らせるので、狙った数から大きく離れない
            Assert.LessOrEqual(result.Levels[1].TriangleCount, sourceTriangles * 6 / 10);
            Assert.LessOrEqual(result.Levels[3].TriangleCount, sourceTriangles / 4);

            var sourceVertices = sphere.vertices;
            foreach (var lod in result.Levels)
            {
                CollectionAssert.AreEqual(sourceVertices, lod.Mesh.vertices, $"LOD{lod.Level} does not share the source vertices");
                Assert.AreNotSame(sphere, lod.Mesh);
            }
        }

        [Test]
        public void AZeroErrorLimitStopsBeforeTheRatio()
        {
            var native = LoadOrIgnore();
            var sphere = Keep(MeshTestShapes.Sphere(32, 16));
            var spec = new MeshLodSpec();
            spec.SetLevels(new[] { new MeshLodLevel(0.1f, 0f) });

            var result = MeshLodBuilder.Build(sphere, spec, native);
            foreach (var lod in result.Levels)
            {
                Keep(lod.Mesh);
            }

            // 曲面の三角形はどれを潰しても形が変わるので、誤差 0 では割合まで減らない
            Assert.Greater(result.Levels[1].TriangleCount, MeshLodBuilder.TargetIndexCount(32 * 16 * 6, 0.1f) / 3);
        }

        [Test]
        public void VertexFetchReordersEveryLevelTheSameWay()
        {
            var native = LoadOrIgnore();
            var sphere = Keep(MeshTestShapes.Sphere(32, 16));
            var spec = new MeshLodSpec { OptimizeVertexFetch = true };

            var result = MeshLodBuilder.Build(sphere, spec, native);
            foreach (var lod in result.Levels)
            {
                Keep(lod.Mesh);
            }

            var vertices = result.Levels[0].Mesh.vertices;
            Assert.AreEqual(sphere.vertexCount, vertices.Length);
            foreach (var lod in result.Levels)
            {
                CollectionAssert.AreEqual(vertices, lod.Mesh.vertices);
                Assert.Less(Max(lod.Mesh.triangles), vertices.Length);
            }

            Assert.Less(result.Levels[result.Levels.Count - 1].TriangleCount, result.Levels[0].TriangleCount);
        }

        [TestCase(0, 0.5f, 0)]
        [TestCase(3, 0.5f, 3)]
        [TestCase(30, 0.5f, 15)]
        [TestCase(30, 0.25f, 9)]
        [TestCase(300, 0.125f, 39)]
        [TestCase(300, 1f, 300)]
        public void TargetIndexCountIsWholeTriangles(int indexCount, float ratio, int expected)
        {
            Assert.AreEqual(expected, MeshLodBuilder.TargetIndexCount(indexCount, ratio));
        }

        private static int Max(int[] values)
        {
            var max = 0;
            foreach (var value in values)
            {
                max = Mathf.Max(max, value);
            }

            return max;
        }

        private static MeshoptNative LoadOrIgnore()
        {
            var native = MeshoptLibrary.Load(MeshLodSpec.DefaultLibraryFolder, out var failure);
            if (native == null)
            {
                Assert.Ignore("meshopt is not built here: " + failure);
            }

            return native;
        }

        private T Keep<T>(T made)
            where T : UnityObject
        {
            _made.Add(made);
            return made;
        }
    }
}
