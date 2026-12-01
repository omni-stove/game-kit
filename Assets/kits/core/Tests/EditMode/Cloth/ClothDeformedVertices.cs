using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace GameKit.Cloth.Tests
{
    public static class ClothDeformedVertices
    {
        // GPU の sqrt などは Burst と最後の桁がずれ、毎サブステップ積み重なるので、1 mm までの差を許す。
        public const float GpuTolerance = 1e-3f;

        // GPU で解く布は頂点を頂点バッファにだけ書き、Mesh.vertices には骨に付いた位置が残るので、GPU のときはバッファから読む。
        public static Vector3[] Read(ClothDeformer deformer)
        {
            if (deformer == null)
            {
                throw new ArgumentNullException(nameof(deformer));
            }

            var mesh = deformer.DeformedMesh;
            if (mesh == null)
            {
                throw new InvalidOperationException($"'{deformer.name}' is not simulating");
            }

            if (deformer.ActiveSolverKind == ClothSolverKind.Cpu)
            {
                return mesh.vertices;
            }

            // 編集中のテストでは PlayerLoop の LateUpdate の後が回らないので、積んだ計算をここで流して待つ。
            if (deformer.ActiveSolverKind == ClothSolverKind.GpuAsync)
            {
                ClothGpuScheduler.Shared.Flush();
                ClothGpuScheduler.Shared.WaitForCompute();
            }

            var stream = mesh.GetVertexAttributeStream(VertexAttribute.Position);
            var stride = mesh.GetVertexBufferStride(stream) / sizeof(float);
            var offset = mesh.GetVertexAttributeOffset(VertexAttribute.Position) / sizeof(float);
            using var buffer = mesh.GetVertexBuffer(stream);
            var data = new float[buffer.count * buffer.stride / sizeof(float)];
            buffer.GetData(data);
            var values = new Vector3[mesh.vertexCount];
            for (var v = 0; v < values.Length; v++)
            {
                var at = (v * stride) + offset;
                values[v] = new Vector3(data[at], data[at + 1], data[at + 2]);
            }

            return values;
        }
    }
}
