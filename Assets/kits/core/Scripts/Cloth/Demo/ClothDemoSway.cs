using System;
using UnityEngine;

namespace GameKit.Cloth
{
    public sealed class ClothDemoSway : MonoBehaviour
    {
        public const float DefaultAmplitude = 0.25f;
        public const float DefaultPeriodSeconds = 1.6f;

        [SerializeField, Tooltip("動く向き (ローカル)")]
        private Vector3 _axis = Vector3.right;

        [SerializeField, Min(0f), Tooltip("片側へ動く距離 (m)")]
        private float _amplitude = DefaultAmplitude;

        [SerializeField, Min(0.01f), Tooltip("一往復にかける秒数")]
        private float _periodSeconds = DefaultPeriodSeconds;

        private Vector3 _origin;
        private float _time;

        public Vector3 Axis
        {
            get => _axis;
            set => _axis = value;
        }

        public float Amplitude
        {
            get => _amplitude;
            set => _amplitude = value >= 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(nameof(Amplitude), value, "must be finite and not negative");
        }

        public float PeriodSeconds
        {
            get => _periodSeconds;
            set => _periodSeconds = value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(nameof(PeriodSeconds), value, "must be finite and positive");
        }

        public static float Offset(float time, float amplitude, float periodSeconds)
        {
            return periodSeconds > 0f ? amplitude * Mathf.Sin(2f * Mathf.PI * time / periodSeconds) : 0f;
        }

        private void OnEnable()
        {
            _origin = transform.localPosition;
            _time = 0f;
        }

        private void OnDisable()
        {
            transform.localPosition = _origin;
        }

        // 布は LateUpdate で骨を読むので、骨はその前の Update で動かす。
        private void Update()
        {
            _time += Time.deltaTime;
            var axis = _axis.sqrMagnitude > 0f ? _axis.normalized : Vector3.zero;
            transform.localPosition = _origin + (axis * Offset(_time, _amplitude, _periodSeconds));
        }
    }
}
