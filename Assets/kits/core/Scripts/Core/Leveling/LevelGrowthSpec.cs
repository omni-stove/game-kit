using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class LevelGrowthSpec
    {
        private readonly float[] _gains;

        public LevelGrowthSpec(string statId, IReadOnlyList<float> gains)
        {
            StatId = SpecLists.Id(statId, nameof(statId));
            if (gains == null)
            {
                throw new ArgumentNullException(nameof(gains));
            }

            if (gains.Count == 0)
            {
                throw new ArgumentException(nameof(gains) + " must have at least one value", nameof(gains));
            }

            _gains = new float[gains.Count];
            for (var i = 0; i < _gains.Length; i++)
            {
                if (float.IsNaN(gains[i]) || float.IsInfinity(gains[i]))
                {
                    throw new ArgumentOutOfRangeException(nameof(gains), gains[i], nameof(gains) + " must be finite");
                }

                _gains[i] = gains[i];
            }
        }

        public string StatId { get; }

        public IReadOnlyList<float> Gains => _gains;

        // 毎レベル同じ伸びを上限の数だけ書かずに済むよう、1 つだけなら毎レベルその値と読む。
        public float GainOnReaching(int level)
        {
            if (level < 2)
            {
                return 0f;
            }

            if (_gains.Length == 1)
            {
                return _gains[0];
            }

            if (level - 2 >= _gains.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, nameof(level) + " must be at most " + (_gains.Length + 1));
            }

            return _gains[level - 2];
        }
    }
}
