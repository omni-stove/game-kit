using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth
{
    public sealed class ClothParticleMesh
    {
        public const int NewParticle = -1;

        private readonly Vector3[] _positions;
        private readonly int[] _triangles;
        private readonly int[] _sources;

        public ClothParticleMesh(IReadOnlyList<Vector3> positions, IReadOnlyList<int> triangles, IReadOnlyList<int> sources)
        {
            _positions = Copy(positions, nameof(positions));
            _triangles = Copy(triangles, nameof(triangles));
            _sources = Copy(sources, nameof(sources));
            if (_sources.Length != _positions.Length)
            {
                throw new ArgumentException($"{_sources.Length} sources for {_positions.Length} particles", nameof(sources));
            }

            if (_triangles.Length % 3 != 0)
            {
                throw new ArgumentException($"{_triangles.Length} triangle indices are not a multiple of 3", nameof(triangles));
            }

            for (var i = 0; i < _positions.Length; i++)
            {
                var p = _positions[i];
                if (!IsFinite(p.x) || !IsFinite(p.y) || !IsFinite(p.z))
                {
                    throw new ArgumentException($"particle {i} is at {p}", nameof(positions));
                }

                if (_sources[i] < NewParticle)
                {
                    throw new ArgumentException($"particle {i} has source {_sources[i]}", nameof(sources));
                }
            }

            for (var i = 0; i < _triangles.Length; i++)
            {
                if (_triangles[i] < 0 || _triangles[i] >= _positions.Length)
                {
                    throw new ArgumentException($"triangle index {i} points at particle {_triangles[i]} of {_positions.Length}", nameof(triangles));
                }
            }
        }

        public int ParticleCount => _positions.Length;

        public int TriangleCount => _triangles.Length / 3;

        public IReadOnlyList<Vector3> Positions => _positions;

        public IReadOnlyList<int> Triangles => _triangles;

        public IReadOnlyList<int> Sources => _sources;

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static T[] Copy<T>(IReadOnlyList<T> source, string name)
        {
            if (source == null)
            {
                throw new ArgumentNullException(name);
            }

            var copy = new T[source.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = source[i];
            }

            return copy;
        }
    }
}
