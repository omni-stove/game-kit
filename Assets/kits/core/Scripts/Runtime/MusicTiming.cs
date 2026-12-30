using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // Inspector で一覧に足した要素は初期値が入らず 0 になるので、0 を「既定の値」と読む。
    [Serializable]
    public sealed class MusicTiming
    {
        [SerializeField, Tooltip("このテンポの曲")]
        private AudioClip _clip;

        [SerializeField, Min(0f), Tooltip("曲の速さ (BPM)。0 なら切れ目を待たず、フェードで切り替える")]
        private float _bpm;

        [SerializeField, Range(0, TempoChange.MaxBeatsPerBar), Tooltip("1 小節の拍数。0 なら 4")]
        private int _beatsPerBar;

        [SerializeField, Tooltip("曲の頭から最初の小節の頭までの秒数")]
        private float _offsetSeconds;

        [SerializeField, Range(0, MusicSeamSpec.MaxEveryBars), Tooltip("何小節ごとに次の曲へ切り替えてよいか。0 なら 4")]
        private int _everyBars;

        [SerializeField, Min(0), Tooltip("切り替えてよい小節を選ぶときの番号。最初の小節が 0。空なら上の小節数ごと")]
        private int[] _bars = Array.Empty<int>();

        public AudioClip Clip
        {
            get => _clip;
            set => _clip = value;
        }

        public float Bpm
        {
            get => _bpm;
            set => _bpm = value;
        }

        public int BeatsPerBar
        {
            get => _beatsPerBar > 0 ? Mathf.Min(_beatsPerBar, TempoChange.MaxBeatsPerBar) : TempoChange.DefaultBeatsPerBar;
            set => _beatsPerBar = value;
        }

        public float OffsetSeconds
        {
            get => _offsetSeconds;
            set => _offsetSeconds = value;
        }

        public int EveryBars
        {
            get => _everyBars > 0 ? Mathf.Min(_everyBars, MusicSeamSpec.MaxEveryBars) : MusicSeamSpec.DefaultEveryBars;
            set => _everyBars = value;
        }

        public IReadOnlyList<int> Bars
        {
            get => _bars ?? Array.Empty<int>();
            set => _bars = value != null ? new List<int>(value).ToArray() : Array.Empty<int>();
        }

        public bool TryBuild(out MusicSeamSpec seams, out string problem)
        {
            seams = null;
            problem = string.Empty;
            if (_bpm == 0f)
            {
                return false;
            }

            try
            {
                seams = new MusicSeamSpec(TempoMap.Constant(_bpm, _offsetSeconds, BeatsPerBar), EveryBars, Bars);
                return true;
            }
            catch (ArgumentException e)
            {
                // 書き誤りで曲の切り替えごと止めず、フェードで切り替えられるようにする。
                problem = e.Message;
                return false;
            }
        }
    }
}
