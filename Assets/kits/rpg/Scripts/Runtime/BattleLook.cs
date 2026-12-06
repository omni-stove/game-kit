using System;
using System.Collections.Generic;
using GameKit.Runtime;
using UnityEngine;

namespace Rpg.Runtime
{
    // 敵の絵は足元を原点にした Sprite で受け、空なら GameKit.Runtime の StandInShapes で仮の箱を作る。
    // 大きさと時間は Inspector で替えられるよう、ここに既定値ごと持つ。
    [Serializable]
    public sealed class BattleLook
    {
        public const float DefaultEnemyHeight = 2f;
        public const float DefaultEnemySpacing = 2.5f;
        public const float DefaultStageDistance = 8f;
        public const float DefaultStageDrop = 1f;
        public const float DefaultStepSeconds = 0.7f;
        public const float DefaultPopupSeconds = 0.9f;
        public const float DefaultLungeDistance = 0.6f;
        public const float DefaultShakeDistance = 0.15f;
        public const float DefaultFallSeconds = 0.5f;

        public static readonly Color DefaultStandInColor = new Color(0.45f, 0.7f, 0.35f);

        [SerializeField]
        private List<EnemyLookEntry> _enemies = new List<EnemyLookEntry>();

        [SerializeField, Tooltip("仮の形に使う材質。空なら今の描画の仕組みに合う物を作る")]
        private AssetOverride<Material> _material;

        [SerializeField, Tooltip("絵の無い敵の仮の箱の色")]
        private Color _standInColor = DefaultStandInColor;

        [SerializeField, Tooltip("敵の高さ (ワールドの単位)")]
        private float _enemyHeight = DefaultEnemyHeight;

        [SerializeField, Tooltip("並べた敵の中心どうしの間 (ワールドの単位)")]
        private float _enemySpacing = DefaultEnemySpacing;

        [SerializeField, Tooltip("カメラから敵の列までの距離 (ワールドの単位)")]
        private float _stageDistance = DefaultStageDistance;

        [SerializeField, Tooltip("敵の足元をカメラの高さからどれだけ下げるか (ワールドの単位)")]
        private float _stageDrop = DefaultStageDrop;

        [SerializeField, Tooltip("戦闘の出来事 1 つを見せる秒。決めるボタンで先へ送れる")]
        private float _stepSeconds = DefaultStepSeconds;

        [SerializeField, Tooltip("ダメージと回復の数を出しておく秒")]
        private float _popupSeconds = DefaultPopupSeconds;

        [SerializeField, Tooltip("敵が攻撃するときに前へ出る幅 (ワールドの単位)")]
        private float _lungeDistance = DefaultLungeDistance;

        [SerializeField, Tooltip("ダメージを受けた敵が横に揺れる幅 (ワールドの単位)")]
        private float _shakeDistance = DefaultShakeDistance;

        [SerializeField, Tooltip("倒れた敵が消えるまでの秒")]
        private float _fallSeconds = DefaultFallSeconds;

        public BattleLook()
        {
        }

        public BattleLook(
            IEnumerable<EnemyLookEntry> enemies = null,
            Material material = null,
            Color? standInColor = null,
            float enemyHeight = DefaultEnemyHeight,
            float enemySpacing = DefaultEnemySpacing,
            float stageDistance = DefaultStageDistance,
            float stageDrop = DefaultStageDrop,
            float stepSeconds = DefaultStepSeconds,
            float popupSeconds = DefaultPopupSeconds,
            float lungeDistance = DefaultLungeDistance,
            float shakeDistance = DefaultShakeDistance,
            float fallSeconds = DefaultFallSeconds)
        {
            _enemies = new List<EnemyLookEntry>(enemies ?? Array.Empty<EnemyLookEntry>());
            _material = material;
            _standInColor = standInColor ?? DefaultStandInColor;
            _enemyHeight = enemyHeight;
            _enemySpacing = enemySpacing;
            _stageDistance = stageDistance;
            _stageDrop = stageDrop;
            _stepSeconds = stepSeconds;
            _popupSeconds = popupSeconds;
            _lungeDistance = lungeDistance;
            _shakeDistance = shakeDistance;
            _fallSeconds = fallSeconds;
        }

        public IReadOnlyList<EnemyLookEntry> Enemies => _enemies;

        public AssetOverride<Material> Material => _material;

        public Color StandInColor => _standInColor;

        // Inspector で 0 や負の値、数でない値を入れても形が潰れたり裏返ったりしないよう、読むときに既定値か 0 へ戻す。
        public float EnemyHeight => Positive(_enemyHeight, DefaultEnemyHeight);

        public float EnemySpacing => NonNegative(_enemySpacing);

        public float StageDistance => Positive(_stageDistance, DefaultStageDistance);

        public float StageDrop => Finite(_stageDrop);

        public float StepSeconds => NonNegative(_stepSeconds);

        public float PopupSeconds => NonNegative(_popupSeconds);

        public float LungeDistance => NonNegative(_lungeDistance);

        public float ShakeDistance => NonNegative(_shakeDistance);

        public float FallSeconds => NonNegative(_fallSeconds);

        // 空なら仮の形を作る。
        public Sprite EnemySprite(string enemyId)
        {
            if (string.IsNullOrEmpty(enemyId) || _enemies == null)
            {
                return null;
            }

            foreach (var entry in _enemies)
            {
                if (entry != null && entry.Sprite.IsSet && string.Equals(entry.EnemyId, enemyId, StringComparison.Ordinal))
                {
                    return entry.Sprite.Asset;
                }
            }

            return null;
        }

        private static float Positive(float value, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value) || value <= 0f ? fallback : value;
        }

        private static float NonNegative(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) || value < 0f ? 0f : value;
        }

        private static float Finite(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;
        }
    }
}
