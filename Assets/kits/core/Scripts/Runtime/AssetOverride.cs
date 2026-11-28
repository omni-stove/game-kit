using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime
{
    // 既存のアセットは欄に素の参照 (GameObject・AudioClip など) を保存しているので、欄の型をこれに替えると参照が外れる。
    // そのため欄は素の参照のまま残し、使う所でこれに包む。新しく作る欄なら、これを直に [SerializeField] にしてもよい。
    [Serializable]
    public struct AssetOverride<T> : IEquatable<AssetOverride<T>>
        where T : Object
    {
        [SerializeField, Tooltip("差し替える見た目や音。空ならキットの仮の物を使う")]
        private T _asset;

        public AssetOverride(T asset)
        {
            _asset = asset;
        }

        // 破棄されたアセットや参照切れも空とみなすため、Unity の == null で比べて null にそろえる。
        public T Asset => _asset != null ? _asset : null;

        public bool IsSet => _asset != null;

        public static implicit operator AssetOverride<T>(T asset)
        {
            return new AssetOverride<T>(asset);
        }

        public T Resolve(Func<T> fallback)
        {
            if (fallback == null)
            {
                throw new ArgumentNullException(nameof(fallback));
            }

            return _asset != null ? _asset : fallback();
        }

        // プレハブは複製して使い、仮の形は fallback が作ったものをそのまま使うので、Resolve の後に Instantiate するのでは足りない。
        public T Instantiate(Func<T> fallback)
        {
            if (fallback == null)
            {
                throw new ArgumentNullException(nameof(fallback));
            }

            return _asset != null ? Object.Instantiate(_asset) : fallback();
        }

        public T Instantiate(Transform parent, Func<T> fallback)
        {
            if (fallback == null)
            {
                throw new ArgumentNullException(nameof(fallback));
            }

            return _asset != null ? Object.Instantiate(_asset, parent, false) : fallback();
        }

        public bool Equals(AssetOverride<T> other)
        {
            return ReferenceEquals(Asset, other.Asset);
        }

        public override bool Equals(object obj)
        {
            return obj is AssetOverride<T> other && Equals(other);
        }

        public override int GetHashCode()
        {
            var asset = Asset;
            return asset == null ? 0 : asset.GetHashCode();
        }
    }
}
