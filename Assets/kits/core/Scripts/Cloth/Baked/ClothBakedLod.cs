using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth
{
    // 焼いた布の LOD の 1 段。頂点は元のメッシュと共有し、サブメッシュごとの index だけを持つ。
    // Unity は入れ子の配列を保存できないので、全サブメッシュの index を 1 本に続けて持ち、サブメッシュごとの数で区切る。
    [Serializable]
    public sealed class ClothBakedLod
    {
        [SerializeField, Tooltip("全サブメッシュの index をサブメッシュの順に続けたもの")]
        private int[] _indices = Array.Empty<int>();

        [SerializeField, Tooltip("サブメッシュごとの index の数")]
        private int[] _subMeshIndexCounts = Array.Empty<int>();

        [SerializeField, Min(0), Tooltip("この段の三角形の数")]
        private int _triangleCount;

        [SerializeField, Min(0f), Tooltip("簡略化で出た形の崩れ。メッシュの大きさを 1 とした割合")]
        private float _error;

        [SerializeField, Tooltip("元のメッシュに対して残そうとした三角形の割合")]
        private float _targetRatio = 1f;

        public ClothBakedLod()
        {
        }

        public ClothBakedLod(IReadOnlyList<int[]> subMeshIndices, int triangleCount, float error, float targetRatio)
        {
            if (subMeshIndices == null)
            {
                throw new ArgumentNullException(nameof(subMeshIndices));
            }

            if (triangleCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(triangleCount), triangleCount, "must not be negative");
            }

            if (!(error >= 0f) || float.IsInfinity(error))
            {
                throw new ArgumentOutOfRangeException(nameof(error), error, "must be finite and not negative");
            }

            if (!(targetRatio > 0f && targetRatio <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(targetRatio), targetRatio, "must be greater than 0 and at most 1");
            }

            var total = 0;
            _subMeshIndexCounts = new int[subMeshIndices.Count];
            for (var s = 0; s < subMeshIndices.Count; s++)
            {
                var indices = subMeshIndices[s] ?? throw new ArgumentException($"sub-mesh {s} has no indices", nameof(subMeshIndices));
                _subMeshIndexCounts[s] = indices.Length;
                total += indices.Length;
            }

            _indices = new int[total];
            var offset = 0;
            foreach (var indices in subMeshIndices)
            {
                Array.Copy(indices, 0, _indices, offset, indices.Length);
                offset += indices.Length;
            }

            _triangleCount = triangleCount;
            _error = error;
            _targetRatio = targetRatio;
        }

        public int SubMeshCount => _subMeshIndexCounts?.Length ?? 0;

        public int IndexCount => _indices?.Length ?? 0;

        public int TriangleCount => _triangleCount;

        public float Error => _error;

        public float TargetRatio => _targetRatio;

        public int[] CopySubMeshIndices(int subMesh)
        {
            if (subMesh < 0 || subMesh >= SubMeshCount)
            {
                throw new ArgumentOutOfRangeException(nameof(subMesh), subMesh, $"must be 0 to {SubMeshCount - 1}");
            }

            var start = 0;
            for (var s = 0; s < subMesh; s++)
            {
                start += _subMeshIndexCounts[s];
            }

            var result = new int[_subMeshIndexCounts[subMesh]];
            Array.Copy(_indices, start, result, 0, result.Length);
            return result;
        }

        public ClothBakedLod Clone()
        {
            var clone = (ClothBakedLod)MemberwiseClone();
            clone._indices = (int[])(_indices ?? Array.Empty<int>()).Clone();
            clone._subMeshIndexCounts = (int[])(_subMeshIndexCounts ?? Array.Empty<int>()).Clone();
            return clone;
        }

        // 保存された中身は Unity が直に書き戻すので、再生に使う前にメッシュと食い違っていないかを見る。食い違いが無ければ null。
        public string Check(int subMeshCount, int vertexCount)
        {
            var indices = _indices ?? Array.Empty<int>();
            var counts = _subMeshIndexCounts ?? Array.Empty<int>();
            if (counts.Length != subMeshCount)
            {
                return $"has {counts.Length} sub-meshes, but the source mesh has {subMeshCount}";
            }

            long total = 0;
            foreach (var count in counts)
            {
                if (count < 0)
                {
                    return $"has a sub-mesh with {count} indices";
                }

                total += count;
            }

            if (total != indices.Length)
            {
                return $"counts {total} indices by sub-mesh, but holds {indices.Length}";
            }

            for (var i = 0; i < indices.Length; i++)
            {
                if (indices[i] < 0 || indices[i] >= vertexCount)
                {
                    return $"has index {indices[i]} at {i}, outside the {vertexCount} vertices";
                }
            }

            if (_triangleCount < 0)
            {
                return $"has {_triangleCount} triangles";
            }

            return null;
        }
    }
}
