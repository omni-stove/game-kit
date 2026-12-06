using System;
using GameKit.Runtime;
using UnityEngine;

namespace Platformer.Runtime
{
    // 見た目を敵・能力・部屋の Id でなく visualId (JSON のキー) で引くのは、Id や表示の名前を変えても見た目の割り当てが外れないようにするため。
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
