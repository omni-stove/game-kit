using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth.Editor
{
    public static class ClothPinPainter
    {
        public const float MinimumSpan = 1e-6f;

        public static float[] Paint(Mesh mesh, ClothPinSpec spec)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            spec.Validate();
            if (spec.Rule == ClothPinRule.None)
            {
                return Array.Empty<float>();
            }

            var measures = Measure(mesh, spec.Rule);
            var weights = new float[measures.Length];
            for (var i = 0; i < weights.Length; i++)
            {
                weights[i] = spec.WeightAt(spec.Flip ? 1f - measures[i] : measures[i]);
            }

            return weights;
        }

        public static float[] Measure(Mesh mesh, ClothPinRule rule)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            var positions = mesh.vertices;
            if (positions.Length == 0)
            {
                throw new InvalidOperationException($"mesh '{mesh.name}' has no vertices to paint pins on");
            }

            switch (rule)
            {
                case ClothPinRule.Height:
                    return FromTop(mesh, positions.Length, i => positions[i].y, "height");
                case ClothPinRule.UvV:
                    var uvs = new List<Vector2>();
                    mesh.GetUVs(0, uvs);
                    if (uvs.Count != positions.Length)
                    {
                        throw new InvalidOperationException(
                            $"mesh '{mesh.name}' has {uvs.Count} UVs for {positions.Length} vertices; the UvV pin rule needs UV channel 0");
                    }

                    return FromTop(mesh, positions.Length, i => uvs[i].y, "UV V");
                case ClothPinRule.BoneDistance:
                    return FromAnchorBone(mesh, positions);
                default:
                    throw new ArgumentOutOfRangeException(nameof(rule), rule, "has no measure");
            }
        }

        private static float[] FromTop(Mesh mesh, int count, Func<int, float> value, string what)
        {
            var low = float.PositiveInfinity;
            var high = float.NegativeInfinity;
            for (var i = 0; i < count; i++)
            {
                var v = value(i);
                low = Mathf.Min(low, v);
                high = Mathf.Max(high, v);
            }

            var span = high - low;
            if (!(span > MinimumSpan))
            {
                throw new InvalidOperationException($"every vertex of mesh '{mesh.name}' has the same {what}, so pins cannot be painted by it");
            }

            var measures = new float[count];
            for (var i = 0; i < count; i++)
            {
                measures[i] = (high - value(i)) / span;
            }

            return measures;
        }

        // 骨の親子はメッシュだけからは分からず、Renderer の無いメッシュのアセットでも塗れるよう、最も上の頂点を主に動かす骨を付け根とみなす。
        private static float[] FromAnchorBone(Mesh mesh, Vector3[] positions)
        {
            var bindposes = mesh.bindposes;
            var boneWeights = mesh.boneWeights;
            if (bindposes.Length == 0 || boneWeights.Length != positions.Length)
            {
                throw new InvalidOperationException(
                    $"mesh '{mesh.name}' has {bindposes.Length} bind poses and {boneWeights.Length} bone weights for {positions.Length} vertices; the BoneDistance pin rule needs a skinned mesh");
            }

            var top = 0;
            for (var i = 1; i < positions.Length; i++)
            {
                if (positions[i].y > positions[top].y)
                {
                    top = i;
                }
            }

            var anchorBone = boneWeights[top].boneIndex0;
            if (anchorBone < 0 || anchorBone >= bindposes.Length)
            {
                throw new InvalidOperationException(
                    $"mesh '{mesh.name}' vertex {top} is weighted to bone {anchorBone}, but the mesh has {bindposes.Length} bind poses");
            }

            var anchor = (Vector3)bindposes[anchorBone].inverse.GetColumn(3);
            var distances = new float[positions.Length];
            var near = float.PositiveInfinity;
            var far = float.NegativeInfinity;
            for (var i = 0; i < positions.Length; i++)
            {
                distances[i] = Vector3.Distance(positions[i], anchor);
                near = Mathf.Min(near, distances[i]);
                far = Mathf.Max(far, distances[i]);
            }

            var span = far - near;
            if (!(span > MinimumSpan))
            {
                throw new InvalidOperationException($"every vertex of mesh '{mesh.name}' is as far from bone {anchorBone}, so pins cannot be painted by bone distance");
            }

            for (var i = 0; i < distances.Length; i++)
            {
                distances[i] = (distances[i] - near) / span;
            }

            return distances;
        }
    }
}
