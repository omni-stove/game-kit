using System;
using GameKit.Runtime;
using UnityEngine;

namespace Tactics.Runtime
{
    // 音は仮の物を作れないので、空なら鳴らさない。
    [Serializable]
    public sealed class TacticsSounds
    {
        [SerializeField]
        private AssetOverride<AudioClip> _confirm;

        [SerializeField]
        private AssetOverride<AudioClip> _cancel;

        [SerializeField]
        private AssetOverride<AudioClip> _cursor;

        [SerializeField]
        private AssetOverride<AudioClip> _move;

        [SerializeField]
        private AssetOverride<AudioClip> _attack;

        [SerializeField]
        private AssetOverride<AudioClip> _hit;

        [SerializeField]
        private AssetOverride<AudioClip> _killed;

        [SerializeField]
        private AssetOverride<AudioClip> _turnStarted;

        [SerializeField]
        private AssetOverride<AudioClip> _won;

        [SerializeField]
        private AssetOverride<AudioClip> _lost;

        public TacticsSounds()
        {
        }

        public TacticsSounds(
            AudioClip confirm = null,
            AudioClip cancel = null,
            AudioClip cursor = null,
            AudioClip move = null,
            AudioClip attack = null,
            AudioClip hit = null,
            AudioClip killed = null,
            AudioClip turnStarted = null,
            AudioClip won = null,
            AudioClip lost = null)
        {
            _confirm = confirm;
            _cancel = cancel;
            _cursor = cursor;
            _move = move;
            _attack = attack;
            _hit = hit;
            _killed = killed;
            _turnStarted = turnStarted;
            _won = won;
            _lost = lost;
        }

        public AssetOverride<AudioClip> Confirm => _confirm;

        public AssetOverride<AudioClip> Cancel => _cancel;

        public AssetOverride<AudioClip> Cursor => _cursor;

        public AssetOverride<AudioClip> Move => _move;

        public AssetOverride<AudioClip> Attack => _attack;

        public AssetOverride<AudioClip> Hit => _hit;

        public AssetOverride<AudioClip> Killed => _killed;

        public AssetOverride<AudioClip> TurnStarted => _turnStarted;

        public AssetOverride<AudioClip> Won => _won;

        public AssetOverride<AudioClip> Lost => _lost;

        // 空の欄を鳴らそうとしても何もしない。呼ぶ側が欄ごとに確かめずに済むようにするため。
        public static bool Play(AudioSource source, AssetOverride<AudioClip> clip)
        {
            if (source == null || !clip.IsSet)
            {
                return false;
            }

            source.PlayOneShot(clip.Asset);
            return true;
        }
    }
}
