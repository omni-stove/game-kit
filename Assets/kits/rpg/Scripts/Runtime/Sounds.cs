using System;
using System.Collections.Generic;
using GameKit.Runtime;
using UnityEngine;

namespace Rpg.Runtime
{
    // 音は仮の物を作れないので、空なら鳴らさない。
    [Serializable]
    public sealed class Sounds
    {
        [SerializeField, Tooltip("1 マス歩いたときの足音")]
        private AssetOverride<AudioClip> _footstep;

        [SerializeField, Tooltip("壁や人に当たって進めなかったときの音")]
        private AssetOverride<AudioClip> _bump;

        [SerializeField, Tooltip("台詞を送ったときの音")]
        private AssetOverride<AudioClip> _advance;

        [SerializeField, Tooltip("宝箱を開けたときの音")]
        private AssetOverride<AudioClip> _chest;

        [SerializeField, Tooltip("敵に出会ったときの音")]
        private AssetOverride<AudioClip> _encounter;

        [SerializeField, Tooltip("マップごとの BGM (MapMusic) に visualId の無いマップで繰り返す BGM")]
        private AssetOverride<AudioClip> _music;

        [SerializeField]
        private List<MusicEntry> _mapMusic = new List<MusicEntry>();

        public Sounds()
        {
        }

        public Sounds(
            AudioClip footstep = null,
            AudioClip bump = null,
            AudioClip advance = null,
            AudioClip chest = null,
            AudioClip encounter = null,
            AudioClip music = null,
            IEnumerable<MusicEntry> mapMusic = null)
        {
            _footstep = footstep;
            _bump = bump;
            _advance = advance;
            _chest = chest;
            _encounter = encounter;
            _music = music;
            _mapMusic = new List<MusicEntry>(mapMusic ?? Array.Empty<MusicEntry>());
        }

        public AssetOverride<AudioClip> Footstep => _footstep;

        public AssetOverride<AudioClip> Bump => _bump;

        public AssetOverride<AudioClip> Advance => _advance;

        public AssetOverride<AudioClip> Chest => _chest;

        public AssetOverride<AudioClip> Encounter => _encounter;

        public AssetOverride<AudioClip> Music => _music;

        public IReadOnlyList<MusicEntry> MapMusic => _mapMusic;

        // visualId はマップの MapSpec.VisualId。
        public AssetOverride<AudioClip> MusicFor(string visualId)
        {
            if (!string.IsNullOrEmpty(visualId) && _mapMusic != null)
            {
                foreach (var entry in _mapMusic)
                {
                    if (entry != null && entry.Clip.IsSet && string.Equals(entry.VisualId, visualId, StringComparison.Ordinal))
                    {
                        return entry.Clip;
                    }
                }
            }

            return _music;
        }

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

        // 同じ曲を流している最中なら頭から鳴らし直さない。町から町へ移っても曲が切れないようにするため。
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
