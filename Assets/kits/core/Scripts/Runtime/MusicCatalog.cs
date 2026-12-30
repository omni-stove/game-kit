using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 曲の枠が空の場面は MusicPlayback が無音にする。カタログが無ければどの場面も無音。
    [CreateAssetMenu(fileName = "MusicCatalog", menuName = "GameKit/Music Catalog")]
    public sealed class MusicCatalog : ScriptableObject
    {
        public const string CatalogName = "Music";

        public const float DefaultVolume = 0.6f;

        public const float DefaultFadeSeconds = 1.5f;

        public const float MaxFadeSeconds = 10f;

        public const float DefaultMaxSeamWaitSeconds = 10f;

        public const float MaxSeamWaitSecondsLimit = 60f;

        public const int DefaultMixBars = 4;

        public const int MaxMixBars = 32;

        public const float DefaultMaxTempoShiftPercent = 6f;

        public const float MaxTempoShiftPercentLimit = 20f;

        public const float DefaultLowCutHz = 250f;

        public const float MinLowCutHz = 20f;

        public const float MaxLowCutHz = 1000f;

        public const float DefaultAreaSettleSeconds = 2f;

        public const float MaxAreaSettleSeconds = 30f;

        public static readonly string ResourcePath = CatalogResourcePath.For(CatalogName);

        [SerializeField, Tooltip("メインメニューで流す曲")]
        private AudioClip _menu;

        [SerializeField, Tooltip("メニューの外で、試合が終わるまで流す曲")]
        private AudioClip _match;

        [SerializeField, Tooltip("試合に勝ったときの曲。空なら終わりの曲")]
        private AudioClip _victory;

        [SerializeField, Tooltip("試合に負けたときの曲。空なら終わりの曲")]
        private AudioClip _defeat;

        [SerializeField, Tooltip("試合が終わったときの曲 (引き分け・観戦、勝ち負けの曲が空のとき)")]
        private AudioClip _matchEnd;

        [SerializeField, Range(0f, 1f), Tooltip("曲の音量。設定の BGM の音量と全体の音量を掛ける")]
        private float _volume = DefaultVolume;

        [SerializeField, Range(0f, MaxFadeSeconds), Tooltip("場面が変わったときに前の曲を消し、次の曲を上げるまでのそれぞれの秒数。0 ならすぐ切り替える")]
        private float _fadeSeconds = DefaultFadeSeconds;

        [SerializeField, Tooltip("試合の終わり (勝ち・負け・終わり) の曲をくり返すか。切れば 1 度だけ鳴らして止める")]
        private bool _loopMatchEnd;

        [SerializeField, Tooltip("曲ごとのテンポ。書いた曲から替わるときは、小節の切れ目を待って次の曲へつなぐ。書いていない曲はすぐフェードで替える")]
        private List<MusicTiming> _timings = new List<MusicTiming>();

        [SerializeField, Range(0f, MaxSeamWaitSecondsLimit), Tooltip("切れ目を待つ最長の秒数。次の切れ目がこれより先なら、待たずにフェードで替える")]
        private float _maxSeamWaitSeconds = DefaultMaxSeamWaitSeconds;

        [SerializeField, Tooltip("試合の終わり (勝ち・負け・終わり) の曲へも切れ目を待って替えるか。切れば待たずにフェードで替える")]
        private bool _waitAtMatchEnd;

        [SerializeField, Range(0, MaxMixBars), Tooltip("両方の曲のテンポが分かるとき、小節をそろえて重ねる小節数。真ん中で低音を入れ替える。0 なら重ねず、切れ目で次の曲に替える")]
        private int _mixBars = DefaultMixBars;

        [SerializeField, Range(0f, MaxTempoShiftPercentLimit), Tooltip("重ねる間、次の曲の速さを前の曲に合わせて変えてよい幅 (%)。音の高さも変わる。これより離れた曲は重ねず、切れ目で替える")]
        private float _maxTempoShiftPercent = DefaultMaxTempoShiftPercent;

        [SerializeField, Range(MinLowCutHz, MaxLowCutHz), Tooltip("重ねる間、片方の曲からこの高さ (Hz) より低い音を切る")]
        private float _lowCutHz = DefaultLowCutHz;

        [SerializeField, Tooltip("エリアの Id ごとの、試合中の曲の代わりに流す曲。書いていないエリアと曲が空のエリアでは試合中の曲を流す")]
        private List<LookEntry<AudioClip>> _areas = new List<LookEntry<AudioClip>>();

        [SerializeField, Range(0f, MaxAreaSettleSeconds), Tooltip("新しいエリアに何秒とどまったら曲を替え始めるか。境目を行き来しても曲が替わり続けないようにする")]
        private float _areaSettleSeconds = DefaultAreaSettleSeconds;

        public AudioClip Menu
        {
            get => _menu;
            set => _menu = value;
        }

        public AudioClip Match
        {
            get => _match;
            set => _match = value;
        }

        public AudioClip Victory
        {
            get => _victory;
            set => _victory = value;
        }

        public AudioClip Defeat
        {
            get => _defeat;
            set => _defeat = value;
        }

        public AudioClip MatchEnd
        {
            get => _matchEnd;
            set => _matchEnd = value;
        }

        public float Volume
        {
            get => Mathf.Clamp01(_volume);
            set => _volume = Mathf.Clamp01(value);
        }

        public float FadeSeconds
        {
            get => Mathf.Clamp(_fadeSeconds, 0f, MaxFadeSeconds);
            set => _fadeSeconds = Mathf.Clamp(value, 0f, MaxFadeSeconds);
        }

        public bool LoopMatchEnd
        {
            get => _loopMatchEnd;
            set => _loopMatchEnd = value;
        }

        public IReadOnlyList<MusicTiming> Timings
        {
            get => _timings;
            set => _timings = value != null ? new List<MusicTiming>(value) : new List<MusicTiming>();
        }

        public float MaxSeamWaitSeconds
        {
            get => Mathf.Clamp(_maxSeamWaitSeconds, 0f, MaxSeamWaitSecondsLimit);
            set => _maxSeamWaitSeconds = Mathf.Clamp(value, 0f, MaxSeamWaitSecondsLimit);
        }

        public bool WaitAtMatchEnd
        {
            get => _waitAtMatchEnd;
            set => _waitAtMatchEnd = value;
        }

        public int MixBars
        {
            get => Mathf.Clamp(_mixBars, 0, MaxMixBars);
            set => _mixBars = Mathf.Clamp(value, 0, MaxMixBars);
        }

        public float MaxTempoShiftPercent
        {
            get => Mathf.Clamp(_maxTempoShiftPercent, 0f, MaxTempoShiftPercentLimit);
            set => _maxTempoShiftPercent = Mathf.Clamp(value, 0f, MaxTempoShiftPercentLimit);
        }

        public float LowCutHz
        {
            get => Mathf.Clamp(_lowCutHz, MinLowCutHz, MaxLowCutHz);
            set => _lowCutHz = Mathf.Clamp(value, MinLowCutHz, MaxLowCutHz);
        }

        public IReadOnlyList<LookEntry<AudioClip>> Areas
        {
            get => _areas;
            set => _areas = value != null ? new List<LookEntry<AudioClip>>(value) : new List<LookEntry<AudioClip>>();
        }

        public float AreaSettleSeconds
        {
            get => Mathf.Clamp(_areaSettleSeconds, 0f, MaxAreaSettleSeconds);
            set => _areaSettleSeconds = Mathf.Clamp(value, 0f, MaxAreaSettleSeconds);
        }

        // ゲームの中身のどこにカタログを入れるかはゲームごとに違うので、引き方を受け取る。中身に無ければ Resources の ResourcePath から読む。
        public static MusicCatalog Load(Func<MusicCatalog> fromContent)
        {
            return CatalogLoader.Load(fromContent, ResourcePath);
        }

        public static MusicCatalog Load(Func<MusicCatalog> fromContent, Func<string, MusicCatalog> fromResources)
        {
            return CatalogLoader.Load(fromContent, ResourcePath, fromResources);
        }

        public AudioClip ClipFor(MusicCue cue)
        {
            switch (cue)
            {
                case MusicCue.None:
                    return null;
                case MusicCue.Menu:
                    return Present(_menu);
                case MusicCue.Match:
                    return Present(_match);
                case MusicCue.Victory:
                    return Present(_victory) ?? Present(_matchEnd);
                case MusicCue.Defeat:
                    return Present(_defeat) ?? Present(_matchEnd);
                case MusicCue.MatchEnd:
                    return Present(_matchEnd);
                default:
                    throw new ArgumentOutOfRangeException(nameof(cue), cue, "unknown music cue");
            }
        }

        // メニューや勝ち負けの曲はどこにいても同じにするので、エリアで替えるのは試合中の曲だけにする。
        public AudioClip ClipFor(MusicCue cue, string areaId)
        {
            var area = cue == MusicCue.Match ? LookEntries.Find(_areas, areaId) : null;
            return area != null ? area : ClipFor(cue);
        }

        public bool Loops(MusicCue cue)
        {
            switch (cue)
            {
                case MusicCue.Victory:
                case MusicCue.Defeat:
                case MusicCue.MatchEnd:
                    return _loopMatchEnd;
                default:
                    return true;
            }
        }

        public bool WaitsForSeam(MusicCue cue)
        {
            switch (cue)
            {
                case MusicCue.Victory:
                case MusicCue.Defeat:
                case MusicCue.MatchEnd:
                    return _waitAtMatchEnd;
                default:
                    return true;
            }
        }

        public MusicTiming TimingFor(AudioClip clip)
        {
            if (clip == null)
            {
                return null;
            }

            foreach (var timing in _timings)
            {
                if (timing != null && timing.Clip == clip)
                {
                    return timing;
                }
            }

            return null;
        }

        public void Validate()
        {
            var source = string.IsNullOrEmpty(name) ? "(unnamed music catalog)" : name;
            var problems = new List<string>();

            // 破棄されたアセットや参照切れも拾うため、Unity の == null で比べる。
            if (_menu == null)
            {
                problems.Add("menu music is missing");
            }

            if (_match == null)
            {
                problems.Add("match music is missing");
            }

            if (ClipFor(MusicCue.Victory) == null || ClipFor(MusicCue.Defeat) == null)
            {
                problems.Add("match end music is missing (set the match end clip, or both the victory and defeat clips)");
            }

            var timed = new HashSet<AudioClip>();
            for (var i = 0; i < _timings.Count; i++)
            {
                var timing = _timings[i];
                if (timing == null || timing.Clip == null)
                {
                    problems.Add($"timing {i} has no clip");
                    continue;
                }

                if (!timed.Add(timing.Clip))
                {
                    problems.Add($"timing {i} repeats the clip '{timing.Clip.name}'");
                }

                if (!timing.TryBuild(out _, out var problem) && problem.Length > 0)
                {
                    problems.Add($"timing {i} ('{timing.Clip.name}'): {problem}");
                }
            }

            var areaIds = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < _areas.Count; i++)
            {
                var area = _areas[i];
                // 範囲の Id は前後の空白を落として比べるので、空白の付いた Id はどの範囲とも合わない。
                if (area == null || area.Id.Length == 0 || area.Id != SpecGuard.ReferenceId(area.Id))
                {
                    problems.Add($"area {i} has an empty id or spaces around it");
                    continue;
                }

                if (!areaIds.Add(area.Id))
                {
                    problems.Add($"area {i} repeats the id '{area.Id}'");
                }

                if (!area.Asset.IsSet)
                {
                    problems.Add($"area {i} ('{area.Id}') has no clip");
                }
            }

            if (problems.Count > 0)
            {
                throw new CatalogValidationException($"music catalog '{source}': {string.Join("; ", problems)}");
            }
        }

        // ?? では Unity の破棄済みの参照を null と見なさないので、== null で null にそろえる。
        private static AudioClip Present(AudioClip clip)
        {
            return clip == null ? null : clip;
        }
    }
}
