using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth.Editor
{
    public readonly struct ClothBrushHit
    {
        public ClothBrushHit(Vector3 point, Vector3 normal, float distance, int triangle)
        {
            Point = point;
            Normal = normal;
            Distance = distance;
            Triangle = triangle;
        }

        public Vector3 Point { get; }

        public Vector3 Normal { get; }

        public float Distance { get; }

        public int Triangle { get; }
    }

    public static class ClothBrush
    {
        public const float RangeOnWeight = 1f;
        public const float RangeOffWeight = 0f;
        public const float ParallelEpsilon = 1e-9f;

        public static float TargetWeight(ClothPaintLayer layer, ClothBrushMode mode)
        {
            if (!Enum.IsDefined(typeof(ClothBrushMode), mode))
            {
                throw new ArgumentOutOfRangeException(nameof(mode), mode, "is not a brush mode");
            }

            switch (layer)
            {
                case ClothPaintLayer.Range:
                    return mode == ClothBrushMode.Add ? RangeOnWeight : RangeOffWeight;
                case ClothPaintLayer.Pin:
                    return mode == ClothBrushMode.Add ? ClothPart.FixedWeight : ClothPart.FreeWeight;
                default:
                    throw new ArgumentOutOfRangeException(nameof(layer), layer, "is not a paint layer");
            }
        }

        public static ClothBrushMode Invert(ClothBrushMode mode)
        {
            return mode == ClothBrushMode.Add ? ClothBrushMode.Erase : ClothBrushMode.Add;
        }

        // 縁で重みが段にならないよう、中心の 1 から縁の 0 へ smoothstep で落とす。
        public static float Falloff(float distance, float radius)
        {
            if (!(radius > 0f) || float.IsInfinity(radius))
            {
                throw new ArgumentOutOfRangeException(nameof(radius), radius, "must be finite and positive");
            }

            if (!(distance < radius))
            {
                return 0f;
            }

            var t = Mathf.Max(0f, distance) / radius;
            return 1f - t * t * (3f - 2f * t);
        }

        // 一筆の間は同じ配列を使い回せるよう、写しを作らずその場で書き換える。変わった数を返し、0 なら呼ぶ側が Undo に載せずに済むようにする。
        public static int Paint(IReadOnlyList<Vector3> positions, float[] weights, Vector3 center, ClothBrushSettings brush, float target, bool snap = false)
        {
            if (positions == null)
            {
                throw new ArgumentNullException(nameof(positions));
            }

            if (weights == null)
            {
                throw new ArgumentNullException(nameof(weights));
            }

            if (brush == null)
            {
                throw new ArgumentNullException(nameof(brush));
            }

            if (positions.Count != weights.Length)
            {
                throw new ArgumentException($"{weights.Length} weights for {positions.Count} positions", nameof(weights));
            }

            if (!(target >= 0f && target <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(target), target, "must be between 0 and 1");
            }

            brush.Validate();
            var changed = 0;
            for (var i = 0; i < weights.Length; i++)
            {
                var amount = brush.Strength * Falloff(Vector3.Distance(positions[i], center), brush.Radius);
                if (!(amount > 0f))
                {
                    continue;
                }

                // 焼く側は揺らす範囲を 0 か 0 より大きいかの 2 値でしか見ないので、範囲内の頂点は目標へそのまま置いて塗りと焼きを一致させる。
                var next = snap ? target : Mathf.Clamp01(weights[i] + (target - weights[i]) * amount);
                if (next != weights[i])
                {
                    weights[i] = next;
                    changed++;
                }
            }

            return changed;
        }

        // 塗る前の部位は配列が空なので、塗り始める前に全頂点分の配列へ広げる。
        public static float[] Expand(IReadOnlyList<float> weights, int vertexCount, float fallback)
        {
            if (vertexCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(vertexCount), vertexCount, "must not be negative");
            }

            var expanded = new float[vertexCount];
            if (weights == null || weights.Count == 0)
            {
                for (var i = 0; i < expanded.Length; i++)
                {
                    expanded[i] = fallback;
                }

                return expanded;
            }

            if (weights.Count != vertexCount)
            {
                throw new InvalidOperationException($"{weights.Count} painted weights for {vertexCount} vertices; the mesh changed after painting");
            }

            for (var i = 0; i < expanded.Length; i++)
            {
                expanded[i] = weights[i];
            }

            return expanded;
        }

        // 両面で当て、最も手前の三角形を返す。布は裏から塗ることも多い。
        public static bool Raycast(Ray ray, IReadOnlyList<Vector3> positions, IReadOnlyList<int> triangles, out ClothBrushHit hit)
        {
            if (positions == null)
            {
                throw new ArgumentNullException(nameof(positions));
            }

            if (triangles == null)
            {
                throw new ArgumentNullException(nameof(triangles));
            }

            if (triangles.Count % 3 != 0)
            {
                throw new ArgumentException($"{triangles.Count} indices do not make whole triangles", nameof(triangles));
            }

            hit = default;
            var origin = ray.origin;
            var direction = ray.direction;
            var best = float.PositiveInfinity;
            var found = false;
            for (var t = 0; t < triangles.Count; t += 3)
            {
                var a = PositionAt(positions, triangles[t]);
                var b = PositionAt(positions, triangles[t + 1]);
                var c = PositionAt(positions, triangles[t + 2]);
                var edge1 = b - a;
                var edge2 = c - a;
                var p = Vector3.Cross(direction, edge2);
                var determinant = Vector3.Dot(edge1, p);
                if (Mathf.Abs(determinant) < ParallelEpsilon)
                {
                    continue;
                }

                var inverse = 1f / determinant;
                var s = origin - a;
                var u = Vector3.Dot(s, p) * inverse;
                if (u < 0f || u > 1f)
                {
                    continue;
                }

                var q = Vector3.Cross(s, edge1);
                var v = Vector3.Dot(direction, q) * inverse;
                if (v < 0f || u + v > 1f)
                {
                    continue;
                }

                var distance = Vector3.Dot(edge2, q) * inverse;
                if (distance < 0f || distance >= best)
                {
                    continue;
                }

                var normal = Vector3.Cross(edge1, edge2).normalized;
                if (Vector3.Dot(normal, direction) > 0f)
                {
                    normal = -normal;
                }

                best = distance;
                hit = new ClothBrushHit(origin + direction * distance, normal, distance, t / 3);
                found = true;
            }

            return found;
        }

        private static Vector3 PositionAt(IReadOnlyList<Vector3> positions, int index)
        {
            if (index < 0 || index >= positions.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"is not one of the {positions.Count} vertices");
            }

            return positions[index];
        }
    }
}
