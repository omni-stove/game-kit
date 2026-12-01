using System;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace GameKit.Cloth
{
    internal sealed class ClothSelfCollisionGpu : IDisposable
    {
        // GPU では接触を集めながら数を知れないので、粒子の数に比例した枠を先に取る。溢れた接触は捨てる。
        public const int MaxContactsPerParticle = 32;

        // 自己衝突の dispatch は拘束の dispatch の間に挟まるので、Profiler の GPU 時間で切り分けられるよう名前を付けて囲む。
        public const string ProfilerSampleName = "ClothSelfCollision";

        private const int SumsPerParticle = 4;
        private const int ContactArgsCount = 3;
        private const int ContactArgsStride = 4;

        private readonly ClothSelfCollisionGpuKernels _kernels;
        private readonly int _particleCount;
        private readonly int _edgeCount;
        private readonly int _contactCapacity;
        private readonly float _thickness;
        private float _restThickness;
        private float3[] _otherPositionData = Array.Empty<float3>();
        private bool _otherPositionsDirty;
        private int _otherParticleCount;

        private GraphicsBuffer _triangles;
        private GraphicsBuffer _edges;
        private GraphicsBuffer _restPositions;
        private GraphicsBuffer _contacts;
        private GraphicsBuffer _contactCount;
        private GraphicsBuffer _contactArgs;
        private GraphicsBuffer _sums;
        private ClothSelfCollisionGpuBvh _triangleTree;
        private ClothSelfCollisionGpuBvh _edgeTree;

        private GraphicsBuffer _otherTriangles;
        private GraphicsBuffer _otherEdges;
        private GraphicsBuffer _otherRestPositions;
        private GraphicsBuffer _otherPositions;
        private ClothSelfCollisionGpuBvh _otherTriangleTree;
        private ClothSelfCollisionGpuBvh _otherEdgeTree;

        public ClothSelfCollisionGpu(ClothSelfCollisionGpuKernels kernels, int3[] triangles, int2[] edges, float3[] restPositions, float thickness)
        {
            _kernels = kernels ?? throw new ArgumentNullException(nameof(kernels));
            _particleCount = restPositions.Length;
            _edgeCount = edges.Length;
            _thickness = thickness;
            _restThickness = thickness;
            _contactCapacity = math.max(1, _particleCount * MaxContactsPerParticle);
            try
            {
                _triangles = Upload(triangles);
                _edges = Upload(edges);
                _restPositions = Upload(restPositions);
                _contacts = ClothGpuIds.Structured<ClothSelfContact>(_contactCapacity);
                _contactCount = ClothGpuIds.Structured<uint>(1);
                _contactArgs = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments | GraphicsBuffer.Target.Raw, ContactArgsCount, ContactArgsStride);
                _sums = ClothGpuIds.Structured<int>(_particleCount * SumsPerParticle);
                _triangleTree = new ClothSelfCollisionGpuBvh(triangles.Length);
                _edgeTree = new ClothSelfCollisionGpuBvh(edges.Length);
                SetOthers(ClothOtherClothShape.Empty);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        // 焼いた形 (ローカル空間) と比べる厚み。
        public float RestThickness
        {
            get => _restThickness;
            set => _restThickness = value;
        }

        public void SetOthers(ClothOtherClothShape shape)
        {
            ReleaseOthers();
            _otherParticleCount = shape.ParticleCount;
            _otherTriangles = Upload(shape.Triangles);
            _otherEdges = Upload(shape.Edges);
            _otherRestPositions = Upload(shape.RestPositions);
            _otherPositions = Upload(shape.RestPositions);
            _otherTriangleTree = new ClothSelfCollisionGpuBvh(shape.Triangles.Length);
            _otherEdgeTree = new ClothSelfCollisionGpuBvh(shape.Edges.Length);
            _otherPositionData = new float3[shape.ParticleCount];
            _otherPositionsDirty = false;
        }

        // 前の記録がまだバッファを読んでいることがあるので、ここでは写しを取るだけにし、Step で流す前に書く。
        public void MoveOthers(NativeArray<float3> worldPositions)
        {
            NativeArray<float3>.Copy(worldPositions, _otherPositionData, _otherParticleCount);
            _otherPositionsDirty = true;
        }

        public void UploadOthers()
        {
            if (!_otherPositionsDirty)
            {
                return;
            }

            if (_otherParticleCount > 0)
            {
                _otherPositions.SetData(_otherPositionData);
            }

            _otherPositionsDirty = false;
        }

        public void RecordOtherTrees(CommandBuffer cmd)
        {
            cmd.BeginSample(ProfilerSampleName);
            _otherTriangleTree.RecordTriangles(cmd, _kernels, _otherTriangles, _otherPositions, _otherPositions);
            _otherEdgeTree.RecordEdges(cmd, _kernels, _otherEdges, _otherPositions, _otherPositions);
            cmd.EndSample(ProfilerSampleName);
        }

        public void RecordGather(CommandBuffer cmd, GraphicsBuffer positions, GraphicsBuffer starts, GraphicsBuffer inverseMasses)
        {
            cmd.BeginSample(ProfilerSampleName);
            var shader = _kernels.Shader;
            _triangleTree.RecordTriangles(cmd, _kernels, _triangles, starts, positions);
            _edgeTree.RecordEdges(cmd, _kernels, _edges, starts, positions);

            cmd.SetComputeIntParam(shader, ClothGpuIds.ParticleCount, _particleCount);
            cmd.SetComputeIntParam(shader, ClothGpuIds.EdgeCount, _edgeCount);
            cmd.SetComputeIntParam(shader, ClothGpuIds.ContactCapacity, _contactCapacity);
            cmd.SetComputeFloatParam(shader, ClothGpuIds.Thickness, _thickness);
            cmd.SetComputeFloatParam(shader, ClothGpuIds.RestThickness, _restThickness);

            var reset = _kernels.ResetContacts;
            cmd.SetComputeBufferParam(shader, reset, ClothGpuIds.ContactCount, _contactCount);
            cmd.DispatchCompute(shader, reset, 1, 1, 1);

            var particleGroups = ClothGpuIds.Groups(_particleCount);
            var edgeGroups = ClothGpuIds.Groups(_edgeCount);

            var selfVertices = _kernels.GatherSelfVertices;
            BindGather(cmd, selfVertices, positions, starts, inverseMasses);
            _triangleTree.Bind(cmd, shader, selfVertices);
            cmd.DispatchCompute(shader, selfVertices, particleGroups, 1, 1);

            if (_edgeCount > 0)
            {
                var selfEdges = _kernels.GatherSelfEdges;
                BindGather(cmd, selfEdges, positions, starts, inverseMasses);
                _edgeTree.Bind(cmd, shader, selfEdges);
                cmd.DispatchCompute(shader, selfEdges, edgeGroups, 1, 1);
            }

            if (_otherTriangleTree.LeafCount > 0)
            {
                var otherVertices = _kernels.GatherOtherVertices;
                BindGather(cmd, otherVertices, positions, starts, inverseMasses);
                _otherTriangleTree.Bind(cmd, shader, otherVertices);
                cmd.DispatchCompute(shader, otherVertices, particleGroups, 1, 1);
            }

            if (_otherEdgeTree.LeafCount > 0 && _edgeCount > 0)
            {
                var otherEdges = _kernels.GatherOtherEdges;
                BindGather(cmd, otherEdges, positions, starts, inverseMasses);
                _otherEdgeTree.Bind(cmd, shader, otherEdges);
                cmd.DispatchCompute(shader, otherEdges, edgeGroups, 1, 1);
            }

            var args = _kernels.PrepareContactArgs;
            cmd.SetComputeBufferParam(shader, args, ClothGpuIds.ContactCount, _contactCount);
            cmd.SetComputeBufferParam(shader, args, ClothGpuIds.ContactArgs, _contactArgs);
            cmd.DispatchCompute(shader, args, 1, 1, 1);
            cmd.EndSample(ProfilerSampleName);
        }

        public void RecordSolve(CommandBuffer cmd, GraphicsBuffer positions, GraphicsBuffer inverseMasses)
        {
            cmd.BeginSample(ProfilerSampleName);
            var shader = _kernels.Shader;
            var particleGroups = ClothGpuIds.Groups(_particleCount);
            cmd.SetComputeIntParam(shader, ClothGpuIds.ParticleCount, _particleCount);
            cmd.SetComputeIntParam(shader, ClothGpuIds.ContactCapacity, _contactCapacity);
            cmd.SetComputeFloatParam(shader, ClothGpuIds.Thickness, _thickness);

            var clear = _kernels.ClearSums;
            cmd.SetComputeBufferParam(shader, clear, ClothGpuIds.Sums, _sums);
            cmd.DispatchCompute(shader, clear, particleGroups, 1, 1);

            var solve = _kernels.SolveContacts;
            cmd.SetComputeBufferParam(shader, solve, ClothGpuIds.Contacts, _contacts);
            cmd.SetComputeBufferParam(shader, solve, ClothGpuIds.ContactCount, _contactCount);
            cmd.SetComputeBufferParam(shader, solve, ClothGpuIds.Positions, positions);
            cmd.SetComputeBufferParam(shader, solve, ClothGpuIds.InverseMasses, inverseMasses);
            cmd.SetComputeBufferParam(shader, solve, ClothGpuIds.OtherPositions, _otherPositions);
            cmd.SetComputeBufferParam(shader, solve, ClothGpuIds.Sums, _sums);
            cmd.DispatchCompute(shader, solve, _contactArgs, 0);

            var apply = _kernels.ApplySums;
            cmd.SetComputeBufferParam(shader, apply, ClothGpuIds.Sums, _sums);
            cmd.SetComputeBufferParam(shader, apply, ClothGpuIds.Positions, positions);
            cmd.DispatchCompute(shader, apply, particleGroups, 1, 1);
            cmd.EndSample(ProfilerSampleName);
        }

        public void Dispose()
        {
            ClothGpuIds.Release(ref _triangles);
            ClothGpuIds.Release(ref _edges);
            ClothGpuIds.Release(ref _restPositions);
            ClothGpuIds.Release(ref _contacts);
            ClothGpuIds.Release(ref _contactCount);
            ClothGpuIds.Release(ref _contactArgs);
            ClothGpuIds.Release(ref _sums);
            _triangleTree?.Dispose();
            _edgeTree?.Dispose();
            _triangleTree = null;
            _edgeTree = null;
            ReleaseOthers();
        }

        private void BindGather(CommandBuffer cmd, int kernel, GraphicsBuffer positions, GraphicsBuffer starts, GraphicsBuffer inverseMasses)
        {
            var shader = _kernels.Shader;
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.Triangles, _triangles);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.Edges, _edges);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.RestPositions, _restPositions);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.SubstepStarts, starts);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.InverseMasses, inverseMasses);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.Positions, positions);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.OtherTriangles, _otherTriangles);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.OtherEdges, _otherEdges);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.OtherRestPositions, _otherRestPositions);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.OtherPositions, _otherPositions);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.Contacts, _contacts);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.ContactCount, _contactCount);
        }

        private void ReleaseOthers()
        {
            ClothGpuIds.Release(ref _otherTriangles);
            ClothGpuIds.Release(ref _otherEdges);
            ClothGpuIds.Release(ref _otherRestPositions);
            ClothGpuIds.Release(ref _otherPositions);
            _otherTriangleTree?.Dispose();
            _otherEdgeTree?.Dispose();
            _otherTriangleTree = null;
            _otherEdgeTree = null;
            _otherParticleCount = 0;
        }

        private static GraphicsBuffer Upload<T>(T[] data)
            where T : struct
        {
            var buffer = ClothGpuIds.Structured<T>(data.Length);
            if (data.Length > 0)
            {
                buffer.SetData(data);
            }

            return buffer;
        }
    }
}
