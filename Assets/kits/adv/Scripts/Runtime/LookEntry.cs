using System;
using GameKit.Runtime;
using UnityEngine;

namespace Adv.Runtime
{
    // 見た目を名前でなく Id (places.json・characters.json・evidence.json のキー) で引くのは、表示の名前や言語を変えても割り当てが外れないようにするため。
    // 立ち絵は人物と表情の組で引く。背景と証拠品は表情を空のまま使う。
    [Serializable]
    public sealed class LookEntry
    {
        [SerializeField]
        private string _id;

        [SerializeField, Tooltip("立ち絵の表情の Id。空なら、その人物で表情の合う絵が無いときに使う")]
        private string _expressionId;

        [SerializeField]
        private AssetOverride<Sprite> _sprite;

        public LookEntry()
        {
        }

        public LookEntry(string id, Sprite sprite, string expressionId = null)
        {
            _id = id;
            _sprite = sprite;
            _expressionId = expressionId;
        }

        public string Id => _id ?? string.Empty;

        public string ExpressionId => _expressionId ?? string.Empty;

        public AssetOverride<Sprite> Sprite => _sprite;
    }
}
