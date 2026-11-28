using System;
using GameKit.Runtime;
using UnityEngine;

namespace TopDown.Runtime
{
    // 敵の見た目を種類の名前でなく visualId (enemies.json のキー) で引くのは、表示の名前を変えても見た目の割り当てが外れないようにするため。
    [Serializable]
    public sealed class TopDownLookEntry
    {
        [SerializeField]
        private string _visualId;

        [SerializeField]
        private AssetOverride<GameObject> _prefab;

        public TopDownLookEntry()
        {
        }

        public TopDownLookEntry(string visualId, GameObject prefab)
        {
            _visualId = visualId;
            _prefab = prefab;
        }

        public string VisualId => _visualId ?? string.Empty;

        public AssetOverride<GameObject> Prefab => _prefab;
    }
}
