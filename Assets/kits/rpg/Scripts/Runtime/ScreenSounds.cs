using System;
using GameKit.Runtime;
using UnityEngine;

namespace Rpg.Runtime
{
    // 音は仮の物を作れないので、空なら鳴らさない。
    [Serializable]
    public sealed class ScreenSounds
    {
        [SerializeField, Tooltip("一覧のカーソルを動かしたときの音")]
        private AssetOverride<AudioClip> _cursor;

        [SerializeField, Tooltip("項目に決めたときの音")]
        private AssetOverride<AudioClip> _confirm;

        [SerializeField, Tooltip("1 つ前の一覧へ戻ったときの音")]
        private AssetOverride<AudioClip> _cancel;

        [SerializeField, Tooltip("選べない項目に決めようとしたときや、店・宿・装備・道具が断られたときの音")]
        private AssetOverride<AudioClip> _refuse;

        [SerializeField, Tooltip("戦闘で攻撃・スキル・道具を使ったときの音")]
        private AssetOverride<AudioClip> _attack;

        [SerializeField, Tooltip("戦闘でダメージを受けたときの音")]
        private AssetOverride<AudioClip> _hit;

        [SerializeField, Tooltip("戦闘で回復したときの音")]
        private AssetOverride<AudioClip> _heal;

        [SerializeField, Tooltip("戦闘で倒れたときの音")]
        private AssetOverride<AudioClip> _defeat;

        [SerializeField, Tooltip("戦闘に勝ったときの音")]
        private AssetOverride<AudioClip> _victory;

        [SerializeField, Tooltip("レベルが上がったときの音")]
        private AssetOverride<AudioClip> _levelUp;

        [SerializeField, Tooltip("装備を付け替えたとき・道具を使ったとき・店で売り買いしたとき・宿に泊まったときの音")]
        private AssetOverride<AudioClip> _done;

        [SerializeField, Tooltip("戦闘の間ずっと繰り返す BGM")]
        private AssetOverride<AudioClip> _battleMusic;

        public ScreenSounds()
        {
        }

        public ScreenSounds(
            AudioClip cursor = null,
            AudioClip confirm = null,
            AudioClip cancel = null,
            AudioClip refuse = null,
            AudioClip attack = null,
            AudioClip hit = null,
            AudioClip heal = null,
            AudioClip defeat = null,
            AudioClip victory = null,
            AudioClip levelUp = null,
            AudioClip done = null,
            AudioClip battleMusic = null)
        {
            _cursor = cursor;
            _confirm = confirm;
            _cancel = cancel;
            _refuse = refuse;
            _attack = attack;
            _hit = hit;
            _heal = heal;
            _defeat = defeat;
            _victory = victory;
            _levelUp = levelUp;
            _done = done;
            _battleMusic = battleMusic;
        }

        public AssetOverride<AudioClip> Cursor => _cursor;

        public AssetOverride<AudioClip> Confirm => _confirm;

        public AssetOverride<AudioClip> Cancel => _cancel;

        public AssetOverride<AudioClip> Refuse => _refuse;

        public AssetOverride<AudioClip> Attack => _attack;

        public AssetOverride<AudioClip> Hit => _hit;

        public AssetOverride<AudioClip> Heal => _heal;

        public AssetOverride<AudioClip> Defeat => _defeat;

        public AssetOverride<AudioClip> Victory => _victory;

        public AssetOverride<AudioClip> LevelUp => _levelUp;

        public AssetOverride<AudioClip> Done => _done;

        public AssetOverride<AudioClip> BattleMusic => _battleMusic;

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

        // 同じ曲を流している最中なら頭から鳴らし直さない。
        public static bool Loop(AudioSource source, AssetOverride<AudioClip> clip)
        {
            if (source == null)
            {
                return false;
            }

            if (!clip.IsSet)
            {
                source.Stop();
                source.clip = null;
                return false;
            }

            if (source.clip == clip.Asset && source.isPlaying)
            {
                return true;
            }

            source.clip = clip.Asset;
            source.loop = true;
            source.Play();
            return true;
        }

        public static AudioSource NewSource(GameObject owner)
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
