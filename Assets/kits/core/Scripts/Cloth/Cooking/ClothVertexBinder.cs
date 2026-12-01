using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth
{
    public static class ClothVertexBinder
    {
        public static ClothVertexBinding BindToParticle(int particle)
        {
            if (particle < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(particle), particle, "must not be negative");
            }

            return new ClothVertexBinding(particle, particle, particle, new Vector3(1f, 0f, 0f), 0f);
        }

        // 最も近い三角形の面へ垂直に下ろした点の重心座標と面からの高さを持たせ、三角形の外の点でも元の位置へ戻せるようにする。
        public static ClothVertexBinding BindToSurface(Vector3 vertex, ClothParticleMesh mesh)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            var positions = mesh.Positions;
            var triangles = mesh.Triangles;
            var best = -1;
            var bestDistanceSqr = float.PositiveInfinity;
            for (var t = 0; t < triangles.Count; t += 3)
            {
                var a = positions[triangles[t]];
                var b = positions[triangles[t + 1]];
                var c = positions[triangles[t + 2]];
                if (Vector3.Cross(b - a, c - a).sqrMagnitude <= 0f)
                {
                    continue;
                }

                var distanceSqr = (ClosestPointOnTriangle(vertex, a, b, c) - vertex).sqrMagnitude;
                if (distanceSqr < bestDistanceSqr)
                {
                    best = t;
                    bestDistanceSqr = distanceSqr;
                }
            }

            if (best < 0)
            {
                throw new InvalidOperationException("there is no triangle with an area to bind the vertex to");
            }

            var pa = triangles[best];
            var pb = triangles[best + 1];
            var pc = triangles[best + 2];
            var normal = NormalOf(positions[pa], positions[pb], positions[pc]);
            var offset = Vector3.Dot(vertex - positions[pa], normal);
            var barycentric = Barycentric(vertex - normal * offset, positions[pa], positions[pb], positions[pc]);
            return new ClothVertexBinding(pa, pb, pc, barycentric, offset);
        }

        public static Vector3 Reconstruct(ClothVertexBinding binding, IReadOnlyList<Vector3> particles)
        {
            if (particles == null)
            {
                throw new ArgumentNullException(nameof(particles));
            }

            var a = particles[binding.ParticleA];
            var b = particles[binding.ParticleB];
            var c = particles[binding.ParticleC];
            var surface = a * binding.Barycentric.x + b * binding.Barycentric.y + c * binding.Barycentric.z;
            return binding.NormalOffset == 0f ? surface : surface + NormalOf(a, b, c) * binding.NormalOffset;
        }

        public static Vector3 NormalOf(Vector3 a, Vector3 b, Vector3 c)
        {
            var cross = Vector3.Cross(b - a, c - a);
            var length = cross.magnitude;
            return length > 0f ? cross / length : Vector3.zero;
        }

        private static Vector3 Barycentric(Vector3 point, Vector3 a, Vector3 b, Vector3 c)
        {
            var ab = b - a;
            var ac = c - a;
            var ap = point - a;
            var d00 = Vector3.Dot(ab, ab);
            var d01 = Vector3.Dot(ab, ac);
            var d11 = Vector3.Dot(ac, ac);
            var d20 = Vector3.Dot(ap, ab);
            var d21 = Vector3.Dot(ap, ac);
            var denominator = d00 * d11 - d01 * d01;
            var v = (d11 * d20 - d01 * d21) / denominator;
            var w = (d00 * d21 - d01 * d20) / denominator;
            return new Vector3(1f - v - w, v, w);
        }

        internal static Vector3 ClosestPointOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            var ab = b - a;
            var ac = c - a;
            var ap = p - a;
            var d1 = Vector3.Dot(ab, ap);
            var d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f)
            {
                return a;
            }

            var bp = p - b;
            var d3 = Vector3.Dot(ab, bp);
            var d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3)
            {
                return b;
            }

            var vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f)
            {
                return a + ab * (d1 / (d1 - d3));
            }

            var cp = p - c;
            var d5 = Vector3.Dot(ab, cp);
            var d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6)
            {
                return c;
            }

            var vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f)
            {
                return a + ac * (d2 / (d2 - d6));
            }

            var va = d3 * d6 - d5 * d4;
            if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f)
            {
                return b + (c - b) * ((d4 - d3) / (d4 - d3 + (d5 - d6)));
            }

            var denominator = 1f / (va + vb + vc);
            return a + ab * (vb * denominator) + ac * (vc * denominator);
        }
    }
}
