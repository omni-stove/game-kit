using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth
{
    [Serializable]
    public sealed class ClothCookedData
    {
        [SerializeField]
        private string _partId = string.Empty;

        [SerializeField]
        private int _sourceVertexCount;

        [SerializeField]
        private Vector3[] _particlePositions = Array.Empty<Vector3>();

        [SerializeField]
        private BoneWeight[] _particleSkinWeights = Array.Empty<BoneWeight>();

        [SerializeField]
        private float[] _particlePinWeights = Array.Empty<float>();

        [SerializeField]
        private ClothStretchConstraint[] _stretchConstraints = Array.Empty<ClothStretchConstraint>();

        [SerializeField]
        private ClothBendConstraint[] _bendConstraints = Array.Empty<ClothBendConstraint>();

        [SerializeField]
        private int[] _boundVertices = Array.Empty<int>();

        [SerializeField]
        private ClothVertexBinding[] _vertexBindings = Array.Empty<ClothVertexBinding>();

        [SerializeField]
        private int[] _particleTriangles = Array.Empty<int>();

        public ClothCookedData()
        {
        }

        public ClothCookedData(
            string partId,
            int sourceVertexCount,
            Vector3[] particlePositions,
            BoneWeight[] particleSkinWeights,
            float[] particlePinWeights,
            ClothStretchConstraint[] stretchConstraints,
            ClothBendConstraint[] bendConstraints,
            int[] boundVertices,
            ClothVertexBinding[] vertexBindings,
            int[] particleTriangles = null)
        {
            _partId = partId;
            _sourceVertexCount = sourceVertexCount;
            _particlePositions = Copy(particlePositions, nameof(particlePositions));
            _particleSkinWeights = Copy(particleSkinWeights, nameof(particleSkinWeights));
            _particlePinWeights = Copy(particlePinWeights, nameof(particlePinWeights));
            _stretchConstraints = Copy(stretchConstraints, nameof(stretchConstraints));
            _bendConstraints = Copy(bendConstraints, nameof(bendConstraints));
            _boundVertices = Copy(boundVertices, nameof(boundVertices));
            _vertexBindings = Copy(vertexBindings, nameof(vertexBindings));
            _particleTriangles = particleTriangles == null ? Array.Empty<int>() : (int[])particleTriangles.Clone();
            Validate();
        }

        public string PartId => _partId ?? string.Empty;

        public int SourceVertexCount => _sourceVertexCount;

        public int ParticleCount => Length(_particlePositions);

        public IReadOnlyList<Vector3> ParticlePositions => _particlePositions ?? Array.Empty<Vector3>();

        public IReadOnlyList<BoneWeight> ParticleSkinWeights => _particleSkinWeights ?? Array.Empty<BoneWeight>();

        public IReadOnlyList<float> ParticlePinWeights => _particlePinWeights ?? Array.Empty<float>();

        public IReadOnlyList<ClothStretchConstraint> StretchConstraints => _stretchConstraints ?? Array.Empty<ClothStretchConstraint>();

        public IReadOnlyList<ClothBendConstraint> BendConstraints => _bendConstraints ?? Array.Empty<ClothBendConstraint>();

        public IReadOnlyList<int> BoundVertices => _boundVertices ?? Array.Empty<int>();

        public IReadOnlyList<ClothVertexBinding> VertexBindings => _vertexBindings ?? Array.Empty<ClothVertexBinding>();

        public IReadOnlyList<int> ParticleTriangles => _particleTriangles ?? Array.Empty<int>();

        public int TriangleCount => Length(_particleTriangles) / 3;

        public bool IsCookedFor(int vertexCount)
        {
            return ParticleCount > 0 && _sourceVertexCount == vertexCount;
        }

        // アセットに保存された中身は Unity が直に書き戻すので、Solver に渡す前にここで添字と値を確かめる。
        public void Validate()
        {
            if (string.IsNullOrEmpty(_partId))
            {
                throw new InvalidOperationException("cooked cloth data has no part id");
            }

            var particles = ParticleCount;
            if (_sourceVertexCount < 0)
            {
                throw new InvalidOperationException($"cooked cloth '{_partId}' has a negative vertex count {_sourceVertexCount}");
            }

            if (Length(_particleSkinWeights) != particles || Length(_particlePinWeights) != particles)
            {
                throw new InvalidOperationException(
                    $"cooked cloth '{_partId}' has {particles} particles, {Length(_particleSkinWeights)} skin weights and {Length(_particlePinWeights)} pin weights");
            }

            for (var i = 0; i < particles; i++)
            {
                var pin = _particlePinWeights[i];
                if (!(pin >= 0f && pin <= 1f))
                {
                    throw new InvalidOperationException($"cooked cloth '{_partId}' particle {i} has pin weight {pin} outside 0 to 1");
                }
            }

            for (var i = 0; i < Length(_stretchConstraints); i++)
            {
                var c = _stretchConstraints[i];
                CheckParticle(c.ParticleA, particles, "stretch", i);
                CheckParticle(c.ParticleB, particles, "stretch", i);
                if (c.ParticleA == c.ParticleB || !(c.RestLength >= 0f) || float.IsInfinity(c.RestLength))
                {
                    throw new InvalidOperationException($"cooked cloth '{_partId}' stretch constraint {i} is degenerate");
                }
            }

            for (var i = 0; i < Length(_bendConstraints); i++)
            {
                var c = _bendConstraints[i];
                CheckParticle(c.ParticleA, particles, "bend", i);
                CheckParticle(c.ParticleB, particles, "bend", i);
                CheckParticle(c.ParticleC, particles, "bend", i);
                CheckParticle(c.ParticleD, particles, "bend", i);
                if (float.IsNaN(c.RestAngle) || float.IsInfinity(c.RestAngle))
                {
                    throw new InvalidOperationException($"cooked cloth '{_partId}' bend constraint {i} has no rest angle");
                }
            }

            if (Length(_boundVertices) != Length(_vertexBindings))
            {
                throw new InvalidOperationException(
                    $"cooked cloth '{_partId}' has {Length(_boundVertices)} bound vertices for {Length(_vertexBindings)} bindings");
            }

            for (var i = 0; i < Length(_vertexBindings); i++)
            {
                var vertex = _boundVertices[i];
                if (vertex < 0 || vertex >= _sourceVertexCount)
                {
                    throw new InvalidOperationException($"cooked cloth '{_partId}' binding {i} points at vertex {vertex} of {_sourceVertexCount}");
                }

                var b = _vertexBindings[i];
                CheckParticle(b.ParticleA, particles, "binding", i);
                CheckParticle(b.ParticleB, particles, "binding", i);
                CheckParticle(b.ParticleC, particles, "binding", i);
            }

            if (Length(_particleTriangles) % 3 != 0)
            {
                throw new InvalidOperationException(
                    $"cooked cloth '{_partId}' has {Length(_particleTriangles)} triangle indices, which is not a multiple of 3");
            }

            for (var i = 0; i < Length(_particleTriangles); i++)
            {
                CheckParticle(_particleTriangles[i], particles, "triangle", i / 3);
            }
        }

        private void CheckParticle(int particle, int particles, string kind, int index)
        {
            if (particle < 0 || particle >= particles)
            {
                throw new InvalidOperationException($"cooked cloth '{_partId}' {kind} {index} points at particle {particle} of {particles}");
            }
        }

        private static int Length<T>(T[] array)
        {
            return array?.Length ?? 0;
        }

        private static T[] Copy<T>(T[] source, string name)
        {
            if (source == null)
            {
                throw new ArgumentNullException(name);
            }

            return (T[])source.Clone();
        }
    }
}
