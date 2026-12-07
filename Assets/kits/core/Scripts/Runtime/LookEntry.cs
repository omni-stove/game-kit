using System;
using UnityEngine;
using UnityEngine.Serialization;
using Object = UnityEngine.Object;

namespace GameKit.Runtime
{
    // 見た目を表示の名前でなく Id (JSON の visualId などのキー) で引くのは、表示の名前を変えても見た目の割り当てが外れないようにするため。
    [Serializable]
    public sealed class LookEntry<T>
        where T : Object
    {
        // ジャンル kit ごとにあった LookEntry の欄の名前で、シーンや Prefab に保存した値を読み続けるため。
        [SerializeField, FormerlySerializedAs("_visualId"), FormerlySerializedAs("_robotId"), FormerlySerializedAs("_enemyId")]
        private string _id;

        [SerializeField, FormerlySerializedAs("_prefab"), FormerlySerializedAs("_sprite"), FormerlySerializedAs("_clip")]
        private AssetOverride<T> _asset;

        public LookEntry()
        {
        }

        public LookEntry(string id, T asset)
        {
            _id = id;
            _asset = asset;
        }

        public string Id => _id ?? string.Empty;

        public AssetOverride<T> Asset => _asset;
    }
}
