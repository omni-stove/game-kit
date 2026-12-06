using System;
using GameKit.Runtime;
using UnityEngine;

namespace Rts.Runtime
{
    // 見た目を Id や名前でなく visualId (terrain・units・buildings・resources の JSON のキー) で引くのは、
    // 種類の Id や表示の名前を変えても見た目の割り当てが外れず、別の種類どうしで 1 つの見た目を分け合えるようにするため。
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
