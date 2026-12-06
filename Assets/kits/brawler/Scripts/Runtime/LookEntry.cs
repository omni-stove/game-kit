using System;
using GameKit.Runtime;
using UnityEngine;

namespace Brawler.Runtime
{
    // 敵や拾う物の見た目を表示の名前でなく Id (enemies.json・stages.json のキー) で引くのは、表示の名前を変えても見た目の割り当てが外れないようにするため。
    [Serializable]
    public sealed class LookEntry
    {
        [SerializeField]
        private string _id;

        [SerializeField]
        private AssetOverride<GameObject> _prefab;

        public LookEntry()
        {
        }

        public LookEntry(string id, GameObject prefab)
        {
            _id = id;
            _prefab = prefab;
        }

        public string Id => _id ?? string.Empty;

        public AssetOverride<GameObject> Prefab => _prefab;
    }
}
