using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 骨のパスは ChainIkRig を付けた Transform からの Transform.Find のパス。
    // 既定値を特定のリグに合わせると、別のリグで黙って違う骨を曲げるので、空にして使う側に入れさせる。
    [CreateAssetMenu(fileName = "ChainIkSettings", menuName = "GameKit/Chain Ik Settings")]
    public sealed class ChainIkSettings : ScriptableObject
    {
        [Header("解き方")]
        [SerializeField, Min(1), Tooltip("目標へ寄せる反復の上限。多いほど骨の多い鎖でも届くが重い")]
        private int _iterations = ChainIkSpec.DefaultIterations;

        [SerializeField, Min(0f), Tooltip("先端と目標の距離がこれ以下なら届いたとみなして反復を止める (m)")]
        private float _tolerance = ChainIkSpec.DefaultTolerance;

        [SerializeField, Range(0f, 1f), Tooltip("pole を渡したとき、鎖の曲がる向きを pole へ回す割合")]
        private float _poleWeight = ChainIkSpec.DefaultPoleWeight;

        [SerializeField, Min(0f), Tooltip("IK の重みを目標へ寄せる速さ (1/秒)")]
        private float _weightBlendSpeed = ChainIkSpec.DefaultWeightBlendSpeed;

        [Header("骨")]
        [SerializeField, Tooltip("鎖の根の骨のパス。この骨から回す")]
        private string _rootPath = string.Empty;

        [SerializeField, Tooltip("鎖の先端の骨のパス。根の子孫で、この骨の位置を目標へ届かせる")]
        private string _tipPath = string.Empty;

        public int Iterations
        {
            get => _iterations;
            set => _iterations = value;
        }

        public float Tolerance
        {
            get => _tolerance;
            set => _tolerance = value;
        }

        public float PoleWeight
        {
            get => _poleWeight;
            set => _poleWeight = value;
        }

        public float WeightBlendSpeed
        {
            get => _weightBlendSpeed;
            set => _weightBlendSpeed = value;
        }

        public string RootPath
        {
            get => _rootPath;
            set => _rootPath = value;
        }

        public string TipPath
        {
            get => _tipPath;
            set => _tipPath = value;
        }

        public ChainIkSpec ToChainIkSpec()
        {
            try
            {
                return new ChainIkSpec(_iterations, _tolerance, _poleWeight, _weightBlendSpeed);
            }
            catch (ArgumentOutOfRangeException e)
            {
                throw new InvalidOperationException($"chain ik settings '{SourceName}' are invalid: {e.Message}", e);
            }
        }

        public void CopyFrom(ChainIkSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            _iterations = spec.Iterations;
            _tolerance = spec.Tolerance;
            _poleWeight = spec.PoleWeight;
            _weightBlendSpeed = spec.WeightBlendSpeed;
        }

        private string SourceName => string.IsNullOrEmpty(name) ? "(unnamed chain ik settings)" : name;
    }
}
