using System;
using UnityEngine;

namespace GameKit.Cloth
{
    public sealed class ClothStatsLog : MonoBehaviour
    {
        public const float DefaultIntervalSeconds = 1f;

        [SerializeField, Min(0.1f), Tooltip("Console に布の計算方式と粒子数を出す間隔 (秒)")]
        private float _intervalSeconds = DefaultIntervalSeconds;

        private float _elapsed;

        public float IntervalSeconds
        {
            get => _intervalSeconds;
            set => _intervalSeconds = value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(nameof(IntervalSeconds), value, "must be finite and positive");
        }

        public static string Describe(ClothDeformer deformer)
        {
            if (deformer == null)
            {
                throw new ArgumentNullException(nameof(deformer));
            }

            return deformer.IsSimulating
                ? $"{ClothDeformer.LogTag} '{deformer.name}' runs on {deformer.ActiveSolverKind} with {deformer.ParticleCount} particles"
                : $"{ClothDeformer.LogTag} '{deformer.name}' is not simulating";
        }

        public int LogNow()
        {
            var deformers = FindObjectsByType<ClothDeformer>(FindObjectsInactive.Exclude);
            foreach (var deformer in deformers)
            {
                Debug.Log(Describe(deformer), deformer);
            }

            return deformers.Length;
        }

        // 一時停止で timeScale が 0 になっても、計算方式が変わったかを見られるよう、実時間で数える。
        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed < _intervalSeconds)
            {
                return;
            }

            _elapsed = 0f;
            LogNow();
        }
    }
}
