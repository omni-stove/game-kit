using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace GameKit.Cloth
{
    // 頂点ごとの骨の数は 4 を超えることがあるので、Mesh.GetAllBoneWeights と同じ「開始位置と個数」の並びで重みを持つ。
    [BurstCompile]
    internal struct ClothSkinJob : IJobParallelFor
    {
        private const float WeightEpsilon = 1e-8f;

        [ReadOnly]
        public NativeArray<float4x4> SkinMatrices;

        [ReadOnly]
        public NativeArray<int> WeightStarts;

        [ReadOnly]
        public NativeArray<byte> WeightCounts;

        [ReadOnly]
        public NativeArray<BoneWeight1> Weights;

        [ReadOnly]
        public NativeArray<float3> BindPositions;

        [ReadOnly]
        public NativeArray<float3> BindNormals;

        [ReadOnly]
        public NativeArray<float4> BindTangents;

        public bool SkinNormals;
        public bool SkinTangents;

        [WriteOnly]
        public NativeArray<float3> Positions;

        [WriteOnly]
        public NativeArray<float3> Normals;

        [WriteOnly]
        public NativeArray<float4> Tangents;

        public void Execute(int index)
        {
            var start = WeightStarts[index];
            var count = WeightCounts[index];
            var matrix = float4x4.zero;
            var total = 0f;
            for (var k = 0; k < count; k++)
            {
                var weight = Weights[start + k];
                matrix += SkinMatrices[weight.boneIndex] * weight.weight;
                total += weight.weight;
            }

            // 重みの無い頂点は GPU スキニングと同じく先頭の骨に付ける。原点へ潰すと面が裂けて見える。
            matrix = total > WeightEpsilon ? matrix * (1f / total) : SkinMatrices[0];

            Positions[index] = math.transform(matrix, BindPositions[index]);
            if (SkinNormals)
            {
                Normals[index] = math.normalizesafe(math.rotate(matrix, BindNormals[index]));
            }

            if (SkinTangents)
            {
                var tangent = BindTangents[index];
                Tangents[index] = new float4(math.normalizesafe(math.rotate(matrix, tangent.xyz)), tangent.w);
            }
        }
    }

    [BurstCompile]
    internal struct ClothBindJob : IJob
    {
        [ReadOnly]
        public NativeArray<float3> Particles;

        [ReadOnly]
        public NativeArray<int> BoundVertices;

        [ReadOnly]
        public NativeArray<ClothVertexBinding> Bindings;

        public float4x4 WorldToLocal;

        // 部位ごとに同じ頂点配列へ順に書くので、並列にせず 1 本で回す。
        public NativeArray<float3> Positions;

        public void Execute()
        {
            for (var i = 0; i < Bindings.Length; i++)
            {
                var binding = Bindings[i];
                var a = math.transform(WorldToLocal, Particles[binding.ParticleA]);
                var b = math.transform(WorldToLocal, Particles[binding.ParticleB]);
                var c = math.transform(WorldToLocal, Particles[binding.ParticleC]);
                var barycentric = (float3)binding.Barycentric;
                var surface = a * barycentric.x + b * barycentric.y + c * barycentric.z;
                if (binding.NormalOffset != 0f)
                {
                    surface += math.normalizesafe(math.cross(b - a, c - a)) * binding.NormalOffset;
                }

                Positions[BoundVertices[i]] = surface;
            }
        }
    }

    // 頂点ごとに面の向きを足すと UV の継ぎ目で分かれた頂点どうしで法線がずれて陰に段差が出るので、同じ粒子に付く頂点を 1 つの組にまとめて足す。
    [BurstCompile]
    internal struct ClothNormalJob : IJob
    {
        [ReadOnly]
        public NativeArray<float3> Positions;

        [ReadOnly]
        public NativeArray<int> Triangles;

        [ReadOnly]
        public NativeArray<int> NormalGroups;

        [ReadOnly]
        public NativeArray<int> ClothVertices;

        public bool HasTangents;

        public NativeArray<float3> GroupSums;
        public NativeArray<float3> Normals;
        public NativeArray<float4> Tangents;

        public void Execute()
        {
            for (var g = 0; g < GroupSums.Length; g++)
            {
                GroupSums[g] = float3.zero;
            }

            for (var t = 0; t < Triangles.Length; t += 3)
            {
                var ia = Triangles[t];
                var ib = Triangles[t + 1];
                var ic = Triangles[t + 2];
                var a = Positions[ia];
                var face = math.cross(Positions[ib] - a, Positions[ic] - a);
                Accumulate(ia, face);
                Accumulate(ib, face);
                Accumulate(ic, face);
            }

            for (var i = 0; i < ClothVertices.Length; i++)
            {
                var vertex = ClothVertices[i];
                var normal = math.normalizesafe(GroupSums[NormalGroups[vertex]], Normals[vertex]);
                Normals[vertex] = normal;
                if (!HasTangents)
                {
                    continue;
                }

                var tangent = Tangents[vertex];
                var along = math.normalizesafe(tangent.xyz - normal * math.dot(normal, tangent.xyz), tangent.xyz);
                Tangents[vertex] = new float4(along, tangent.w);
            }
        }

        private void Accumulate(int vertex, float3 face)
        {
            var group = NormalGroups[vertex];
            if (group >= 0)
            {
                GroupSums[group] += face;
            }
        }
    }
}
