using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Rhythm.Runtime
{
    // 判定の音は tuning.json の段の Id で、曲は songs.json の audioId で引く。
    // 叩いた音と判定の音は空なら鳴らさない。曲だけは空でも遊べるよう、譜面のテンポ表からクリック音の曲を作る (ClickTrack)。
    [Serializable]
    public sealed class Sounds
    {
        [SerializeField, Tooltip("レーンを叩いたとき、判定を待たずに鳴らす音")]
        private AssetOverride<AudioClip> _hit;

        [SerializeField, Tooltip("判定の段ごとの音。Id は tuning.json の judges の id")]
        private List<LookEntry<AudioClip>> _judges = new List<LookEntry<AudioClip>>();

        [SerializeField, Tooltip("外れの音")]
        private AssetOverride<AudioClip> _miss;

        [SerializeField, Tooltip("曲の音。Id は songs.json の audioId")]
        private List<LookEntry<AudioClip>> _songs = new List<LookEntry<AudioClip>>();

        [SerializeField, Tooltip("音の遅れを測るときのクリック。tuning.json の calibrationBpm の速さで calibrationBeats 個のクリックを頭から並べた音にする。空ならコードで作る")]
        private AssetOverride<AudioClip> _calibration;

        public Sounds()
        {
        }

        public Sounds(
            AudioClip hit = null,
            IEnumerable<LookEntry<AudioClip>> judges = null,
            AudioClip miss = null,
            IEnumerable<LookEntry<AudioClip>> songs = null,
            AudioClip calibration = null)
        {
            _hit = hit;
            _judges = new List<LookEntry<AudioClip>>(judges ?? Array.Empty<LookEntry<AudioClip>>());
            _miss = miss;
            _songs = new List<LookEntry<AudioClip>>(songs ?? Array.Empty<LookEntry<AudioClip>>());
            _calibration = calibration;
        }

        public AssetOverride<AudioClip> Hit => _hit;

        public AssetOverride<AudioClip> Calibration => _calibration;

        public AssetOverride<AudioClip> Miss => _miss;

        public IReadOnlyList<LookEntry<AudioClip>> Judges => _judges ?? (IReadOnlyList<LookEntry<AudioClip>>)Array.Empty<LookEntry<AudioClip>>();

        public IReadOnlyList<LookEntry<AudioClip>> Songs => _songs ?? (IReadOnlyList<LookEntry<AudioClip>>)Array.Empty<LookEntry<AudioClip>>();

        // 外れは Miss の欄、当たりは段の Id の行。どちらも空なら null。
        public AudioClip Judge(JudgeResult result)
        {
            return result.IsMiss ? _miss.Asset : LookEntries.Find(_judges, result.TierId);
        }

        public AudioClip Song(string audioId)
        {
            return LookEntries.Find(_songs, audioId);
        }

        // 曲の欄が空ならクリック音の曲を作り、made を true にする。作った曲は呼ぶ側が持ち、要らなくなったら UnityObjects.DestroySafely で消す。
        public AudioClip SongOrClicks(string audioId, Chart chart, out bool made)
        {
            if (chart == null)
            {
                throw new ArgumentNullException(nameof(chart));
            }

            var song = Song(audioId);
            made = song == null;
            return made ? ClickTrack.For(chart) : song;
        }
    }
}
