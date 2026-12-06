using System;
using GameKit.Runtime;
using UnityEngine;

namespace RailShooter.Runtime
{
    // 音は仮の物を作れないので、空なら鳴らさない。
    [Serializable]
    public sealed class Sounds
    {
        [SerializeField]
        private AssetOverride<AudioClip> _shot;

        [SerializeField]
        private AssetOverride<AudioClip> _homingShot;

        [SerializeField]
        private AssetOverride<AudioClip> _marked;

        [SerializeField]
        private AssetOverride<AudioClip> _enemyDown;

        [SerializeField]
        private AssetOverride<AudioClip> _enemyShot;

        [SerializeField]
        private AssetOverride<AudioClip> _deflected;

        [SerializeField]
        private AssetOverride<AudioClip> _playerHit;

        [SerializeField]
        private AssetOverride<AudioClip> _chain;

        [SerializeField]
        private AssetOverride<AudioClip> _ring;

        [SerializeField]
        private AssetOverride<AudioClip> _bossAppeared;

        [SerializeField]
        private AssetOverride<AudioClip> _bossPartDown;

        [SerializeField]
        private AssetOverride<AudioClip> _won;

        [SerializeField]
        private AssetOverride<AudioClip> _lost;

        public Sounds()
        {
        }

        public Sounds(
            AudioClip shot = null,
            AudioClip homingShot = null,
            AudioClip marked = null,
            AudioClip enemyDown = null,
            AudioClip enemyShot = null,
            AudioClip deflected = null,
            AudioClip playerHit = null,
            AudioClip chain = null,
            AudioClip ring = null,
            AudioClip bossAppeared = null,
            AudioClip bossPartDown = null,
            AudioClip won = null,
            AudioClip lost = null)
        {
            _shot = shot;
            _homingShot = homingShot;
            _marked = marked;
            _enemyDown = enemyDown;
            _enemyShot = enemyShot;
            _deflected = deflected;
            _playerHit = playerHit;
            _chain = chain;
            _ring = ring;
            _bossAppeared = bossAppeared;
            _bossPartDown = bossPartDown;
            _won = won;
            _lost = lost;
        }

        public AssetOverride<AudioClip> Shot => _shot;

        public AssetOverride<AudioClip> HomingShot => _homingShot;

        public AssetOverride<AudioClip> Marked => _marked;

        public AssetOverride<AudioClip> EnemyDown => _enemyDown;

        public AssetOverride<AudioClip> EnemyShot => _enemyShot;

        public AssetOverride<AudioClip> Deflected => _deflected;

        public AssetOverride<AudioClip> PlayerHit => _playerHit;

        public AssetOverride<AudioClip> Chain => _chain;

        public AssetOverride<AudioClip> Ring => _ring;

        public AssetOverride<AudioClip> BossAppeared => _bossAppeared;

        public AssetOverride<AudioClip> BossPartDown => _bossPartDown;

        public AssetOverride<AudioClip> Won => _won;

        public AssetOverride<AudioClip> Lost => _lost;
    }
}
