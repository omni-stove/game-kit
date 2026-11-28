using System;
using GameKit.Runtime;
using UnityEngine;

namespace TopDown.Runtime
{
    // 音は仮の物を作れないので、空なら鳴らさない。
    [Serializable]
    public sealed class TopDownSounds
    {
        [SerializeField]
        private AssetOverride<AudioClip> _swing;

        [SerializeField]
        private AssetOverride<AudioClip> _dodge;

        [SerializeField]
        private AssetOverride<AudioClip> _enemyHit;

        [SerializeField]
        private AssetOverride<AudioClip> _enemyDown;

        [SerializeField]
        private AssetOverride<AudioClip> _enemyWindup;

        [SerializeField]
        private AssetOverride<AudioClip> _playerHurt;

        [SerializeField]
        private AssetOverride<AudioClip> _roomCleared;

        [SerializeField]
        private AssetOverride<AudioClip> _won;

        [SerializeField]
        private AssetOverride<AudioClip> _lost;

        public AssetOverride<AudioClip> Swing => _swing;

        public AssetOverride<AudioClip> Dodge => _dodge;

        public AssetOverride<AudioClip> EnemyHit => _enemyHit;

        public AssetOverride<AudioClip> EnemyDown => _enemyDown;

        public AssetOverride<AudioClip> EnemyWindup => _enemyWindup;

        public AssetOverride<AudioClip> PlayerHurt => _playerHurt;

        public AssetOverride<AudioClip> RoomCleared => _roomCleared;

        public AssetOverride<AudioClip> Won => _won;

        public AssetOverride<AudioClip> Lost => _lost;
    }
}
