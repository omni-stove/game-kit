using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Mathematics;

namespace GameKit.Cloth
{
    internal sealed class ClothOtherClothShape
    {
        public static readonly ClothOtherClothShape Empty = new ClothOtherClothShape(Array.Empty<float3>(), Array.Empty<int3>(), Array.Empty<int2>());

        public ClothOtherClothShape(float3[] restPositions, int3[] triangles, int2[] edges)
        {
            RestPositions = restPositions;
            Triangles = triangles;
            Edges = edges;
        }

        public float3[] RestPositions { get; }

        public int3[] Triangles { get; }

        public int2[] Edges { get; }

        public int ParticleCount => RestPositions.Length;
    }

    internal static class ClothSelfCollisionTopology
    {
        public static ClothOtherClothShape OtherCloths(NativeArray<float3> restPositions, NativeArray<int3> triangles)
        {
            var count = restPositions.IsCreated ? restPositions.Length : 0;
            var triangleCount = triangles.IsCreated ? triangles.Length : 0;
            if (count == 0 && triangleCount == 0)
            {
                return ClothOtherClothShape.Empty;
            }

            var rest = restPositions.ToArray();
            for (var i = 0; i < rest.Length; i++)
            {
                if (!math.all(math.isfinite(rest[i])))
                {
                    throw new ArgumentException($"other cloth particle {i} is at {rest[i]}", nameof(restPositions));
                }
            }

            var indices = new int[triangleCount * 3];
            for (var t = 0; t < triangleCount; t++)
            {
                indices[t * 3] = triangles[t].x;
                indices[t * 3 + 1] = triangles[t].y;
                indices[t * 3 + 2] = triangles[t].z;
            }

            var kept = Triangles(indices, count);
            return new ClothOtherClothShape(rest, kept, Edges(kept));
        }

        public static void CheckOtherPositions(NativeArray<float3> worldPositions, ClothOtherClothShape shape)
        {
            var count = worldPositions.IsCreated ? worldPositions.Length : 0;
            if (count != shape.ParticleCount)
            {
                throw new ArgumentException(
                    $"expected {shape.ParticleCount} other cloth positions but got {count}",
                    nameof(worldPositions));
            }
        }

        public static int3[] Triangles(IReadOnlyList<int> indices, int particleCount)
        {
            if (indices == null)
            {
                throw new ArgumentNullException(nameof(indices));
            }

            if (indices.Count % 3 != 0)
            {
                throw new ArgumentException($"{indices.Count} triangle indices are not a multiple of 3", nameof(indices));
            }

            var triangles = new List<int3>(indices.Count / 3);
            for (var t = 0; t < indices.Count; t += 3)
            {
                var triangle = new int3(indices[t], indices[t + 1], indices[t + 2]);
                if (math.any(triangle < 0) || math.any(triangle >= particleCount))
                {
                    throw new ArgumentException($"triangle {t / 3} points outside the {particleCount} particles", nameof(indices));
                }

                // 縮退した三角形は向きが決まらず、押し出す向きを作れない。
                if (triangle.x == triangle.y || triangle.y == triangle.z || triangle.z == triangle.x)
                {
                    continue;
                }

                triangles.Add(triangle);
            }

            return triangles.ToArray();
        }

        // 辺の並びで接触の順が変わっても結果は変わらないが、CPU と GPU で同じ配列を使えるよう、番号の順に並べて決まった並びにする。
        public static int2[] Edges(IReadOnlyList<int3> triangles)
        {
            if (triangles == null)
            {
                throw new ArgumentNullException(nameof(triangles));
            }

            var seen = new HashSet<long>();
            var edges = new List<int2>();
            foreach (var triangle in triangles)
            {
                Add(triangle.x, triangle.y, seen, edges);
                Add(triangle.y, triangle.z, seen, edges);
                Add(triangle.z, triangle.x, seen, edges);
            }

            edges.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            return edges.ToArray();
        }

        private static void Add(int a, int b, HashSet<long> seen, List<int2> edges)
        {
            var edge = new int2(math.min(a, b), math.max(a, b));
            if (seen.Add(((long)edge.x << 32) | (uint)edge.y))
            {
                edges.Add(edge);
            }
        }
    }
}
