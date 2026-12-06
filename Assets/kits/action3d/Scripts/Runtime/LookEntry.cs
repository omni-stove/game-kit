using System;
using GameKit.Runtime;
using UnityEngine;

namespace Action3D.Runtime
{
    // 見た目を名前でなく visualId (enemies.json・stages.json のキー) で引くのは、表示の名前を変えても見た目の割り当てが外れないようにするため。
    [Serializable]
    public sealed class LookEntry
    {
        [SerializeField]
        private string _visualId;

        [SerializeField]
        private AssetOverride<GameObject> _prefab;

        public LookEntry()
        {
        }

        public LookEntry(string visualId, GameObject prefab)
        {
            _visualId = visualId;
            _prefab = prefab;
        }

        public string VisualId => _visualId ?? string.Empty;

        public AssetOverride<GameObject> Prefab => _prefab;
    }
}
