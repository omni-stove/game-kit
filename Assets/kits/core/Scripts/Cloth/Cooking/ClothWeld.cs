using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth
{
    public sealed class ClothWeldResult
    {
        public const int Unused = -1;

        private readonly int[] _vertexToParticle;

        public ClothWeldResult(ClothParticleMesh mesh, int[] vertexToParticle)
        {
            Mesh = mesh ?? throw new ArgumentNullException(nameof(mesh));
            _vertexToParticle = vertexToParticle ?? throw new ArgumentNullException(nameof(vertexToParticle));
        }

        public ClothParticleMesh Mesh { get; }

        public int VertexCount => _vertexToParticle.Length;

        public IReadOnlyList<int> VertexToParticle => _vertexToParticle;
    }

    public static class ClothWeld
    {
        // 距離 0 でも同じ位置の頂点は同じ升に落とせるよう、升の大きさだけは 0 にしない。
        private const float _minimumCellSize = 1e-6f;

        private static readonly int[] _neighborOffsets = { -1, 0, 1 };

        public static ClothWeldResult Weld(IReadOnlyList<Vector3> positions, IReadOnlyList<int> triangles, float distance)
        {
            if (positions == null)
            {
                throw new ArgumentNullException(nameof(positions));
            }

            if (triangles == null)
            {
                throw new ArgumentNullException(nameof(triangles));
            }

            if (!(distance >= 0f) || float.IsInfinity(distance))
            {
                throw new ArgumentOutOfRangeException(nameof(distance), distance, "must be finite and not negative");
            }

            if (triangles.Count % 3 != 0)
            {
                throw new ArgumentException($"{triangles.Count} triangle indices are not a multiple of 3", nameof(triangles));
            }

            var used = new bool[positions.Count];
            for (var i = 0; i < triangles.Count; i++)
            {
                var vertex = triangles[i];
                if (vertex < 0 || vertex >= positions.Count)
                {
                    throw new ArgumentException($"triangle index {i} points at vertex {vertex} of {positions.Count}", nameof(triangles));
                }

                used[vertex] = true;
            }

            var cellSize = Mathf.Max(distance, _minimumCellSize);
            var distanceSqr = distance * distance;
            var cells = new Dictionary<(long, long, long), List<int>>();
            var particlePositions = new List<Vector3>();
            var sources = new List<int>();
            var vertexToParticle = new int[positions.Count];

            // 頂点の添字の小さい順に見るので、粒子の並びと代表の頂点は入力だけで決まる。
            for (var vertex = 0; vertex < positions.Count; vertex++)
            {
                if (!used[vertex])
                {
                    vertexToParticle[vertex] = ClothWeldResult.Unused;
                    continue;
                }

                var position = positions[vertex];
                if (!IsFinite(position))
                {
                    throw new ArgumentException($"vertex {vertex} is at {position}", nameof(positions));
                }

                var cell = CellOf(position, cellSize);
                var particle = FindNearby(cells, cell, particlePositions, position, distanceSqr);
                if (particle < 0)
                {
                    particle = particlePositions.Count;
                    particlePositions.Add(position);
                    sources.Add(vertex);
                    if (!cells.TryGetValue(cell, out var members))
                    {
                        members = new List<int>();
                        cells.Add(cell, members);
                    }

                    members.Add(particle);
                }

                vertexToParticle[vertex] = particle;
            }

            var welded = new List<int>(triangles.Count);
            var seen = new HashSet<(int, int, int)>();
            for (var i = 0; i < triangles.Count; i += 3)
            {
                var a = vertexToParticle[triangles[i]];
                var b = vertexToParticle[triangles[i + 1]];
                var c = vertexToParticle[triangles[i + 2]];
                if (a == b || b == c || c == a)
                {
                    continue;
                }

                // 両面のメッシュは表と裏が同じ粒子に重なるので、向きを問わず同じ三角形は最初の 1 枚だけ残す。
                if (!seen.Add(SortedKey(a, b, c)))
                {
                    continue;
                }

                welded.Add(a);
                welded.Add(b);
                welded.Add(c);
            }

            return new ClothWeldResult(new ClothParticleMesh(particlePositions, welded, sources), vertexToParticle);
        }

        private static int FindNearby(
            Dictionary<(long, long, long), List<int>> cells,
            (long X, long Y, long Z) cell,
            List<Vector3> particlePositions,
            Vector3 position,
            float distanceSqr)
        {
            var found = -1;
            foreach (var dx in _neighborOffsets)
            {
                foreach (var dy in _neighborOffsets)
                {
                    foreach (var dz in _neighborOffsets)
                    {
                        if (!cells.TryGetValue((cell.X + dx, cell.Y + dy, cell.Z + dz), out var members))
                        {
                            continue;
                        }

                        foreach (var particle in members)
                        {
                            if ((particlePositions[particle] - position).sqrMagnitude <= distanceSqr && (found < 0 || particle < found))
                            {
                                found = particle;
                            }
                        }
                    }
                }
            }

            return found;
        }

        private static (long, long, long) CellOf(Vector3 position, float cellSize)
        {
            return (
                (long)Math.Floor((double)position.x / cellSize),
                (long)Math.Floor((double)position.y / cellSize),
                (long)Math.Floor((double)position.z / cellSize));
        }

        private static (int, int, int) SortedKey(int a, int b, int c)
        {
            if (a > b)
            {
                (a, b) = (b, a);
            }

            if (b > c)
            {
                (b, c) = (c, b);
            }

            if (a > b)
            {
                (a, b) = (b, a);
            }

            return (a, b, c);
        }

        private static bool IsFinite(Vector3 v)
        {
            return !float.IsNaN(v.x) && !float.IsInfinity(v.x)
                && !float.IsNaN(v.y) && !float.IsInfinity(v.y)
                && !float.IsNaN(v.z) && !float.IsInfinity(v.z);
        }
    }
}
