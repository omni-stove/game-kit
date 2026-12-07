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

        [SerializeField, Tooltip("イベントの選択肢で指す物を動かしたときの音")]
        private AssetOverride<AudioClip> _cursor;

        [SerializeField, Tooltip("イベントの選択肢を選んだときの音")]
        private AssetOverride<AudioClip> _choose;

        [SerializeField, Tooltip("宝箱を開けたときの音")]
        private AssetOverride<AudioClip> _chest;

        [SerializeField, Tooltip("敵に出会ったときの音")]
        private AssetOverride<AudioClip> _encounter;

        [SerializeField, Tooltip("マップごとの BGM (MapMusic) に visualId の無いマップで繰り返す BGM")]
        private AssetOverride<AudioClip> _music;

        // マップの Id でなく visualId (maps.json のキー) で引くのは、町どうしのように同じ曲を流すマップへ 1 つの欄で当てられるようにするため。
        [SerializeField]
        private List<LookEntry<AudioClip>> _mapMusic = new List<LookEntry<AudioClip>>();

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
            IEnumerable<LookEntry<AudioClip>> mapMusic = null,
            AudioClip cursor = null,
            AudioClip choose = null)
        {
            _footstep = footstep;
            _bump = bump;
            _advance = advance;
            _cursor = cursor;
            _choose = choose;
            _chest = chest;
            _encounter = encounter;
            _music = music;
            _mapMusic = new List<LookEntry<AudioClip>>(mapMusic ?? Array.Empty<LookEntry<AudioClip>>());
        }

        public AssetOverride<AudioClip> Footstep => _footstep;

        public AssetOverride<AudioClip> Bump => _bump;

        public AssetOverride<AudioClip> Advance => _advance;

        public AssetOverride<AudioClip> Cursor => _cursor;

        public AssetOverride<AudioClip> Choose => _choose;

        public AssetOverride<AudioClip> Chest => _chest;

        public AssetOverride<AudioClip> Encounter => _encounter;

        public AssetOverride<AudioClip> Music => _music;

        public IReadOnlyList<LookEntry<AudioClip>> MapMusic => _mapMusic;

        // visualId はマップの MapSpec.VisualId。
        public AssetOverride<AudioClip> MusicFor(string visualId)
        {
            var clip = LookEntries.Find(_mapMusic, visualId);
            return clip != null ? new AssetOverride<AudioClip>(clip) : _music;
        }
    }
}
