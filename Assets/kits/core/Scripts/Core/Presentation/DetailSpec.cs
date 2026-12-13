using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // カメラからの距離で見た目の詳細度を切り替える調整値。長さは世界の単位で書く。
    // Levels の i 番目より近ければ段 i、どれより遠ければ最後の段 (Levels の数) になるので、段は Levels の数より 1 つ多い。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class DetailSpec
    {
        // 描かない距離を持たないことを表す。今の見え方を変えないよう、既定はこれにする。
        public const float NoCullDistance = 0f;
        public const float DefaultCullDistance = NoCullDistance;
        public const float DefaultHysteresis = 1f;
        public const int DefaultChecksPerFrame = 64;

        private readonly float[] _levels;

        public DetailSpec(
            IReadOnlyList<float> levels = null,
            float cullDistance = DefaultCullDistance,
            float hysteresis = DefaultHysteresis,
            int checksPerFrame = DefaultChecksPerFrame)
        {
            _levels = Levels(levels);
            CullDistance = SpecGuard.NonNegativeFinite(cullDistance, nameof(cullDistance));
            if (CullDistance > 0f && _levels.Length > 0 && CullDistance <= _levels[_levels.Length - 1])
            {
                throw new ArgumentOutOfRangeException(
                    nameof(cullDistance), cullDistance, nameof(cullDistance) + " must be farther than the last of the levels, or 0 to always draw");
            }

            Hysteresis = SpecGuard.NonNegativeFinite(hysteresis, nameof(hysteresis));
            ChecksPerFrame = SpecGuard.AtLeast(checksPerFrame, 1, nameof(checksPerFrame));
        }

        public static DetailSpec Default { get; } = new DetailSpec();

        // 段の境目の距離。近い順に並び、どれも 0 より大きい。
        public IReadOnlyList<float> LevelDistances => _levels;

        public int LevelCount => _levels.Length + 1;

        // これより遠いと描かない。0 なら距離で消さない。
        public float CullDistance { get; }

        public bool Culls => CullDistance > 0f;

        // 境目をこの距離だけ越えるまで段を変えない。境目の前後を行き来しても見た目がちらつかないようにするため。
        public float Hysteresis { get; }

        // 1 フレームに距離を調べる数の上限。数の多い盤でも、毎フレーム全部を調べずに何フレームかに分けて回す。
        public int ChecksPerFrame { get; }

        // 段が 1 つで描かない距離も無ければ、距離で変わる物が無いので調べなくてよい。
        public bool ChangesWithDistance => _levels.Length > 0 || Culls;

        private static float[] Levels(IReadOnlyList<float> levels)
        {
            if (levels == null)
            {
                return Array.Empty<float>();
            }

            var copy = new float[levels.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                var distance = levels[i];
                if (!(SpecGuard.IsFinite(distance) && distance > 0f))
                {
                    throw new ArgumentOutOfRangeException(nameof(levels), distance, nameof(levels) + " must hold finite distances greater than 0");
                }

                if (i > 0 && distance <= copy[i - 1])
                {
                    throw new ArgumentOutOfRangeException(nameof(levels), distance, nameof(levels) + " must be in order from near to far without repeats");
                }

                copy[i] = distance;
            }

            return copy;
        }
    }
}
