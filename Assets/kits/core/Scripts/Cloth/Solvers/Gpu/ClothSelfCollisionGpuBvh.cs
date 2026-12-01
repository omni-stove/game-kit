using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace GameKit.Cloth
{
    internal sealed class ClothSelfCollisionGpuBvh : IDisposable
    {
        private const int MortonKeyStride = 8;

        private readonly int _sortCount;
        private GraphicsBuffer _leafMin;
        private GraphicsBuffer _leafMax;
        private GraphicsBuffer _scene;
        private GraphicsBuffer _keys;
        private GraphicsBuffer _leafPrimitives;
        private GraphicsBuffer _nodeMin;
        private GraphicsBuffer _nodeMax;
        private GraphicsBuffer _left;
        private GraphicsBuffer _right;
        private GraphicsBuffer _parents;
        private GraphicsBuffer _visits;

        public ClothSelfCollisionGpuBvh(int leafCount)
        {
            if (leafCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(leafCount), leafCount, "must not be negative");
            }

            LeafCount = leafCount;

            // バイトニックソートは要素の数が 2 の冪のときだけ並ぶ。
            _sortCount = math.ceilpow2(math.max(1, leafCount));
            var nodeCount = math.max(1, 2 * leafCount - 1);
            var internalCount = math.max(1, leafCount - 1);
            try
            {
                _leafMin = ClothGpuIds.Structured<float3>(leafCount);
                _leafMax = ClothGpuIds.Structured<float3>(leafCount);
                _scene = ClothGpuIds.Structured<float3>(2);
                _keys = new GraphicsBuffer(GraphicsBuffer.Target.Structured, _sortCount, MortonKeyStride);
                _leafPrimitives = ClothGpuIds.Structured<int>(leafCount);
                _nodeMin = ClothGpuIds.Structured<float3>(nodeCount);
                _nodeMax = ClothGpuIds.Structured<float3>(nodeCount);
                _left = ClothGpuIds.Structured<int>(internalCount);
                _right = ClothGpuIds.Structured<int>(internalCount);
                _parents = ClothGpuIds.Structured<int>(nodeCount);
                _visits = ClothGpuIds.Structured<uint>(internalCount);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public int LeafCount { get; }

        public void RecordTriangles(CommandBuffer cmd, ClothSelfCollisionGpuKernels kernels, GraphicsBuffer triangles, GraphicsBuffer from, GraphicsBuffer to)
        {
            RecordBuild(cmd, kernels, kernels.TriangleLeaves, ClothGpuIds.LeafTriangles, triangles, from, to);
        }

        public void RecordEdges(CommandBuffer cmd, ClothSelfCollisionGpuKernels kernels, GraphicsBuffer edges, GraphicsBuffer from, GraphicsBuffer to)
        {
            RecordBuild(cmd, kernels, kernels.EdgeLeaves, ClothGpuIds.LeafEdges, edges, from, to);
        }

        // 葉が無い木でもバッファを付けておかないと dispatch が通らないので、数に関わらず付ける。
        public void Bind(CommandBuffer cmd, ComputeShader shader, int kernel)
        {
            cmd.SetComputeIntParam(shader, ClothGpuIds.TreeLeafCount, LeafCount);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.NodeMin, _nodeMin);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.NodeMax, _nodeMax);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.Left, _left);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.Right, _right);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.LeafPrimitives, _leafPrimitives);
        }

        public void Dispose()
        {
            ClothGpuIds.Release(ref _leafMin);
            ClothGpuIds.Release(ref _leafMax);
            ClothGpuIds.Release(ref _scene);
            ClothGpuIds.Release(ref _keys);
            ClothGpuIds.Release(ref _leafPrimitives);
            ClothGpuIds.Release(ref _nodeMin);
            ClothGpuIds.Release(ref _nodeMax);
            ClothGpuIds.Release(ref _left);
            ClothGpuIds.Release(ref _right);
            ClothGpuIds.Release(ref _parents);
            ClothGpuIds.Release(ref _visits);
        }

        private void RecordBuild(
            CommandBuffer cmd,
            ClothSelfCollisionGpuKernels kernels,
            int leafKernel,
            int primitivesId,
            GraphicsBuffer primitives,
            GraphicsBuffer from,
            GraphicsBuffer to)
        {
            var n = LeafCount;
            if (n == 0)
            {
                return;
            }

            var shader = kernels.Shader;
            var leafGroups = ClothGpuIds.Groups(n);
            cmd.SetComputeIntParam(shader, ClothGpuIds.LeafCount, n);
            cmd.SetComputeIntParam(shader, ClothGpuIds.SortCount, _sortCount);

            cmd.SetComputeBufferParam(shader, leafKernel, primitivesId, primitives);
            cmd.SetComputeBufferParam(shader, leafKernel, ClothGpuIds.LeafFrom, from);
            cmd.SetComputeBufferParam(shader, leafKernel, ClothGpuIds.LeafTo, to);
            cmd.SetComputeBufferParam(shader, leafKernel, ClothGpuIds.LeafMin, _leafMin);
            cmd.SetComputeBufferParam(shader, leafKernel, ClothGpuIds.LeafMax, _leafMax);
            cmd.DispatchCompute(shader, leafKernel, leafGroups, 1, 1);

            var bounds = kernels.SceneBounds;
            cmd.SetComputeBufferParam(shader, bounds, ClothGpuIds.LeafMin, _leafMin);
            cmd.SetComputeBufferParam(shader, bounds, ClothGpuIds.LeafMax, _leafMax);
            cmd.SetComputeBufferParam(shader, bounds, ClothGpuIds.Scene, _scene);
            cmd.DispatchCompute(shader, bounds, 1, 1, 1);

            var morton = kernels.MortonKeys;
            cmd.SetComputeBufferParam(shader, morton, ClothGpuIds.LeafMin, _leafMin);
            cmd.SetComputeBufferParam(shader, morton, ClothGpuIds.LeafMax, _leafMax);
            cmd.SetComputeBufferParam(shader, morton, ClothGpuIds.Scene, _scene);
            cmd.SetComputeBufferParam(shader, morton, ClothGpuIds.Keys, _keys);
            cmd.DispatchCompute(shader, morton, ClothGpuIds.Groups(_sortCount), 1, 1);

            var sort = kernels.BitonicSort;
            cmd.SetComputeBufferParam(shader, sort, ClothGpuIds.Keys, _keys);
            for (var k = 2; k <= _sortCount; k <<= 1)
            {
                for (var j = k >> 1; j > 0; j >>= 1)
                {
                    cmd.SetComputeIntParam(shader, ClothGpuIds.SortK, k);
                    cmd.SetComputeIntParam(shader, ClothGpuIds.SortJ, j);
                    cmd.DispatchCompute(shader, sort, ClothGpuIds.Groups(_sortCount), 1, 1);
                }
            }

            var place = kernels.PlaceLeaves;
            cmd.SetComputeBufferParam(shader, place, ClothGpuIds.Keys, _keys);
            cmd.SetComputeBufferParam(shader, place, ClothGpuIds.LeafPrimitives, _leafPrimitives);
            cmd.SetComputeBufferParam(shader, place, ClothGpuIds.LeafMin, _leafMin);
            cmd.SetComputeBufferParam(shader, place, ClothGpuIds.LeafMax, _leafMax);
            cmd.SetComputeBufferParam(shader, place, ClothGpuIds.NodeMin, _nodeMin);
            cmd.SetComputeBufferParam(shader, place, ClothGpuIds.NodeMax, _nodeMax);
            cmd.DispatchCompute(shader, place, leafGroups, 1, 1);

            if (n == 1)
            {
                return;
            }

            var build = kernels.BuildInternal;
            cmd.SetComputeBufferParam(shader, build, ClothGpuIds.Keys, _keys);
            cmd.SetComputeBufferParam(shader, build, ClothGpuIds.Left, _left);
            cmd.SetComputeBufferParam(shader, build, ClothGpuIds.Right, _right);
            cmd.SetComputeBufferParam(shader, build, ClothGpuIds.Parents, _parents);
            cmd.SetComputeBufferParam(shader, build, ClothGpuIds.Visits, _visits);
            cmd.DispatchCompute(shader, build, ClothGpuIds.Groups(n - 1), 1, 1);

            var refit = kernels.Refit;
            cmd.SetComputeBufferParam(shader, refit, ClothGpuIds.Parents, _parents);
            cmd.SetComputeBufferParam(shader, refit, ClothGpuIds.Visits, _visits);
            cmd.SetComputeBufferParam(shader, refit, ClothGpuIds.Left, _left);
            cmd.SetComputeBufferParam(shader, refit, ClothGpuIds.Right, _right);
            cmd.SetComputeBufferParam(shader, refit, ClothGpuIds.NodeMin, _nodeMin);
            cmd.SetComputeBufferParam(shader, refit, ClothGpuIds.NodeMax, _nodeMax);
            cmd.DispatchCompute(shader, refit, leafGroups, 1, 1);
        }
    }
}
