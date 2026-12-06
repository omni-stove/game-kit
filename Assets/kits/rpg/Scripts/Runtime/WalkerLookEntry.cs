using System;
using GameKit.Runtime;
using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    // 仲間 (members.json) と NPC (field.json) の歩く姿。向きごとに 1 枚の絵を受ける。
    [Serializable]
    public sealed class WalkerLookEntry
    {
        [SerializeField]
        private string _visualId;

        [SerializeField, Tooltip("下 (画面の手前) を向いた絵")]
        private AssetOverride<Sprite> _down;

        [SerializeField, Tooltip("上 (画面の奥) を向いた絵")]
        private AssetOverride<Sprite> _up;

        [SerializeField, Tooltip("左を向いた絵")]
        private AssetOverride<Sprite> _left;

        [SerializeField, Tooltip("右を向いた絵")]
        private AssetOverride<Sprite> _right;

        public WalkerLookEntry()
        {
        }

        public WalkerLookEntry(string visualId, Sprite down, Sprite up, Sprite left, Sprite right)
        {
            _visualId = visualId;
            _down = down;
            _up = up;
            _left = left;
            _right = right;
        }

        public string VisualId => _visualId ?? string.Empty;

        // 向きの絵が空なら null。
        public Sprite SpriteFacing(FieldDirection facing)
        {
            switch (facing)
            {
                case FieldDirection.Up:
                    return _up.Asset;
                case FieldDirection.Left:
                    return _left.Asset;
                case FieldDirection.Right:
                    return _right.Asset;
                default:
                    return _down.Asset;
            }
        }
    }
}
