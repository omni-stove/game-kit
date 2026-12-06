using System;
using GameKit.Runtime;
using UnityEngine;

namespace Adv.Runtime
{
    // 音は仮の物を作れないので、空なら鳴らさない。
    [Serializable]
    public sealed class Sounds
    {
        [SerializeField, Tooltip("台詞を送ったときの音")]
        private AssetOverride<AudioClip> _advance;

        [SerializeField, Tooltip("選択肢やバックログのカーソルを動かしたときの音")]
        private AssetOverride<AudioClip> _cursor;

        [SerializeField, Tooltip("選択肢を選んだときの音")]
        private AssetOverride<AudioClip> _choose;

        [SerializeField, Tooltip("証拠品を手に入れたときの音")]
        private AssetOverride<AudioClip> _evidence;

        [SerializeField, Tooltip("遊んでいる間ずっと繰り返す BGM")]
        private AssetOverride<AudioClip> _music;

        [SerializeField, Tooltip("対決で正しい証拠品を突き付けたか、推理を当てたときの音")]
        private AssetOverride<AudioClip> _correct;

        [SerializeField, Tooltip("対決で間違えてゲージが減ったときの音")]
        private AssetOverride<AudioClip> _wrong;

        public Sounds()
        {
        }

        public Sounds(
            AudioClip advance = null,
            AudioClip cursor = null,
            AudioClip choose = null,
            AudioClip evidence = null,
            AudioClip music = null,
            AudioClip correct = null,
            AudioClip wrong = null)
        {
            _advance = advance;
            _cursor = cursor;
            _choose = choose;
            _evidence = evidence;
            _music = music;
            _correct = correct;
            _wrong = wrong;
        }

        public AssetOverride<AudioClip> Advance => _advance;

        public AssetOverride<AudioClip> Cursor => _cursor;

        public AssetOverride<AudioClip> Choose => _choose;

        public AssetOverride<AudioClip> Evidence => _evidence;

        public AssetOverride<AudioClip> Music => _music;

        public AssetOverride<AudioClip> Correct => _correct;

        public AssetOverride<AudioClip> Wrong => _wrong;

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
    }
}
