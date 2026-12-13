using System;
using UnityMesh = UnityEngine.Mesh;

namespace GameKit.Meshes
{
    // 作った LOD の 1 段。Level 0 は元のメッシュ (最適化だけをかけたもの)。
    public sealed class MeshLod
    {
        public MeshLod(int level, UnityMesh mesh, int triangleCount, float error, float targetRatio)
        {
            if (level < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "must not be negative");
            }

            Level = level;
            Mesh = mesh ? mesh : throw new ArgumentNullException(nameof(mesh));
            TriangleCount = triangleCount;
            Error = error;
            TargetRatio = targetRatio;
        }

        public int Level { get; }

        public UnityMesh Mesh { get; }

        public int TriangleCount { get; }

        // meshopt_simplify が返した形の崩れの、サブメッシュの中で一番大きいもの。メッシュの大きさを 1 とした割合。
        public float Error { get; }

        public float TargetRatio { get; }
    }
}
