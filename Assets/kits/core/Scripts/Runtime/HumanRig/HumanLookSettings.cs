using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    [CreateAssetMenu(fileName = "HumanLookSettings", menuName = "GameKit/Human Look Settings")]
    public sealed class HumanLookSettings : ScriptableObject
    {
        [SerializeField, Range(0f, 90f), Tooltip("左右へ向く角度の上限 (度)")]
        private float _maxYawDegrees = HumanLookSpec.DefaultMaxYawDegrees;

        [SerializeField, Range(0f, 90f), Tooltip("上へ向く角度の上限 (度)")]
        private float _maxPitchUpDegrees = HumanLookSpec.DefaultMaxPitchUpDegrees;

        [SerializeField, Range(0f, 90f), Tooltip("下へ向く角度の上限 (度)")]
        private float _maxPitchDownDegrees = HumanLookSpec.DefaultMaxPitchDownDegrees;

        [SerializeField, Range(0f, 180f), Tooltip("体の前からこの角度 (度) より横や後ろの注視点は諦めて正面へ戻す")]
        private float _giveUpYawDegrees = HumanLookSpec.DefaultGiveUpYawDegrees;

        [SerializeField, Min(0f), Tooltip("諦めたあと、この角度 (度) だけ余分に前へ来るまで向かない")]
        private float _regainMarginDegrees = HumanLookSpec.DefaultRegainMarginDegrees;

        [SerializeField, Min(0.01f), Tooltip("注視点を追う速さ (1/秒)。大きいほど速い")]
        private float _sharpness = HumanLookSpec.DefaultSharpness;

        [SerializeField, Min(0f), Tooltip("向き始める・正面へ戻すのにかける秒数")]
        private float _blendSeconds = HumanLookSpec.DefaultBlendSeconds;

        [SerializeField, Range(0f, 1f), Tooltip("向きのうち胴が受け持つ割合")]
        private float _torsoShare = HumanLookSpec.DefaultTorsoShare;

        [SerializeField, Range(0f, 1f), Tooltip("向きのうち首が受け持つ割合。残りは頭")]
        private float _neckShare = HumanLookSpec.DefaultNeckShare;

        [SerializeField, Min(0f), Tooltip("カメラからこの距離 (m) より遠ければ正面へ戻して計算を切る。0 なら切らない")]
        private float _maxCameraDistance = HumanLookSpec.DefaultMaxCameraDistance;

        public float MaxYawDegrees
        {
            get => _maxYawDegrees;
            set => _maxYawDegrees = value;
        }

        public float MaxPitchUpDegrees
        {
            get => _maxPitchUpDegrees;
            set => _maxPitchUpDegrees = value;
        }

        public float MaxPitchDownDegrees
        {
            get => _maxPitchDownDegrees;
            set => _maxPitchDownDegrees = value;
        }

        public float GiveUpYawDegrees
        {
            get => _giveUpYawDegrees;
            set => _giveUpYawDegrees = value;
        }

        public float RegainMarginDegrees
        {
            get => _regainMarginDegrees;
            set => _regainMarginDegrees = value;
        }

        public float Sharpness
        {
            get => _sharpness;
            set => _sharpness = value;
        }

        public float BlendSeconds
        {
            get => _blendSeconds;
            set => _blendSeconds = value;
        }

        public float TorsoShare
        {
            get => _torsoShare;
            set => _torsoShare = value;
        }

        public float NeckShare
        {
            get => _neckShare;
            set => _neckShare = value;
        }

        public float MaxCameraDistance
        {
            get => _maxCameraDistance;
            set => _maxCameraDistance = value;
        }

        public HumanLookSpec ToSpec()
        {
            try
            {
                return new HumanLookSpec(
                    _maxYawDegrees, _maxPitchUpDegrees, _maxPitchDownDegrees, _giveUpYawDegrees, _regainMarginDegrees, _sharpness,
                    _blendSeconds, _torsoShare, _neckShare, _maxCameraDistance);
            }
            catch (ArgumentOutOfRangeException e)
            {
                var source = string.IsNullOrEmpty(name) ? "(unnamed human look settings)" : name;
                throw new InvalidOperationException($"human look settings '{source}' are invalid: {e.Message}", e);
            }
        }
    }
}
