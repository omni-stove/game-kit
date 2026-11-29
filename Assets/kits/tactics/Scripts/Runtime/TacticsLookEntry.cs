using System;
using GameKit.Runtime;
using UnityEngine;

namespace Tactics.Runtime
{
    // 地形とユニットの見た目を Id や名前でなく visualId (terrain.json・units.json のキー) で引くのは、
    // 種類の Id や表示の名前を変えても見た目の割り当てが外れず、別の種類どうしで 1 つの見た目を分け合えるようにするため。
    [Serializable]
    public sealed class TacticsLookEntry
    {
        [SerializeField]
        private string _visualId;

        [SerializeField]
        private AssetOverride<GameObject> _prefab;

        public TacticsLookEntry()
        {
        }

        public TacticsLookEntry(string visualId, GameObject prefab)
        {
            _visualId = visualId;
            _prefab = prefab;
        }

        public string VisualId => _visualId ?? string.Empty;

        public AssetOverride<GameObject> Prefab => _prefab;
    }
}
