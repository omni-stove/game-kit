using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    [CreateAssetMenu(fileName = "HumanArmSettings", menuName = "GameKit/Human Arm Settings")]
    public sealed class HumanArmSettings : ScriptableObject
    {
        [SerializeField, Min(0f), Tooltip("手首から手のひらまでの長さ (m)")]
        private float _palmMeters = HumanArmSpec.DefaultPalmMeters;

        [SerializeField, Range(1f, 90f), Tooltip("IK を解き始める T ポーズで、肘を曲げておく角度 (度)")]
        private float _startFlexDegrees = HumanArmSpec.DefaultStartFlexDegrees;

        [SerializeField, Range(0f, 1f), Tooltip("手首のひねりのうち、前腕に受け持たせる割合")]
        private float _forearmTwist = HumanArmSpec.DefaultForearmTwist;

        [SerializeField, Range(0f, 90f), Tooltip("握った指の、節ごとに曲げる角度 (度)")]
        private float _fingerCurlDegrees = HumanArmSpec.DefaultFingerCurlDegrees;

        [SerializeField, Range(0.01f, 1f), Tooltip("腕の長さのうち、手を届かせるのに使ってよい割合。1 なら伸ばしきる")]
        private float _maxReach = HumanArmSpec.DefaultMaxReach;

        public float PalmMeters
        {
            get => _palmMeters;
            set => _palmMeters = value;
        }

        public float StartFlexDegrees
        {
            get => _startFlexDegrees;
            set => _startFlexDegrees = value;
        }

        public float ForearmTwist
        {
            get => _forearmTwist;
            set => _forearmTwist = value;
        }

        public float FingerCurlDegrees
        {
            get => _fingerCurlDegrees;
            set => _fingerCurlDegrees = value;
        }

        public float MaxReach
        {
            get => _maxReach;
            set => _maxReach = value;
        }

        public HumanArmSpec ToSpec()
        {
            try
            {
                return new HumanArmSpec(_palmMeters, _startFlexDegrees, _forearmTwist, _fingerCurlDegrees, _maxReach);
            }
            catch (ArgumentOutOfRangeException e)
            {
                var source = string.IsNullOrEmpty(name) ? "(unnamed human arm settings)" : name;
                throw new InvalidOperationException($"human arm settings '{source}' are invalid: {e.Message}", e);
            }
        }
    }
}
