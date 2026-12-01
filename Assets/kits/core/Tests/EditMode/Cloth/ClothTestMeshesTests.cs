using NUnit.Framework;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothTestMeshesTests
    {
        private const float _tolerance = 1e-5f;

        [Test]
        public void ThePlaneHasAVertexAtEveryGridCorner()
        {
            var mesh = ClothTestMeshes.CreatePlane();
            try
            {
                Assert.That(mesh.vertexCount, Is.EqualTo(81));
                Assert.That(mesh.triangles.Length, Is.EqualTo(8 * 8 * 6));
                Assert.That(mesh.bindposes.Length, Is.EqualTo(ClothTestMeshes.BoneCount));
                Assert.That(mesh.vertices[0], Is.EqualTo(new Vector3(-0.5f, 0f, 0f)));
                Assert.That(mesh.vertices[80], Is.EqualTo(new Vector3(0.5f, -1f, 0f)));
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void ThePlaneWeightMovesFromTheUpperBoneToTheLowerBoneDownTheRows()
        {
            var mesh = ClothTestMeshes.CreatePlane(2, 4);
            try
            {
                var weights = mesh.boneWeights;

                AssertBoneWeights(weights[ClothTestMeshes.VertexIndex(0, 1, 2)], 1f, 0f);
                AssertBoneWeights(weights[ClothTestMeshes.VertexIndex(1, 1, 2)], 0.75f, 0.25f);
                AssertBoneWeights(weights[ClothTestMeshes.VertexIndex(2, 1, 2)], 0.5f, 0.5f);
                AssertBoneWeights(weights[ClothTestMeshes.VertexIndex(3, 1, 2)], 0.25f, 0.75f);
                AssertBoneWeights(weights[ClothTestMeshes.VertexIndex(4, 1, 2)], 0f, 1f);
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void TheSkirtKeepsASeamColumnLikeARealMesh()
        {
            var mesh = ClothTestMeshes.CreateSkirt();
            try
            {
                var vertices = mesh.vertices;
                Assert.That(mesh.vertexCount, Is.EqualTo(17 * 7));
                Assert.That(mesh.triangles.Length, Is.EqualTo(16 * 6 * 6));
                Assert.That(Vector3.Distance(vertices[0], vertices[16]), Is.LessThan(_tolerance));
                Assert.That(vertices[0], Is.EqualTo(new Vector3(0f, 0f, ClothTestMeshes.DefaultSkirtTopRadius)));
                var hem = vertices[ClothTestMeshes.VertexIndex(6, 0, 16)];
                Assert.That(hem.y, Is.EqualTo(-ClothTestMeshes.DefaultSkirtHeight).Within(_tolerance));
                Assert.That(hem.z, Is.EqualTo(ClothTestMeshes.DefaultSkirtBottomRadius).Within(_tolerance));
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void TheSkirtWaistFollowsTheUpperBoneAndTheHemTheLowerBone()
        {
            var mesh = ClothTestMeshes.CreateSkirt();
            try
            {
                var weights = mesh.boneWeights;

                AssertBoneWeights(weights[ClothTestMeshes.VertexIndex(0, 5, 16)], 1f, 0f);
                AssertBoneWeights(weights[ClothTestMeshes.VertexIndex(3, 5, 16)], 0.5f, 0.5f);
                AssertBoneWeights(weights[ClothTestMeshes.VertexIndex(6, 5, 16)], 0f, 1f);
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void TheRigPlacesTheBonesWhereTheBindPosesSay()
        {
            using var rig = ClothTestMeshes.CreateRig(ClothTestMeshes.CreatePlane());

            Assert.That(rig.Bones.Length, Is.EqualTo(ClothTestMeshes.BoneCount));
            Assert.That(rig.Bones[0].position, Is.EqualTo(Vector3.zero));
            Assert.That(Vector3.Distance(rig.Bones[1].position, new Vector3(0f, -ClothTestMeshes.DefaultPlaneHeight, 0f)), Is.LessThan(_tolerance));
            Assert.That(rig.Renderer.sharedMesh, Is.SameAs(rig.Mesh));
            Assert.That(rig.Renderer.bones, Is.EqualTo(rig.Bones));
        }

        private static void AssertBoneWeights(BoneWeight weight, float upper, float lower)
        {
            Assert.That(WeightOf(weight, 0), Is.EqualTo(upper).Within(_tolerance));
            Assert.That(WeightOf(weight, 1), Is.EqualTo(lower).Within(_tolerance));
            Assert.That(weight.weight0, Is.GreaterThanOrEqualTo(weight.weight1));
        }

        private static float WeightOf(BoneWeight weight, int bone)
        {
            var total = 0f;
            if (weight.boneIndex0 == bone)
            {
                total += weight.weight0;
            }

            if (weight.boneIndex1 == bone)
            {
                total += weight.weight1;
            }

            return total;
        }
    }
}
