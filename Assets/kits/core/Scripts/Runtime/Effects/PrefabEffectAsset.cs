using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime
{
    [CreateAssetMenu(fileName = "PrefabEffect", menuName = "GameKit/Prefab Effect")]
    public sealed class PrefabEffectAsset : EffectAsset
    {
        [SerializeField, Tooltip("複製して出すプレハブ (ParticleSystem や TrailRenderer を含む)。空なら欄の fallback を使う")]
        private GameObject _prefab;

        [SerializeField, Min(0f), Tooltip("出してから消すまでの秒数の上限。0 なら粒が消えるか、止めて線が消えるまで残す")]
        private float _maxLifetime;

        public GameObject Prefab
        {
            get => _prefab != null ? _prefab : null;
            set => _prefab = value;
        }

        public float MaxLifetime
        {
            get => _maxLifetime;
            set => _maxLifetime = Mathf.Max(0f, value);
        }

        public override bool IsPlayable => _prefab != null;

        public override IEffectHandle Play(Vector3 worldPosition, Quaternion worldRotation, Transform parent)
        {
            if (_prefab == null)
            {
                return FinishedEffectHandle.Instance;
            }

            return Spawn(_prefab, worldPosition, worldRotation, parent, _maxLifetime);
        }

        public static PrefabEffectPlayback Spawn(GameObject prefab, Vector3 worldPosition, Quaternion worldRotation, Transform parent, float maxLifetime)
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            var instance = Object.Instantiate(prefab, worldPosition, worldRotation, parent);
            return PrefabEffectPlayback.Attach(instance, maxLifetime);
        }

        private void OnValidate()
        {
            _maxLifetime = Mathf.Max(0f, _maxLifetime);
        }
    }
}
