using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth
{
    [Serializable]
    public sealed class ClothPart
    {
        public const bool DefaultLightweight = false;
        public const ClothReductionKind DefaultReduction = ClothReductionKind.None;
        public const float DefaultReductionRatio = 0.7f;
        public const float DefaultRemeshEdgeScale = 1.5f;
        public const int DefaultRemeshIterations = 5;
        public const float DefaultWeldDistance = 0.0001f;
        public const float FreeWeight = 1f;
        public const float FixedWeight = 0f;

        [SerializeField, Tooltip("部位の Id。Cooker の出力とはこの Id で結び付く")]
        private string _id = string.Empty;

        [SerializeField, Tooltip("頂点ごとの、この部位で揺らす重み。0 の頂点は計算しない")]
        private float[] _simulationWeights = Array.Empty<float>();

        [SerializeField, Tooltip("頂点ごとの Pin の重み。0 でスキンした位置に固定、1 で自由に揺れる")]
        private float[] _pinWeights = Array.Empty<float>();

        [SerializeField]
        private ClothMotionSpec _motion = new ClothMotionSpec();

        [SerializeField]
        private ClothCollisionSpec _collision = new ClothCollisionSpec();

        [SerializeField, Tooltip("軽量モード。揺れの質より計算の軽さを取る")]
        private bool _lightweight = DefaultLightweight;

        [SerializeField, Tooltip("計算する粒子の減らし方")]
        private ClothReductionKind _reduction = DefaultReduction;

        [SerializeField, Range(0.01f, 1f), Tooltip("減らした後に残す粒子の、元の頂点数に対する比率")]
        private float _reductionRatio = DefaultReductionRatio;

        [SerializeField, Min(0.01f), Tooltip("リメッシュで目指す辺の長さ。リダクション後の揺れる領域の平均の辺の長さに対する倍率で、1 より大きいほど粒子が減る")]
        private float _remeshEdgeScale = DefaultRemeshEdgeScale;

        [SerializeField, Min(1), Tooltip("リメッシュで分割・縮約・辺の反転・平滑化を繰り返す回数")]
        private int _remeshIterations = DefaultRemeshIterations;

        [SerializeField, Min(0f), Tooltip("この距離 (メッシュの単位) 以内に重なる頂点を 1 つの粒子にまとめる。UV や法線の継ぎ目で分かれた頂点をつなぐ")]
        private float _weldDistance = DefaultWeldDistance;

        public ClothPart()
        {
        }

        public ClothPart(string id)
        {
            Id = id;
        }

        public string Id
        {
            get => _id ?? string.Empty;
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    throw new ArgumentException("a cloth part needs an id", nameof(Id));
                }

                _id = value;
            }
        }

        public IReadOnlyList<float> SimulationWeights => _simulationWeights ?? Array.Empty<float>();

        public IReadOnlyList<float> PinWeights => _pinWeights ?? Array.Empty<float>();

        public ClothMotionSpec Motion => _motion ??= new ClothMotionSpec();

        public ClothCollisionSpec Collision => _collision ??= new ClothCollisionSpec();

        public bool Lightweight
        {
            get => _lightweight;
            set => _lightweight = value;
        }

        public ClothReductionKind Reduction
        {
            get => _reduction;
            set
            {
                if (!Enum.IsDefined(typeof(ClothReductionKind), value))
                {
                    throw new ArgumentOutOfRangeException(nameof(Reduction), value, "is not a reduction kind");
                }

                _reduction = value;
            }
        }

        public float ReductionRatio
        {
            get => _reductionRatio;
            set
            {
                if (!(value > 0f && value <= 1f))
                {
                    throw new ArgumentOutOfRangeException(nameof(ReductionRatio), value, "must be above 0 and at most 1");
                }

                _reductionRatio = value;
            }
        }

        public float RemeshEdgeScale
        {
            get => _remeshEdgeScale;
            set
            {
                if (!(value > 0f) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(RemeshEdgeScale), value, "must be finite and above 0");
                }

                _remeshEdgeScale = value;
            }
        }

        public int RemeshIterations
        {
            get => _remeshIterations;
            set
            {
                if (value < 1)
                {
                    throw new ArgumentOutOfRangeException(nameof(RemeshIterations), value, "must be at least 1");
                }

                _remeshIterations = value;
            }
        }

        public float WeldDistance
        {
            get => _weldDistance;
            set
            {
                if (!(value >= 0f) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(WeldDistance), value, "must be finite and not negative");
                }

                _weldDistance = value;
            }
        }

        // 渡した側があとで値を変えても部位に響かないよう、確かめてから写しを持つ。
        public void SetMotion(ClothMotionSpec motion)
        {
            if (motion == null)
            {
                throw new ArgumentNullException(nameof(motion));
            }

            var copy = motion.Clone();
            copy.Validate();
            _motion = copy;
        }

        public void SetCollision(ClothCollisionSpec collision)
        {
            if (collision == null)
            {
                throw new ArgumentNullException(nameof(collision));
            }

            var copy = collision.Clone();
            copy.Validate();
            _collision = copy;
        }

        public void SetSimulationWeights(IReadOnlyList<float> weights)
        {
            _simulationWeights = CopyWeights(weights, nameof(weights));
        }

        public void SetPinWeights(IReadOnlyList<float> weights)
        {
            _pinWeights = CopyWeights(weights, nameof(weights));
        }

        // 塗る前の部位は配列が空なので、空は「全頂点を揺らす・どこも固定しない」と読む。
        public float SimulationWeightAt(int vertex)
        {
            return WeightAt(_simulationWeights, vertex, FreeWeight);
        }

        public float PinWeightAt(int vertex)
        {
            return WeightAt(_pinWeights, vertex, FreeWeight);
        }

        // Inspector で入った値は setter を通らないので、Cook や計算を始める前にここで見る。
        public void Validate(int vertexCount = -1)
        {
            Id = _id;
            Reduction = _reduction;
            ReductionRatio = _reductionRatio;
            RemeshEdgeScale = _remeshEdgeScale;
            RemeshIterations = _remeshIterations;
            WeldDistance = _weldDistance;
            Motion.Validate();
            Collision.Validate();
            CheckWeights(_simulationWeights, vertexCount, nameof(SimulationWeights));
            CheckWeights(_pinWeights, vertexCount, nameof(PinWeights));
        }

        private static float WeightAt(float[] weights, int vertex, float fallback)
        {
            if (vertex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(vertex), vertex, "must not be negative");
            }

            if (weights == null || weights.Length == 0)
            {
                return fallback;
            }

            if (vertex >= weights.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(vertex), vertex, "is past the painted weights");
            }

            return weights[vertex];
        }

        private static float[] CopyWeights(IReadOnlyList<float> weights, string name)
        {
            if (weights == null)
            {
                throw new ArgumentNullException(name);
            }

            var copy = new float[weights.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = weights[i];
            }

            CheckWeights(copy, -1, name);
            return copy;
        }

        private static void CheckWeights(float[] weights, int vertexCount, string name)
        {
            if (weights == null || weights.Length == 0)
            {
                return;
            }

            if (vertexCount >= 0 && weights.Length != vertexCount)
            {
                throw new ArgumentException($"{name} has {weights.Length} weights for {vertexCount} vertices", name);
            }

            for (var i = 0; i < weights.Length; i++)
            {
                if (!(weights[i] >= 0f && weights[i] <= 1f))
                {
                    throw new ArgumentOutOfRangeException(name, weights[i], $"weight {i} must be between 0 and 1");
                }
            }
        }
    }
}
