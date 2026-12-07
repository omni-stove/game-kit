using System;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Samples.Arena.Runtime
{
    // 音は仮の物を作れないので、空なら鳴らさない。手元の機体 (1 機目) から見た音で、相手の機体の発射は鳴らさない。
    [Serializable]
    public sealed class Sounds
    {
        [SerializeField]
        private AssetOverride<AudioClip> _fire;

        [SerializeField]
        private AssetOverride<AudioClip> _hit;

        [SerializeField]
        private AssetOverride<AudioClip> _hurt;

        [SerializeField]
        private AssetOverride<AudioClip> _knockedDown;

        [SerializeField]
        private AssetOverride<AudioClip> _blocked;

        [SerializeField]
        private AssetOverride<AudioClip> _won;

        [SerializeField]
        private AssetOverride<AudioClip> _lost;

        [SerializeField]
        private AssetOverride<AudioClip> _draw;

        public Sounds()
        {
        }

        public Sounds(
            AudioClip fire = null,
            AudioClip hit = null,
            AudioClip hurt = null,
            AudioClip knockedDown = null,
            AudioClip blocked = null,
            AudioClip won = null,
            AudioClip lost = null,
            AudioClip draw = null)
        {
            _fire = fire;
            _hit = hit;
            _hurt = hurt;
            _knockedDown = knockedDown;
            _blocked = blocked;
            _won = won;
            _lost = lost;
            _draw = draw;
        }

        // 手元の機体が弾を出した。
        public AssetOverride<AudioClip> Fire => _fire;

        // 手元の機体の弾が相手に当たった。
        public AssetOverride<AudioClip> Hit => _hit;

        // 相手の弾が手元の機体に当たった。
        public AssetOverride<AudioClip> Hurt => _hurt;

        // どちらかの機体が転んだ。転んだ被弾では Hit と Hurt の代わりに鳴らす。
        public AssetOverride<AudioClip> KnockedDown => _knockedDown;

        // 弾が壁や障害物に当たって消えた。
        public AssetOverride<AudioClip> Blocked => _blocked;

        public AssetOverride<AudioClip> Won => _won;

        public AssetOverride<AudioClip> Lost => _lost;

        public AssetOverride<AudioClip> Draw => _draw;
    }
}
