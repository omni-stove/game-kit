using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    [CreateAssetMenu(fileName = "HandContactSettings", menuName = "GameKit/Hand Contact Settings")]
    public sealed class HandContactSettings : ScriptableObject
    {
        [SerializeField, Min(0f), Tooltip("手を添える・離すのにかける秒数")]
        private float _blendSeconds = HandContactSpec.DefaultBlendSeconds;

        [SerializeField, Min(0.01f), Tooltip("手を当てる位置が変わったときに移る速さ (1/秒)。大きいほど速い")]
        private float _moveSharpness = HandContactSpec.DefaultMoveSharpness;

        [SerializeField, Min(0f), Tooltip("腕の長さよりこの長さ (m) を超えて遠い所には手を伸ばさない")]
        private float _overreachMeters = HandContactSpec.DefaultOverreachMeters;

        [SerializeField, Min(0f), Tooltip("カメラからこの距離 (m) より遠ければ手を離して計算を切る。0 なら切らない")]
        private float _maxCameraDistance = HandContactSpec.DefaultMaxCameraDistance;

        public float BlendSeconds
        {
            get => _blendSeconds;
            set => _blendSeconds = value;
        }

        public float MoveSharpness
        {
            get => _moveSharpness;
            set => _moveSharpness = value;
        }

        public float OverreachMeters
        {
            get => _overreachMeters;
            set => _overreachMeters = value;
        }

        public float MaxCameraDistance
        {
            get => _maxCameraDistance;
            set => _maxCameraDistance = value;
        }

        public HandContactSpec ToSpec()
        {
            try
            {
                return new HandContactSpec(_blendSeconds, _moveSharpness, _overreachMeters, _maxCameraDistance);
            }
            catch (ArgumentOutOfRangeException e)
            {
                var source = string.IsNullOrEmpty(name) ? "(unnamed hand contact settings)" : name;
                throw new InvalidOperationException($"hand contact settings '{source}' are invalid: {e.Message}", e);
            }
        }
    }
}
