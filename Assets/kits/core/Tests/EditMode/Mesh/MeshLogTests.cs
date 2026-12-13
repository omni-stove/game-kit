using NUnit.Framework;

namespace GameKit.Meshes.Tests
{
    public sealed class MeshLogTests
    {
        [Test]
        public void ALevelLineShowsTrianglesAndError()
        {
            var mesh = MeshTestShapes.Sphere(8, 4);
            try
            {
                var lod = new MeshLod(2, mesh, 16, 0.0123f, 0.25f);

                Assert.AreEqual("[Mesh] 'Rock' LOD2: 16 triangles (25% of 64, target 25%), error 0.0123", MeshLog.Level("Rock", lod, 64));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void TheLoadedLineShowsTheVersion()
        {
            Assert.AreEqual("[Mesh] loaded meshopt 0.22 from /p/lib.so", MeshLog.LibraryLoaded("/p/lib.so", 220));
        }

        [Test]
        public void TheMissingLineSaysTheMeshIsKept()
        {
            Assert.AreEqual(
                "[Mesh] 'Rock' is kept as it is because meshopt is unavailable: no library",
                MeshLog.LibraryMissing("Rock", "no library"));
        }
    }
}
