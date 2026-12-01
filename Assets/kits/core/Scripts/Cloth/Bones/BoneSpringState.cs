using System;
using Unity.Mathematics;

namespace GameKit.Cloth
{
    public sealed class BoneSpringState
    {
        private readonly float3[] _positions;
        private readonly float3[] _previousPositions;
        private readonly float3[] _lastTargets;

        public BoneSpringState(int boneCount)
        {
            if (boneCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(boneCount), boneCount, "must be at least 1");
            }

            _positions = new float3[boneCount];
            _previousPositions = new float3[boneCount];
            _lastTargets = new float3[boneCount];
        }

        public int BoneCount => _positions.Length;

        public bool IsInitialized { get; internal set; }

        public float PendingTime { get; internal set; }

        public float3[] Positions => _positions;

        public float3[] PreviousPositions => _previousPositions;

        public ReadOnlySpan<float3> LastTargets => _lastTargets;

        internal float3[] LastTargetsBuffer => _lastTargets;
    }
}
