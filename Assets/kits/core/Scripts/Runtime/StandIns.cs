using System;
using UnityEngine;

namespace GameKit.Runtime
{
    // 画面の差し替えの欄 (プレハブ) が空のときに、キットの仮の画面を parent の子に作る。
    public static class StandIns
    {
        public static TStandIn Create<TStandIn>(Transform parent, string name)
            where TStandIn : Component
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("the stand-in name must not be empty", nameof(name));
            }

            var standIn = new GameObject(name);
            standIn.transform.SetParent(parent, false);
            return standIn.AddComponent<TStandIn>();
        }

        // 欄の型 (TView) と仮の画面の型 (TStandIn) を分けるのは、欄にはゲームが作った別の TView も入るため。
        public static TView CreateOrPrefab<TView, TStandIn>(AssetOverride<TView> prefab, Transform parent, string name)
            where TView : Component
            where TStandIn : TView
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("the stand-in name must not be empty", nameof(name));
            }

            return prefab.Instantiate(parent, () => Create<TStandIn>(parent, name));
        }

        public static T CreateOrPrefab<T>(AssetOverride<T> prefab, Transform parent, string name)
            where T : Component
        {
            return CreateOrPrefab<T, T>(prefab, parent, name);
        }
    }
}
