using System;
using GameKit.Runtime;
using UnityEngine;

namespace Rpg.Runtime
{
    [Serializable]
    public sealed class ChestLookEntry
    {
        [SerializeField]
        private string _visualId;

        [SerializeField]
        private AssetOverride<Sprite> _closed;

        [SerializeField, Tooltip("開けた後の絵。空なら閉じた絵を使う")]
        private AssetOverride<Sprite> _opened;

        public ChestLookEntry()
        {
        }

        public ChestLookEntry(string visualId, Sprite closed, Sprite opened)
        {
            _visualId = visualId;
            _closed = closed;
            _opened = opened;
        }

        public string VisualId => _visualId ?? string.Empty;

        public AssetOverride<Sprite> Closed => _closed;

        public AssetOverride<Sprite> Opened => _opened;
    }
}
