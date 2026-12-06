using System;
using GameKit.Runtime;
using UnityEngine;

namespace Rpg.Runtime
{
    // 見た目を表示の名前でなく visualId (field.json のキー) で引くのは、名前を変えても見た目の割り当てが外れないようにするため。
    [Serializable]
    public sealed class LookEntry
    {
        [SerializeField]
        private string _visualId;

        [SerializeField]
        private AssetOverride<Sprite> _sprite;

        public LookEntry()
        {
        }

        public LookEntry(string visualId, Sprite sprite)
        {
            _visualId = visualId;
            _sprite = sprite;
        }

        public string VisualId => _visualId ?? string.Empty;

        public AssetOverride<Sprite> Sprite => _sprite;
    }
}
