using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    [CreateAssetMenu(fileName = "HumanRecoilSettings", menuName = "GameKit/Human Recoil Settings")]
    public sealed class HumanRecoilSettings : ScriptableObject
    {
        [SerializeField, Min(0.01f), Tooltip("傾いて戻る速さ (1/秒)。大きいほど速い")]
        private float _sharpness = HumanRecoilSpec.DefaultSharpness;

        [SerializeField, Range(0f, 90f), Tooltip("続けて撃たれても傾く角度の上限 (度)")]
        private float _maxDegrees = HumanRecoilSpec.DefaultMaxDegrees;

        [SerializeField, Min(0f), Tooltip("カメラからこの距離 (m) より遠ければ傾けない。0 なら切らない")]
        private float _maxCameraDistance = HumanRecoilSpec.DefaultMaxCameraDistance;

        public float Sharpness
        {
            get => _sharpness;
            set => _sharpness = value;
        }

        public float MaxDegrees
        {
            get => _maxDegrees;
            set => _maxDegrees = value;
        }

        public float MaxCameraDistance
        {
            get => _maxCameraDistance;
            set => _maxCameraDistance = value;
        }

        public HumanRecoilSpec ToSpec()
        {
            try
            {
                return new HumanRecoilSpec(_sharpness, _maxDegrees, _maxCameraDistance);
            }
            catch (ArgumentOutOfRangeException e)
            {
                var source = string.IsNullOrEmpty(name) ? "(unnamed human recoil settings)" : name;
                throw new InvalidOperationException($"human recoil settings '{source}' are invalid: {e.Message}", e);
            }
        }
    }
}
