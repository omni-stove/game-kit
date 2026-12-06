using System;
using GameKit.Runtime;
using UnityEngine;

namespace Platformer.Runtime
{
    // 音は仮の物を作れないので、空なら鳴らさない。
    [Serializable]
    public sealed class Sounds
    {
        [SerializeField]
        private AssetOverride<AudioClip> _attack;

        [SerializeField]
        private AssetOverride<AudioClip> _playerHurt;

        [SerializeField]
        private AssetOverride<AudioClip> _enemyHit;

        [SerializeField]
        private AssetOverride<AudioClip> _enemyDown;

        [SerializeField]
        private AssetOverride<AudioClip> _enemyShot;

        [SerializeField]
        private AssetOverride<AudioClip> _abilityGained;

        [SerializeField]
        private AssetOverride<AudioClip> _saved;

        [SerializeField]
        private AssetOverride<AudioClip> _roomEntered;

        [SerializeField]
        private AssetOverride<AudioClip> _won;

        [SerializeField]
        private AssetOverride<AudioClip> _lost;

        public Sounds()
        {
        }

        public Sounds(
            AudioClip attack = null,
            AudioClip playerHurt = null,
            AudioClip enemyHit = null,
            AudioClip enemyDown = null,
            AudioClip enemyShot = null,
            AudioClip abilityGained = null,
            AudioClip saved = null,
            AudioClip roomEntered = null,
            AudioClip won = null,
            AudioClip lost = null)
        {
            _attack = attack;
            _playerHurt = playerHurt;
            _enemyHit = enemyHit;
            _enemyDown = enemyDown;
            _enemyShot = enemyShot;
            _abilityGained = abilityGained;
            _saved = saved;
            _roomEntered = roomEntered;
            _won = won;
            _lost = lost;
        }

        public AssetOverride<AudioClip> Attack => _attack;

        public AssetOverride<AudioClip> PlayerHurt => _playerHurt;

        public AssetOverride<AudioClip> EnemyHit => _enemyHit;

        public AssetOverride<AudioClip> EnemyDown => _enemyDown;

        public AssetOverride<AudioClip> EnemyShot => _enemyShot;

        public AssetOverride<AudioClip> AbilityGained => _abilityGained;

        public AssetOverride<AudioClip> Saved => _saved;

        public AssetOverride<AudioClip> RoomEntered => _roomEntered;

        public AssetOverride<AudioClip> Won => _won;

        public AssetOverride<AudioClip> Lost => _lost;
    }
}
