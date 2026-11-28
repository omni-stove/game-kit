using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime
{
    // ゲームの中身 (シーンやゲーム全体の入口のアセット) に入れた物を先に使い、空のときだけ Resources の決まった場所から読む。
    // どちらにも無ければ null を返し、カタログを使う側が既定値や仮の形で続ける。
    public static class CatalogLoader
    {
        public static T Load<T>(Func<T> fromContent, string resourcePath)
            where T : Object
        {
            return Load(fromContent, resourcePath, Resources.Load<T>);
        }

        // Resources を読まずに確かめられるよう、読み方を差し替えられる形も出す。
        public static T Load<T>(Func<T> fromContent, string resourcePath, Func<string, T> fromResources)
            where T : Object
        {
            if (fromContent == null)
            {
                throw new ArgumentNullException(nameof(fromContent));
            }

            if (string.IsNullOrEmpty(resourcePath))
            {
                throw new ArgumentException("resource path must not be empty", nameof(resourcePath));
            }

            if (fromResources == null)
            {
                throw new ArgumentNullException(nameof(fromResources));
            }

            // 破棄されたアセットも空とみなすため、?? ではなく Unity の != null で比べる。
            var picked = fromContent();
            if (picked != null)
            {
                return picked;
            }

            var loaded = fromResources(resourcePath);
            return loaded != null ? loaded : null;
        }
    }
}
