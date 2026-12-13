using GameKit.Runtime;
using UnityEngine;
// この kit の名前空間 GameKit.Effekseer の中では Effekseer が自分を指してしまうので、Effekseer for Unity の名前空間は別名で呼ぶ。
using Efk = global::Effekseer;

namespace GameKit.Effekseer
{
    [CreateAssetMenu(fileName = "EffekseerEffect", menuName = "GameKit/Effekseer Effect")]
    public sealed class EffekseerEffectAsset : EffectAsset
    {
        public const float DefaultSpeed = 1f;
        public const float DefaultScale = 1f;

        public static readonly Color DefaultColor = Color.white;

        [SerializeField, Tooltip("出す Effekseer のエフェクト (.efkefc を取り込んだもの)。空なら欄の fallback を使う")]
        private Efk.EffekseerEffectAsset _effect;

        [SerializeField, Min(0f), Tooltip("再生の速さの倍率。1 で作ったときの速さ")]
        private float _speed = DefaultSpeed;

        [SerializeField, Min(0f), Tooltip("大きさの倍率。親の拡大率にさらに掛ける")]
        private float _scale = DefaultScale;

        [SerializeField, Tooltip("エフェクト全体に掛ける色。白でそのまま")]
        private Color _color = DefaultColor;

        [SerializeField, Min(0f), Tooltip("出してから消すまでの秒数の上限。0 ならエフェクトが自分で終わるまで残す (ループするエフェクトは止めるまで残る)")]
        private float _maxLifetime;

        public Efk.EffekseerEffectAsset Effect
        {
            get => _effect != null ? _effect : null;
            set => _effect = value;
        }

        public float Speed
        {
            get => _speed;
            set => _speed = Mathf.Max(0f, value);
        }

        public float Scale
        {
            get => _scale;
            set => _scale = Mathf.Max(0f, value);
        }

        public Color Color
        {
            get => _color;
            set => _color = value;
        }

        public float MaxLifetime
        {
            get => _maxLifetime;
            set => _maxLifetime = Mathf.Max(0f, value);
        }

        public override bool IsPlayable => _effect != null;

        public override IEffectHandle Play(Vector3 worldPosition, Quaternion worldRotation, Transform parent)
        {
            if (_effect == null)
            {
                return FinishedEffectHandle.Instance;
            }

            return EffekseerEffectPlayback.Spawn(_effect, worldPosition, worldRotation, parent, new EffekseerEffectPlayback.Settings(_speed, _scale, _color, _maxLifetime));
        }

        private void OnValidate()
        {
            _speed = Mathf.Max(0f, _speed);
            _scale = Mathf.Max(0f, _scale);
            _maxLifetime = Mathf.Max(0f, _maxLifetime);
        }
    }
}
