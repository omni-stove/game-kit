using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace GameKit.Cloth
{
    internal sealed class ClothGpuMeshOutput : IDisposable
    {
        private readonly int _boundCount;
        private readonly int _positionStride;
        private readonly int _positionOffset;
        private readonly int _normalStride;
        private readonly int _normalOffset;
        private readonly bool _writeNormals;

        private GraphicsBuffer _positionStream;
        private GraphicsBuffer _normalStream;
        private GraphicsBuffer _bindings;
        private GraphicsBuffer _boundVertices;
        private GraphicsBuffer _vertexGroups;
        private GraphicsBuffer _groupStarts;
        private GraphicsBuffer _groupTriangles;
        private GraphicsBuffer _localPositions;

        private ClothGpuMeshOutput(Mesh mesh, ClothCookedData cooked)
        {
            Mesh = mesh;
            _boundCount = cooked.BoundVertices.Count;
            var positionStream = mesh.GetVertexAttributeStream(VertexAttribute.Position);
            _positionStride = mesh.GetVertexBufferStride(positionStream);
            _positionOffset = mesh.GetVertexAttributeOffset(VertexAttribute.Position);
            _writeNormals = mesh.HasVertexAttribute(VertexAttribute.Normal);
            var normalStream = _writeNormals ? mesh.GetVertexAttributeStream(VertexAttribute.Normal) : -1;
            _normalStride = _writeNormals ? mesh.GetVertexBufferStride(normalStream) : 0;
            _normalOffset = _writeNormals ? mesh.GetVertexAttributeOffset(VertexAttribute.Normal) : 0;

            try
            {
                mesh.vertexBufferTarget |= GraphicsBuffer.Target.Raw;
                _positionStream = mesh.GetVertexBuffer(positionStream);
                if (_writeNormals)
                {
                    _normalStream = mesh.GetVertexBuffer(normalStream);
                }

                Upload(mesh, cooked);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public Mesh Mesh { get; }

        public static ClothGpuMeshOutput Create(Mesh mesh, ClothCookedData cooked)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            if (mesh.vertexCount != cooked.SourceVertexCount)
            {
                throw new ArgumentException(
                    $"cloth '{cooked.PartId}' was cooked for {cooked.SourceVertexCount} vertices but mesh '{mesh.name}' has {mesh.vertexCount}",
                    nameof(mesh));
            }

            if (cooked.BoundVertices.Count == 0)
            {
                throw new InvalidOperationException($"cooked cloth '{cooked.PartId}' binds no vertex to write");
            }

            // 三角形は法線の組を作るために CPU で読むので、書き込みだけ許したメッシュでは作れない。
            if (!mesh.isReadable)
            {
                throw new ArgumentException($"mesh '{mesh.name}' must be readable to rebuild its normals", nameof(mesh));
            }

            RequireFloat3(mesh, VertexAttribute.Position);
            if (mesh.HasVertexAttribute(VertexAttribute.Normal))
            {
                RequireFloat3(mesh, VertexAttribute.Normal);
            }

            return new ClothGpuMeshOutput(mesh, cooked);
        }

        public void Record(CommandBuffer commands, ClothGpuKernels kernels, GraphicsBuffer particles, float4x4 worldToLocal)
        {
            var shader = kernels.Follow;
            var follow = kernels.FollowVertices;
            commands.SetComputeIntParam(shader, ClothGpuIds.BoundCount, _boundCount);
            commands.SetComputeIntParam(shader, ClothGpuIds.PositionStride, _positionStride);
            commands.SetComputeIntParam(shader, ClothGpuIds.PositionOffset, _positionOffset);
            commands.SetComputeIntParam(shader, ClothGpuIds.NormalStride, _normalStride);
            commands.SetComputeIntParam(shader, ClothGpuIds.NormalOffset, _normalOffset);
            commands.SetComputeMatrixParam(shader, ClothGpuIds.WorldToLocal, worldToLocal);
            commands.SetComputeBufferParam(shader, follow, ClothGpuIds.Particles, particles);
            commands.SetComputeBufferParam(shader, follow, ClothGpuIds.Bindings, _bindings);
            commands.SetComputeBufferParam(shader, follow, ClothGpuIds.BoundVertices, _boundVertices);
            commands.SetComputeBufferParam(shader, follow, ClothGpuIds.LocalPositions, _localPositions);
            commands.SetComputeBufferParam(shader, follow, ClothGpuIds.PositionStream, _positionStream);
            commands.DispatchCompute(shader, follow, ClothGpuIds.Groups(_boundCount), 1, 1);

            if (!_writeNormals)
            {
                return;
            }

            var normals = kernels.Normals;
            commands.SetComputeBufferParam(shader, normals, ClothGpuIds.BoundVertices, _boundVertices);
            commands.SetComputeBufferParam(shader, normals, ClothGpuIds.VertexGroups, _vertexGroups);
            commands.SetComputeBufferParam(shader, normals, ClothGpuIds.GroupStarts, _groupStarts);
            commands.SetComputeBufferParam(shader, normals, ClothGpuIds.GroupTriangles, _groupTriangles);
            commands.SetComputeBufferParam(shader, normals, ClothGpuIds.LocalPositions, _localPositions);
            commands.SetComputeBufferParam(shader, normals, ClothGpuIds.NormalStream, _normalStream);
            commands.DispatchCompute(shader, normals, ClothGpuIds.Groups(_boundCount), 1, 1);
        }

        public void Dispose()
        {
            ClothGpuIds.Release(ref _positionStream);
            ClothGpuIds.Release(ref _normalStream);
            ClothGpuIds.Release(ref _bindings);
            ClothGpuIds.Release(ref _boundVertices);
            ClothGpuIds.Release(ref _vertexGroups);
            ClothGpuIds.Release(ref _groupStarts);
            ClothGpuIds.Release(ref _groupTriangles);
            ClothGpuIds.Release(ref _localPositions);
        }

        private void Upload(Mesh mesh, ClothCookedData cooked)
        {
            var bindings = new ClothVertexBinding[_boundCount];
            var boundVertices = new int[_boundCount];
            for (var i = 0; i < _boundCount; i++)
            {
                bindings[i] = cooked.VertexBindings[i];
                boundVertices[i] = cooked.BoundVertices[i];
            }

            BuildNormalGroups(mesh, bindings, boundVertices, out var vertexGroups, out var groupStarts, out var groupTriangles);

            _bindings = ClothGpuIds.Structured<ClothVertexBinding>(bindings.Length);
            _bindings.SetData(bindings);
            _boundVertices = ClothGpuIds.Structured<int>(boundVertices.Length);
            _boundVertices.SetData(boundVertices);
            _vertexGroups = ClothGpuIds.Structured<int>(vertexGroups.Length);
            _vertexGroups.SetData(vertexGroups);
            _groupStarts = ClothGpuIds.Structured<int>(groupStarts.Length);
            _groupStarts.SetData(groupStarts);
            _groupTriangles = ClothGpuIds.Structured<int3>(groupTriangles.Length);
            if (groupTriangles.Length > 0)
            {
                _groupTriangles.SetData(groupTriangles);
            }

            _localPositions = ClothGpuIds.Structured<float3>(_boundCount);
        }

        // 同じ粒子に同じ重みで結び付いた頂点 (UV や法線の継ぎ目で分かれた頂点) を 1 つの組にし、組の三角形をすべて法線に使う。
        // 三角形は 3 頂点とも布に結び付いたものだけを使う。布の外の頂点は頂点バッファの中身が今の形と合わない。
        private static void BuildNormalGroups(
            Mesh mesh,
            ClothVertexBinding[] bindings,
            int[] boundVertices,
            out int[] vertexGroups,
            out int[] groupStarts,
            out int3[] groupTriangles)
        {
            var boundIndexOf = new int[mesh.vertexCount];
            for (var v = 0; v < boundIndexOf.Length; v++)
            {
                boundIndexOf[v] = -1;
            }

            for (var i = 0; i < boundVertices.Length; i++)
            {
                boundIndexOf[boundVertices[i]] = i;
            }

            vertexGroups = new int[bindings.Length];
            var groupOfBinding = new Dictionary<(int, int, int, float, float, float, float), int>();
            for (var i = 0; i < bindings.Length; i++)
            {
                var b = bindings[i];
                var key = (b.ParticleA, b.ParticleB, b.ParticleC, b.Barycentric.x, b.Barycentric.y, b.Barycentric.z, b.NormalOffset);
                if (!groupOfBinding.TryGetValue(key, out var group))
                {
                    group = groupOfBinding.Count;
                    groupOfBinding.Add(key, group);
                }

                vertexGroups[i] = group;
            }

            var trianglesOfGroup = new List<int3>[groupOfBinding.Count];
            for (var subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
            {
                if (mesh.GetTopology(subMesh) != MeshTopology.Triangles)
                {
                    continue;
                }

                var indices = mesh.GetTriangles(subMesh);
                for (var t = 0; t + 2 < indices.Length; t += 3)
                {
                    var a = boundIndexOf[indices[t]];
                    var b = boundIndexOf[indices[t + 1]];
                    var c = boundIndexOf[indices[t + 2]];
                    if (a < 0 || b < 0 || c < 0)
                    {
                        continue;
                    }

                    var face = new int3(a, b, c);
                    AddFace(trianglesOfGroup, vertexGroups[a], face);
                    if (vertexGroups[b] != vertexGroups[a])
                    {
                        AddFace(trianglesOfGroup, vertexGroups[b], face);
                    }

                    if (vertexGroups[c] != vertexGroups[a] && vertexGroups[c] != vertexGroups[b])
                    {
                        AddFace(trianglesOfGroup, vertexGroups[c], face);
                    }
                }
            }

            groupStarts = new int[trianglesOfGroup.Length + 1];
            var flat = new List<int3>();
            for (var g = 0; g < trianglesOfGroup.Length; g++)
            {
                groupStarts[g] = flat.Count;
                if (trianglesOfGroup[g] != null)
                {
                    flat.AddRange(trianglesOfGroup[g]);
                }
            }

            groupStarts[trianglesOfGroup.Length] = flat.Count;
            groupTriangles = flat.ToArray();
        }

        private static void AddFace(List<int3>[] trianglesOfGroup, int group, int3 face)
        {
            (trianglesOfGroup[group] ??= new List<int3>()).Add(face);
        }

        private static void RequireFloat3(Mesh mesh, VertexAttribute attribute)
        {
            if (!mesh.HasVertexAttribute(attribute))
            {
                throw new ArgumentException($"mesh '{mesh.name}' has no {attribute}", nameof(mesh));
            }

            var format = mesh.GetVertexAttributeFormat(attribute);
            var dimension = mesh.GetVertexAttributeDimension(attribute);
            if (format != VertexAttributeFormat.Float32 || dimension != 3)
            {
                throw new ArgumentException(
                    $"mesh '{mesh.name}' stores {attribute} as {format} x{dimension}; the GPU cloth writes only Float32 x3",
                    nameof(mesh));
            }
        }
    }
}
