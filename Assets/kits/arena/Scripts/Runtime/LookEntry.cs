using System;
using GameKit.Runtime;
using UnityEngine;

namespace Arena.Runtime
{
    // 機体の見た目を表示の名前でなく robots.json の id で引くのは、表示の名前を変えても見た目の割り当てが外れないようにするため。
    [Serializable]
    public sealed class LookEntry
    {
        [SerializeField]
        private string _robotId;

        [SerializeField]
        private AssetOverride<GameObject> _prefab;

        public LookEntry()
        {
        }

        public LookEntry(string robotId, GameObject prefab)
        {
            _robotId = robotId;
            _prefab = prefab;
        }

        public string RobotId => _robotId ?? string.Empty;

        public AssetOverride<GameObject> Prefab => _prefab;
    }
}
