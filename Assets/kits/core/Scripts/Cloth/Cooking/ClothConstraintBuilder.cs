using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth
{
    public sealed class ClothConstraintSet
    {
        public ClothConstraintSet(ClothStretchConstraint[] stretch, ClothBendConstraint[] bend)
        {
            Stretch = stretch ?? throw new ArgumentNullException(nameof(stretch));
            Bend = bend ?? throw new ArgumentNullException(nameof(bend));
        }

        public ClothStretchConstraint[] Stretch { get; }

        public ClothBendConstraint[] Bend { get; }
    }

    public static class ClothConstraintBuilder
    {
        // 辺と面の向きがほぼ揃った三角形は法線が決まらず、静止角が丸め誤差で決まってしまうので捨てる。
        private const float _collinearSineSqr = 1e-12f;

        public static ClothConstraintSet Build(ClothParticleMesh mesh, IReadOnlyList<bool> isFixed)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            if (isFixed == null)
            {
                throw new ArgumentNullException(nameof(isFixed));
            }

            if (isFixed.Count != mesh.ParticleCount)
            {
                throw new ArgumentException($"{isFixed.Count} fixed flags for {mesh.ParticleCount} particles", nameof(isFixed));
            }

            var positions = mesh.Positions;
            var edges = CollectEdges(mesh.Triangles);
            var stretch = new List<ClothStretchConstraint>();
            var bend = new List<ClothBendConstraint>();
            var start = 0;
            while (start < edges.Length)
            {
                var end = start + 1;
                while (end < edges.Length && edges[end].Low == edges[start].Low && edges[end].High == edges[start].High)
                {
                    end++;
                }

                var low = edges[start].Low;
                var high = edges[start].High;
                if (!(isFixed[low] && isFixed[high]))
                {
                    stretch.Add(new ClothStretchConstraint(low, high, Vector3.Distance(positions[low], positions[high])));
                }

                // 3 枚以上が 1 辺を共有する所は向きの組を決められないので、どの 2 枚の組にも曲げを置く。
                for (var i = start; i < end; i++)
                {
                    for (var j = i + 1; j < end; j++)
                    {
                        var a = edges[i].From;
                        var b = edges[i].To;
                        var c = edges[i].Opposite;
                        var d = edges[j].Opposite;
                        if (c == d || (isFixed[a] && isFixed[b] && isFixed[c] && isFixed[d]))
                        {
                            continue;
                        }

                        if (TryDihedralAngle(positions[a], positions[b], positions[c], positions[d], out var angle))
                        {
                            bend.Add(new ClothBendConstraint(a, b, c, d, angle));
                        }
                    }
                }

                start = end;
            }

            return new ClothConstraintSet(stretch.ToArray(), bend.ToArray());
        }

        public static float DihedralAngle(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            if (!TryDihedralAngle(a, b, c, d, out var angle))
            {
                throw new ArgumentException("the triangles around the edge are degenerate");
            }

            return angle;
        }

        public static bool TryDihedralAngle(Vector3 a, Vector3 b, Vector3 c, Vector3 d, out float angle)
        {
            var edge = b - a;
            var first = Vector3.Cross(edge, c - a);
            var second = Vector3.Cross(d - a, edge);
            var edgeSqr = edge.sqrMagnitude;
            if (edgeSqr <= 0f
                || first.sqrMagnitude <= _collinearSineSqr * edgeSqr * (c - a).sqrMagnitude
                || second.sqrMagnitude <= _collinearSineSqr * edgeSqr * (d - a).sqrMagnitude)
            {
                angle = 0f;
                return false;
            }

            var sine = Vector3.Dot(Vector3.Cross(first, second), edge) / Mathf.Sqrt(edgeSqr);
            var cosine = Vector3.Dot(first, second);
            angle = Mathf.PI + Mathf.Atan2(sine, cosine);
            return true;
        }

        private static Edge[] CollectEdges(IReadOnlyList<int> triangles)
        {
            var edges = new Edge[triangles.Count];
            for (var t = 0; t < triangles.Count; t += 3)
            {
                var p0 = triangles[t];
                var p1 = triangles[t + 1];
                var p2 = triangles[t + 2];
                var triangle = t / 3;
                edges[t] = new Edge(p0, p1, p2, triangle);
                edges[t + 1] = new Edge(p1, p2, p0, triangle);
                edges[t + 2] = new Edge(p2, p0, p1, triangle);
            }

            // Array.Sort は安定でないので、三角形の番号まで比べて並びを入力だけで決める。
            Array.Sort(edges, (x, y) =>
            {
                var order = x.Low.CompareTo(y.Low);
                if (order == 0)
                {
                    order = x.High.CompareTo(y.High);
                }

                return order != 0 ? order : x.Triangle.CompareTo(y.Triangle);
            });
            return edges;
        }

        private readonly struct Edge
        {
            public readonly int From;
            public readonly int To;
            public readonly int Opposite;
            public readonly int Triangle;

            public Edge(int from, int to, int opposite, int triangle)
            {
                From = from;
                To = to;
                Opposite = opposite;
                Triangle = triangle;
            }

            public int Low => Math.Min(From, To);

            public int High => Math.Max(From, To);
        }
    }
}
