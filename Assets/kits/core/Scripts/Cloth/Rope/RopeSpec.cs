using System;
using UnityEngine;

namespace GameKit.Cloth
{
    [Serializable]
    public sealed class RopeSpec
    {
        public const int DefaultSegments = 16;
        public const int MinSegments = 2;
        public const int MaxSegments = 1024;
        public const float DefaultSlack = 1.05f;
        public const float MinSlack = 1f;
        public const float DefaultThickness = 0.02f;
        // setter は 0 を拒むので、Inspector の下限は 0 より大きい値にして範囲を揃える。
        public const float MinThickness = 0.0001f;

        // グラップルで巻き取る・繰り出す間は両端の距離が毎フレーム変わるので、少しの変化では作り直さず節を伸び縮みさせる。
        public const float DefaultRebuildRatio = 0.2f;
        // setter は 0 を拒むので、Inspector の下限は 0 より大きい値にして範囲を揃える。
        public const float MinRebuildRatio = 0.0001f;

        // 縄は節の向きを揃えなくてよいので曲げ拘束を作らず、元の直線へ戻す力は弱く、直線から離れられる距離は長く取る。
        public const float DefaultShapeCompliance = 1f;
        public const float DefaultMaxDistance = 10f;

        [SerializeField, Range(MinSegments, MaxSegments), Tooltip("縄を分ける節の数。粒子は節の数 + 1 個になる")]
        private int _segments = DefaultSegments;

        [SerializeField, Min(MinSlack), Tooltip("両端の距離に対する縄の長さの倍率。1 でぴんと張り、大きいほどたるむ")]
        private float _slack = DefaultSlack;

        [SerializeField, Min(MinThickness), Tooltip("縄の太さ (m)")]
        private float _thickness = DefaultThickness;

        [SerializeField, Min(MinRebuildRatio), Tooltip("両端の距離が縄を作ったときの距離からこの割合より大きく変わったら、縄を作り直す")]
        private float _rebuildRatio = DefaultRebuildRatio;

        [SerializeField]
        private ClothMotionSpec _motion = CreateDefaultMotion();

        public int Segments
        {
            get => _segments;
            set
            {
                if (value < MinSegments || value > MaxSegments)
                {
                    throw new ArgumentOutOfRangeException(nameof(Segments), value, $"must be between {MinSegments} and {MaxSegments}");
                }

                _segments = value;
            }
        }

        public int ParticleCount => _segments + 1;

        public float Slack
        {
            get => _slack;
            set
            {
                if (!(value >= MinSlack) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(Slack), value, $"must be finite and at least {MinSlack}");
                }

                _slack = value;
            }
        }

        public float Thickness
        {
            get => _thickness;
            set
            {
                if (!(value > 0f) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(Thickness), value, "must be finite and above 0");
                }

                _thickness = value;
            }
        }

        public float RebuildRatio
        {
            get => _rebuildRatio;
            set
            {
                if (!(value > 0f) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(RebuildRatio), value, "must be finite and above 0");
                }

                _rebuildRatio = value;
            }
        }

        public ClothMotionSpec Motion => _motion ??= CreateDefaultMotion();

        public bool NeedsRebuild(float cookedEndDistance, float endDistance)
        {
            if (!(cookedEndDistance > 0f) || float.IsInfinity(cookedEndDistance))
            {
                throw new ArgumentOutOfRangeException(nameof(cookedEndDistance), cookedEndDistance, "must be finite and above 0");
            }

            if (!(endDistance >= 0f) || float.IsInfinity(endDistance))
            {
                throw new ArgumentOutOfRangeException(nameof(endDistance), endDistance, "must be finite and not negative");
            }

            return Mathf.Abs(endDistance - cookedEndDistance) > cookedEndDistance * _rebuildRatio;
        }

        public static ClothMotionSpec CreateDefaultMotion()
        {
            return new ClothMotionSpec
            {
                ShapeCompliance = DefaultShapeCompliance,
                MaxDistance = DefaultMaxDistance,
            };
        }

        // Inspector で入った値は setter を通らないので、Cook や計算を始める前にここで同じ範囲かを見る。
        public void Validate()
        {
            Segments = _segments;
            Slack = _slack;
            Thickness = _thickness;
            RebuildRatio = _rebuildRatio;
            Motion.Validate();
        }

        public RopeSpec Clone()
        {
            var copy = (RopeSpec)MemberwiseClone();
            copy._motion = Motion.Clone();
            return copy;
        }
    }
}
