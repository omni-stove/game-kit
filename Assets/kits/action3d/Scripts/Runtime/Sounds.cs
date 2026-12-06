using System;
using GameKit.Runtime;
using UnityEngine;

namespace Action3D.Runtime
{
    // 音は仮の物を作れないので、空なら鳴らさない。
    [Serializable]
    public sealed class Sounds
    {
        [SerializeField]
        private AssetOverride<AudioClip> _jump;

        [SerializeField]
        private AssetOverride<AudioClip> _pound;

        [SerializeField]
        private AssetOverride<AudioClip> _coin;

        [SerializeField]
        private AssetOverride<AudioClip> _star;

        [SerializeField]
        private AssetOverride<AudioClip> _doorOpened;

        [SerializeField]
        private AssetOverride<AudioClip> _stomp;

        [SerializeField]
        private AssetOverride<AudioClip> _hurt;

        [SerializeField]
        private AssetOverride<AudioClip> _fell;

        [SerializeField]
        private AssetOverride<AudioClip> _won;

        [SerializeField]
        private AssetOverride<AudioClip> _lost;

        public Sounds()
        {
        }

        public Sounds(
            AudioClip jump = null,
            AudioClip pound = null,
            AudioClip coin = null,
            AudioClip star = null,
            AudioClip doorOpened = null,
            AudioClip stomp = null,
            AudioClip hurt = null,
            AudioClip fell = null,
            AudioClip won = null,
            AudioClip lost = null)
        {
            _jump = jump;
            _pound = pound;
            _coin = coin;
            _star = star;
            _doorOpened = doorOpened;
            _stomp = stomp;
            _hurt = hurt;
            _fell = fell;
            _won = won;
            _lost = lost;
        }

        // 地上のジャンプ・二段ジャンプ・壁ジャンプで鳴らす。
        public AssetOverride<AudioClip> Jump => _jump;

        public AssetOverride<AudioClip> Pound => _pound;

        public AssetOverride<AudioClip> Coin => _coin;

        public AssetOverride<AudioClip> Star => _star;

        public AssetOverride<AudioClip> DoorOpened => _doorOpened;

        public AssetOverride<AudioClip> Stomp => _stomp;

        public AssetOverride<AudioClip> Hurt => _hurt;

        public AssetOverride<AudioClip> Fell => _fell;

        public AssetOverride<AudioClip> Won => _won;

        public AssetOverride<AudioClip> Lost => _lost;
    }
}
