using System;
using GameKit.Runtime;
using UnityEngine;

namespace Shmup.Runtime
{
    // 音は仮の物を作れないので、空なら鳴らさない。
    [Serializable]
    public sealed class Sounds
    {
        [SerializeField]
        private AssetOverride<AudioClip> _playerHit;

        [SerializeField]
        private AssetOverride<AudioClip> _bomb;

        [SerializeField]
        private AssetOverride<AudioClip> _enemyDown;

        [SerializeField]
        private AssetOverride<AudioClip> _bossAppeared;

        [SerializeField]
        private AssetOverride<AudioClip> _phaseChanged;

        [SerializeField]
        private AssetOverride<AudioClip> _won;

        [SerializeField]
        private AssetOverride<AudioClip> _lost;

        public Sounds()
        {
        }

        public Sounds(
            AudioClip playerHit = null,
            AudioClip bomb = null,
            AudioClip enemyDown = null,
            AudioClip bossAppeared = null,
            AudioClip phaseChanged = null,
            AudioClip won = null,
            AudioClip lost = null)
        {
            _playerHit = playerHit;
            _bomb = bomb;
            _enemyDown = enemyDown;
            _bossAppeared = bossAppeared;
            _phaseChanged = phaseChanged;
            _won = won;
            _lost = lost;
        }

        public AssetOverride<AudioClip> PlayerHit => _playerHit;

        public AssetOverride<AudioClip> Bomb => _bomb;

        public AssetOverride<AudioClip> EnemyDown => _enemyDown;

        public AssetOverride<AudioClip> BossAppeared => _bossAppeared;

        public AssetOverride<AudioClip> PhaseChanged => _phaseChanged;

        public AssetOverride<AudioClip> Won => _won;

        public AssetOverride<AudioClip> Lost => _lost;
    }
}
