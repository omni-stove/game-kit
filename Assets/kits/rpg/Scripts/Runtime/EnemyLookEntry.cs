using System;
using GameKit.Runtime;
using UnityEngine;

namespace Rpg.Runtime
{
    // 見た目を名前でなく enemies.json の敵の Id で引くのは、表示の名前や言語を変えても割り当てが外れないようにするため。
    [Serializable]
    public sealed class EnemyLookEntry
    {
        [SerializeField]
        private string _enemyId;

        [SerializeField, Tooltip("足元を原点にした敵の絵")]
        private AssetOverride<Sprite> _sprite;

        public EnemyLookEntry()
        {
        }

        public EnemyLookEntry(string enemyId, Sprite sprite)
        {
            _enemyId = enemyId;
            _sprite = sprite;
        }

        public string EnemyId => _enemyId ?? string.Empty;

        public AssetOverride<Sprite> Sprite => _sprite;
    }
}
