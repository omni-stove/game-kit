using System;
using UnityEngine;

namespace GameKit.Runtime
{
    // 素のプレハブも置けるようにしたのは、ParticleSystem のプレハブ 1 つのためにアセットを作らせないため。
    [Serializable]
    public struct EffectReference : IEquatable<EffectReference>
    {
        [SerializeField, Tooltip("出し方を決めるエフェクトのアセット。置いてあればプレハブより先に使う")]
        private EffectAsset _asset;

        [SerializeField, Tooltip("複製して出すプレハブ (ParticleSystem や TrailRenderer を含む)。アセットもこれも空ならキットの仮の形を使う")]
        private GameObject _prefab;

        public EffectReference(EffectAsset asset)
        {
            _asset = asset;
            _prefab = null;
        }

        public EffectReference(GameObject prefab)
        {
            _asset = null;
            _prefab = prefab;
        }

        public EffectReference(EffectAsset asset, GameObject prefab)
        {
            _asset = asset;
            _prefab = prefab;
        }

        // 破棄されたアセットや参照切れも空とみなすため、Unity の == null で比べて null にそろえる。
        public EffectAsset Asset => _asset != null ? _asset : null;

        public GameObject Prefab => _prefab != null ? _prefab : null;

        public bool IsSet => HasPlayableAsset || _prefab != null;

        private bool HasPlayableAsset => _asset != null && _asset.IsPlayable;

        public static implicit operator EffectReference(EffectAsset asset)
        {
            return new EffectReference(asset);
        }

        public static implicit operator EffectReference(GameObject prefab)
        {
            return new EffectReference(prefab);
        }

        public IEffectHandle Play(Vector3 worldPosition, Quaternion worldRotation, Func<GameObject> fallback)
        {
            return Play(worldPosition, worldRotation, null, fallback);
        }

        public IEffectHandle Play(Vector3 worldPosition, Quaternion worldRotation, Transform parent, Func<GameObject> fallback)
        {
            if (fallback == null)
            {
                throw new ArgumentNullException(nameof(fallback));
            }

            if (HasPlayableAsset)
            {
                return _asset.Play(worldPosition, worldRotation, parent) ?? FinishedEffectHandle.Instance;
            }

            if (_prefab != null)
            {
                return PrefabEffectAsset.Spawn(_prefab, worldPosition, worldRotation, parent, 0f);
            }

            // 仮の形は fallback が作った物をそのまま使い、複製しない。置き場所だけここでそろえる。
            var made = fallback();
            if (made == null)
            {
                return FinishedEffectHandle.Instance;
            }

            made.transform.SetPositionAndRotation(worldPosition, worldRotation);
            made.transform.SetParent(parent, true);
            return PrefabEffectPlayback.Attach(made, 0f);
        }

        public bool Equals(EffectReference other)
        {
            return ReferenceEquals(Asset, other.Asset) && ReferenceEquals(Prefab, other.Prefab);
        }

        public override bool Equals(object obj)
        {
            return obj is EffectReference other && Equals(other);
        }

        public override int GetHashCode()
        {
            var asset = Asset;
            var prefab = Prefab;
            return HashCode.Combine(asset == null ? 0 : asset.GetHashCode(), prefab == null ? 0 : prefab.GetHashCode());
        }
    }
}
