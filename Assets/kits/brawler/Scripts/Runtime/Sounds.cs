using System;
using GameKit.Runtime;
using UnityEngine;

namespace Brawler.Runtime
{
    // 音は仮の物を作れないので、空なら鳴らさない。
    [Serializable]
    public sealed class Sounds
    {
        [SerializeField, Tooltip("自機が敵に当てたときに鳴らす")]
        private AssetOverride<AudioClip> _hit;

        [SerializeField, Tooltip("敵が自機に当てたときに鳴らす")]
        private AssetOverride<AudioClip> _playerHurt;

        [SerializeField]
        private AssetOverride<AudioClip> _grab;

        [SerializeField]
        private AssetOverride<AudioClip> _special;

        [SerializeField]
        private AssetOverride<AudioClip> _knockDown;

        [SerializeField]
        private AssetOverride<AudioClip> _defeated;

        [SerializeField]
        private AssetOverride<AudioClip> _propBroken;

        [SerializeField]
        private AssetOverride<AudioClip> _pickedUp;

        [SerializeField]
        private AssetOverride<AudioClip> _sectionLocked;

        [SerializeField]
        private AssetOverride<AudioClip> _sectionCleared;

        [SerializeField]
        private AssetOverride<AudioClip> _lifeLost;

        [SerializeField]
        private AssetOverride<AudioClip> _won;

        [SerializeField]
        private AssetOverride<AudioClip> _lost;

        public Sounds()
        {
        }

        public Sounds(
            AudioClip hit = null,
            AudioClip playerHurt = null,
            AudioClip grab = null,
            AudioClip special = null,
            AudioClip knockDown = null,
            AudioClip defeated = null,
            AudioClip propBroken = null,
            AudioClip pickedUp = null,
            AudioClip sectionLocked = null,
            AudioClip sectionCleared = null,
            AudioClip lifeLost = null,
            AudioClip won = null,
            AudioClip lost = null)
        {
            _hit = hit;
            _playerHurt = playerHurt;
            _grab = grab;
            _special = special;
            _knockDown = knockDown;
            _defeated = defeated;
            _propBroken = propBroken;
            _pickedUp = pickedUp;
            _sectionLocked = sectionLocked;
            _sectionCleared = sectionCleared;
            _lifeLost = lifeLost;
            _won = won;
            _lost = lost;
        }

        public AssetOverride<AudioClip> Hit => _hit;

        public AssetOverride<AudioClip> PlayerHurt => _playerHurt;

        public AssetOverride<AudioClip> Grab => _grab;

        public AssetOverride<AudioClip> Special => _special;

        public AssetOverride<AudioClip> KnockDown => _knockDown;

        public AssetOverride<AudioClip> Defeated => _defeated;

        public AssetOverride<AudioClip> PropBroken => _propBroken;

        public AssetOverride<AudioClip> PickedUp => _pickedUp;

        public AssetOverride<AudioClip> SectionLocked => _sectionLocked;

        public AssetOverride<AudioClip> SectionCleared => _sectionCleared;

        public AssetOverride<AudioClip> LifeLost => _lifeLost;

        public AssetOverride<AudioClip> Won => _won;

        public AssetOverride<AudioClip> Lost => _lost;

        public bool AnySet => _hit.IsSet || _playerHurt.IsSet || _grab.IsSet || _special.IsSet || _knockDown.IsSet || _defeated.IsSet
            || _propBroken.IsSet || _pickedUp.IsSet || _sectionLocked.IsSet || _sectionCleared.IsSet || _lifeLost.IsSet || _won.IsSet || _lost.IsSet;
    }
}
