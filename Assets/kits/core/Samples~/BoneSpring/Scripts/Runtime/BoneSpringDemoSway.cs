using System;
using UnityEngine;

namespace GameKit.Samples.BoneSpringDemo
{
    // 揺れが体の動きに遅れることと、止まったあとに元の向きへ戻ることの両方を見せるため、一往復ごとに止まる。
    public sealed class BoneSpringDemoSway : MonoBehaviour
    {
        public const float DefaultAmplitude = 0.8f;
        public const float DefaultMoveSeconds = 1.6f;
        public const float DefaultHoldSeconds = 1.5f;

        [SerializeField, Tooltip("動く向き (ローカル)")]
        private Vector3 _axis = Vector3.right;

        [SerializeField, Min(0f), Tooltip("片側へ動く距離 (m)")]
        private float _amplitude = DefaultAmplitude;

        [SerializeField, Min(0.01f), Tooltip("一往復にかける秒数")]
        private float _moveSeconds = DefaultMoveSeconds;

        [SerializeField, Min(0f), Tooltip("一往復のあとに止まる秒数")]
        private float _holdSeconds = DefaultHoldSeconds;

        private Vector3 _origin;
        private float _time;

        public float Amplitude
        {
            get => _amplitude;
            set => _amplitude = value >= 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(nameof(Amplitude), value, "must be finite and not negative");
        }

        public float MoveSeconds
        {
            get => _moveSeconds;
            set => _moveSeconds = value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(nameof(MoveSeconds), value, "must be finite and positive");
        }

        public float HoldSeconds
        {
            get => _holdSeconds;
            set => _holdSeconds = value >= 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(nameof(HoldSeconds), value, "must be finite and not negative");
        }

        public static float Offset(float time, float amplitude, float moveSeconds, float holdSeconds)
        {
            if (!(moveSeconds > 0f))
            {
                return 0f;
            }

            var t = Mathf.Repeat(time, moveSeconds + Mathf.Max(0f, holdSeconds));
            return t >= moveSeconds ? 0f : amplitude * Mathf.Sin(2f * Mathf.PI * t / moveSeconds);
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

        private void Update()
        {
            _time += Time.deltaTime;
            var axis = _axis.sqrMagnitude > 0f ? _axis.normalized : Vector3.zero;
            transform.localPosition = _origin + (axis * Offset(_time, _amplitude, _moveSeconds, _holdSeconds));
        }
    }
}
