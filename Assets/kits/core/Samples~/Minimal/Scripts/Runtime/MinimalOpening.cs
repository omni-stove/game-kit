using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;

namespace GameKit.Samples.Minimal
{
    // 試合の前のカットの流れを MinimalBootstrap から分けるのは、Awake と Update が走らない Edit Mode のテストで、
    // カットが終わるかスキップされてから試合が始まることを確かめられるようにするため。
    public sealed class MinimalOpening : IDisposable
    {
        private readonly CutscenePlayer _player;
        private readonly Action<CutsceneEndReason?> _startRound;
        private readonly HashSet<string> _subtitleKeys = new HashSet<string>(StringComparer.Ordinal);
        private bool _listening;

        public MinimalOpening(CutscenePlayer player, CutsceneSpec spec, Action<CutsceneEndReason?> startRound)
        {
            _startRound = startRound ?? throw new ArgumentNullException(nameof(startRound));
            _player = player;
            Spec = spec;
            if (spec != null)
            {
                foreach (var subtitle in spec.Subtitles)
                {
                    _subtitleKeys.Add(subtitle.TextKey);
                }
            }
        }

        public CutsceneSpec Spec { get; }

        public MinimalOpeningStage Stage { get; private set; } = MinimalOpeningStage.Waiting;

        public bool IsWaiting => Stage == MinimalOpeningStage.Waiting;

        public bool IsPlaying => Stage == MinimalOpeningStage.Playing;

        public bool IsDone => Stage == MinimalOpeningStage.Done;

        public CutsceneEndReason? EndReason { get; private set; }

        public string SubtitleKey { get; private set; }

        public bool CanSkip => IsPlaying && _player != null && _player.CanSkip;

        public bool LocksInput => IsPlaying && Spec.LocksInput;

        // カットが無いか流せないときに試合を止めたままにしないよう、その場で試合を始めて false を返す。
        public bool Begin()
        {
            if (!IsWaiting)
            {
                throw new InvalidOperationException("the opening has already begun");
            }

            if (Spec == null || _player == null)
            {
                Finish(null);
                return false;
            }

            Listen(true);
            Stage = MinimalOpeningStage.Playing;

            // Play は頭の字幕を Play の中で流すので、受け取れるよう先に購読しておく。
            if (!_player.Play(Spec))
            {
                Listen(false);
                Finish(null);
                return false;
            }

            return true;
        }

        public bool Skip()
        {
            return IsPlaying && _player != null && _player.Skip();
        }

        public void Dispose()
        {
            Listen(false);
        }

        private void Listen(bool listen)
        {
            if (listen == _listening || _player == null)
            {
                return;
            }

            _listening = listen;
            if (listen)
            {
                _player.Finished += OnFinished;
                SubtitleFeed.CuePlayed += OnCuePlayed;
            }
            else
            {
                _player.Finished -= OnFinished;
                SubtitleFeed.CuePlayed -= OnCuePlayed;
            }
        }

        private void OnFinished(CutsceneSpec spec, CutsceneEndReason reason)
        {
            if (!IsPlaying || !ReferenceEquals(spec, Spec))
            {
                return;
            }

            Listen(false);
            Finish(reason);
        }

        // 字幕の流れはほかの音の合図とも共有なので、このカットが書いたキーだけを字幕として拾う。
        private void OnCuePlayed(SoundCueSource source)
        {
            if (IsPlaying && _subtitleKeys.Contains(source.KindId))
            {
                SubtitleKey = source.KindId;
            }
        }

        private void Finish(CutsceneEndReason? reason)
        {
            Stage = MinimalOpeningStage.Done;
            EndReason = reason;
            SubtitleKey = null;
            _startRound(reason);
        }
    }

    public enum MinimalOpeningStage
    {
        Waiting,
        Playing,
        Done,
    }
}
