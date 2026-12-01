using System;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothWeldTests
    {
        [Test]
        public void APlaneWithoutSeamsKeepsOneParticlePerVertex()
        {
            var mesh = ClothTestMeshes.CreatePlane();
            try
            {
                var weld = ClothWeld.Weld(mesh.vertices, mesh.triangles, ClothPart.DefaultWeldDistance);

                Assert.That(weld.Mesh.ParticleCount, Is.EqualTo(81));
                Assert.That(weld.Mesh.TriangleCount, Is.EqualTo(128));
                for (var vertex = 0; vertex < 81; vertex++)
                {
                    Assert.That(weld.VertexToParticle[vertex], Is.EqualTo(vertex));
                    Assert.That(weld.Mesh.Sources[vertex], Is.EqualTo(vertex));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void TheSkirtSeamColumnJoinsTheFirstColumn()
        {
            var mesh = ClothTestMeshes.CreateSkirt();
            try
            {
                var weld = ClothWeld.Weld(mesh.vertices, mesh.triangles, ClothPart.DefaultWeldDistance);

                Assert.That(weld.Mesh.ParticleCount, Is.EqualTo(16 * 7));
                Assert.That(weld.Mesh.TriangleCount, Is.EqualTo(16 * 6 * 2));
                for (var ring = 0; ring <= 6; ring++)
                {
                    var first = weld.VertexToParticle[ClothTestMeshes.VertexIndex(ring, 0, 16)];
                    Assert.That(weld.VertexToParticle[ClothTestMeshes.VertexIndex(ring, 16, 16)], Is.EqualTo(first));
                    Assert.That(weld.Mesh.Sources[first], Is.EqualTo(ClothTestMeshes.VertexIndex(ring, 0, 16)));
                }

                Assert.That(weld.VertexToParticle[ClothTestMeshes.VertexIndex(1, 0, 16)], Is.EqualTo(16));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void AZeroWeldDistanceLeavesTheSkirtSeamOpen()
        {
            var mesh = ClothTestMeshes.CreateSkirt();
            try
            {
                var weld = ClothWeld.Weld(mesh.vertices, mesh.triangles, 0f);

                Assert.That(weld.Mesh.ParticleCount, Is.EqualTo(17 * 7));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void AZeroWeldDistanceStillJoinsVerticesAtTheSamePosition()
        {
            var positions = new[] { Vector3.zero, Vector3.right, Vector3.up, Vector3.right, new Vector3(1f, 1f, 0f) };
            var weld = ClothWeld.Weld(positions, new[] { 0, 1, 2, 3, 4, 2 }, 0f);

            Assert.That(weld.Mesh.ParticleCount, Is.EqualTo(4));
            Assert.That(weld.VertexToParticle[3], Is.EqualTo(1));
            Assert.That(weld.VertexToParticle[4], Is.EqualTo(3));
            Assert.That(weld.Mesh.Triangles, Is.EqualTo(new[] { 0, 1, 2, 1, 3, 2 }));
        }

        [Test]
        public void TheBackFaceOfADoubleSidedMeshDoesNotAddTriangles()
        {
            var positions = new[] { Vector3.zero, Vector3.right, Vector3.up, Vector3.zero, Vector3.right, Vector3.up };
            var weld = ClothWeld.Weld(positions, new[] { 0, 1, 2, 3, 5, 4 }, ClothPart.DefaultWeldDistance);

            Assert.That(weld.Mesh.ParticleCount, Is.EqualTo(3));
            Assert.That(weld.Mesh.Triangles, Is.EqualTo(new[] { 0, 1, 2 }));
        }

        [Test]
        public void TrianglesThatCollapseIntoAnEdgeAreDropped()
        {
            var positions = new[] { Vector3.zero, new Vector3(0.00001f, 0f, 0f), Vector3.up, Vector3.right };
            var weld = ClothWeld.Weld(positions, new[] { 0, 1, 2, 0, 3, 2 }, ClothPart.DefaultWeldDistance);

            Assert.That(weld.Mesh.ParticleCount, Is.EqualTo(3));
            Assert.That(weld.Mesh.Triangles, Is.EqualTo(new[] { 0, 2, 1 }));
        }

        [Test]
        public void VerticesNoTriangleUsesAreLeftOut()
        {
            var positions = new[] { new Vector3(5f, 5f, 5f), Vector3.zero, Vector3.right, Vector3.up };
            var weld = ClothWeld.Weld(positions, new[] { 1, 2, 3 }, ClothPart.DefaultWeldDistance);

            Assert.That(weld.VertexToParticle[0], Is.EqualTo(ClothWeldResult.Unused));
            Assert.That(weld.VertexToParticle[1], Is.EqualTo(0));
            Assert.That(weld.Mesh.ParticleCount, Is.EqualTo(3));
        }

        [Test]
        public void BadInputIsRefused()
        {
            var positions = new[] { Vector3.zero, Vector3.right, Vector3.up };

            Assert.Throws<ArgumentException>(() => ClothWeld.Weld(positions, new[] { 0, 1, 3 }, 0f));
            Assert.Throws<ArgumentException>(() => ClothWeld.Weld(positions, new[] { 0, 1 }, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothWeld.Weld(positions, new[] { 0, 1, 2 }, -1f));
            Assert.Throws<ArgumentException>(() => ClothWeld.Weld(new[] { Vector3.zero, Vector3.right, new Vector3(float.NaN, 0f, 0f) }, new[] { 0, 1, 2 }, 0f));
        }
    }
}
