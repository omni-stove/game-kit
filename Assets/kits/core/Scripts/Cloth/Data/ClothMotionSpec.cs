using System;
using UnityEngine;

namespace GameKit.Cloth
{
    [Serializable]
    public sealed class ClothMotionSpec
    {
        public const float DefaultStretchCompliance = 0f;
        public const float DefaultBendCompliance = 0.0001f;
        public const float DefaultShapeCompliance = 0.001f;
        public const float DefaultDamping = 0.05f;
        public const float DefaultGravityScale = 1f;
        public const float DefaultWorldInertiaScale = 1f;
        public const float DefaultLocalInertiaScale = 1f;
        public const float DefaultMaxDistance = 0.2f;
        public const int DefaultSubsteps = 4;
        public const int DefaultIterations = 2;
        public const float DefaultTargetFrequency = 60f;

        [SerializeField, Min(0f), Tooltip("伸びのコンプライアンス (XPBD)。0 で伸びない")]
        private float _stretchCompliance = DefaultStretchCompliance;

        [SerializeField, Min(0f), Tooltip("曲げのコンプライアンス (XPBD)。大きいほど折れやすい")]
        private float _bendCompliance = DefaultBendCompliance;

        [SerializeField, Min(0f), Tooltip("スキンした元の形へ戻すコンプライアンス (XPBD)。大きいほど形を保たない")]
        private float _shapeCompliance = DefaultShapeCompliance;

        [SerializeField, Range(0f, 1f), Tooltip("サブステップごとに速度から引く割合")]
        private float _damping = DefaultDamping;

        [SerializeField, Tooltip("重力の倍率")]
        private float _gravityScale = DefaultGravityScale;

        [SerializeField, Range(0f, 1f), Tooltip("メッシュがワールドで動いた分を布が受け継ぐ割合。0 で動きにそのまま付いていく")]
        private float _worldInertiaScale = DefaultWorldInertiaScale;

        [SerializeField, Range(0f, 1f), Tooltip("骨がメッシュの中で動いた分を布が受け継ぐ割合。0 で骨にそのまま付いていく")]
        private float _localInertiaScale = DefaultLocalInertiaScale;

        [SerializeField, Min(0f), Tooltip("スキンした位置から粒子が離れられる最大の距離 (m)")]
        private float _maxDistance = DefaultMaxDistance;

        [SerializeField, Min(1), Tooltip("1 回の計算を分けるサブステップの数")]
        private int _substeps = DefaultSubsteps;

        [SerializeField, Min(1), Tooltip("サブステップごとに拘束を解く回数")]
        private int _iterations = DefaultIterations;

        [SerializeField, Min(1f), Tooltip("計算する頻度 (Hz)。描画のフレームレートとは別に、この間隔で進める")]
        private float _targetFrequency = DefaultTargetFrequency;

        public float StretchCompliance
        {
            get => _stretchCompliance;
            set => _stretchCompliance = NonNegative(value, nameof(StretchCompliance));
        }

        public float BendCompliance
        {
            get => _bendCompliance;
            set => _bendCompliance = NonNegative(value, nameof(BendCompliance));
        }

        public float ShapeCompliance
        {
            get => _shapeCompliance;
            set => _shapeCompliance = NonNegative(value, nameof(ShapeCompliance));
        }

        public float Damping
        {
            get => _damping;
            set => _damping = UnitInterval(value, nameof(Damping));
        }

        public float GravityScale
        {
            get => _gravityScale;
            set => _gravityScale = Finite(value, nameof(GravityScale));
        }

        public float WorldInertiaScale
        {
            get => _worldInertiaScale;
            set => _worldInertiaScale = UnitInterval(value, nameof(WorldInertiaScale));
        }

        public float LocalInertiaScale
        {
            get => _localInertiaScale;
            set => _localInertiaScale = UnitInterval(value, nameof(LocalInertiaScale));
        }

        public float MaxDistance
        {
            get => _maxDistance;
            set => _maxDistance = NonNegative(value, nameof(MaxDistance));
        }

        public int Substeps
        {
            get => _substeps;
            set => _substeps = AtLeastOne(value, nameof(Substeps));
        }

        public int Iterations
        {
            get => _iterations;
            set => _iterations = AtLeastOne(value, nameof(Iterations));
        }

        public float TargetFrequency
        {
            get => _targetFrequency;
            set
            {
                if (!(value >= 1f) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(TargetFrequency), value, "must be a finite frequency of at least 1 Hz");
                }

                _targetFrequency = value;
            }
        }

        // Inspector で入った値は setter を通らないので、計算を始める前にここで同じ範囲かを見る。
        public void Validate()
        {
            StretchCompliance = _stretchCompliance;
            BendCompliance = _bendCompliance;
            ShapeCompliance = _shapeCompliance;
            Damping = _damping;
            GravityScale = _gravityScale;
            WorldInertiaScale = _worldInertiaScale;
            LocalInertiaScale = _localInertiaScale;
            MaxDistance = _maxDistance;
            Substeps = _substeps;
            Iterations = _iterations;
            TargetFrequency = _targetFrequency;
        }

        public ClothMotionSpec Clone()
        {
            return (ClothMotionSpec)MemberwiseClone();
        }

        private static float NonNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "must be finite and not negative");
            }

            return value;
        }

        private static float UnitInterval(float value, string name)
        {
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(name, value, "must be between 0 and 1");
            }

            return value;
        }

        private static float Finite(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "must be finite");
            }

            return value;
        }

        private static int AtLeastOne(int value, string name)
        {
            if (value < 1)
            {
                throw new ArgumentOutOfRangeException(name, value, "must be at least 1");
            }

            return value;
        }
    }
}
