using System;
using UnityEngine;

namespace GameKit.Runtime
{
    // SpeechFeed は文だけを流すので、声の長さは声を鳴らす音源から読み、鳴っていなければ文の長さから見積もる。
    [DisallowMultipleComponent]
    [AddComponentMenu("GameKit/Music Speech Ducker")]
    public sealed class MusicSpeechDucker : MonoBehaviour
    {
        public const string DefaultReason = "speech";

        [SerializeField, Tooltip("BGM を鳴らす MusicPlayback。空ならシーンから探す")]
        private MusicPlayback _playback;

        [SerializeField, Tooltip("声を鳴らす音源。話したときにどれかが声を鳴らしていれば、その残りの長さだけ BGM を下げる")]
        private AudioSource[] _voiceSources = Array.Empty<AudioSource>();

        [SerializeField, Tooltip("MusicPlayback に頼むときの理由のキー。ほかの部品の理由と分けたいときに替える")]
        private string _reason = DefaultReason;

        private Func<AudioSource, double?> _remainingOf = PlayingRemaining;
        private bool _attached;
        private bool _pending;
        private float _pendingTextSeconds;

        public MusicPlayback Playback
        {
            get => _playback;
            set => _playback = value;
        }

        public AudioSource[] VoiceSources
        {
            get => _voiceSources;
            set => _voiceSources = value ?? Array.Empty<AudioSource>();
        }

        public string Reason
        {
            get => ReasonToUse();
            set => _reason = value;
        }

        public bool IsAttached => _attached;

        public bool HasPendingSpeech => _pending;

        // 差し替えられるのは、テストで音を鳴らさずに声の残りの秒数を決めるため。
        public Func<AudioSource, double?> RemainingOf
        {
            get => _remainingOf;
            set => _remainingOf = value ?? throw new ArgumentNullException(nameof(value));
        }

        public void Attach()
        {
            if (_attached)
            {
                return;
            }

            _attached = true;
            SpeechFeed.Spoken += OnSpoken;
        }

        // 下げたまま外れると BGM が戻らなくなるので、頼んでいた分を取り下げる。
        public void Detach()
        {
            if (!_attached)
            {
                return;
            }

            _attached = false;
            SpeechFeed.Spoken -= OnSpoken;
            _pending = false;
            if (_playback != null)
            {
                _playback.Restore(ReasonToUse());
            }
        }

        // 話した直後ではなくここで長さを決めるのは、文を流してから声を鳴らす部品でも、鳴り始めた声の長さを読めるようにするため。
        public void Tick()
        {
            if (!_pending)
            {
                return;
            }

            _pending = false;
            var playback = EnsurePlayback();
            if (playback == null)
            {
                return;
            }

            var voice = VoiceSeconds();
            var seconds = voice.HasValue ? (float)voice.Value : _pendingTextSeconds;
            playback.Duck(ReasonToUse(), seconds);
        }

        private void OnEnable()
        {
            Attach();
        }

        private void OnDisable()
        {
            Detach();
        }

        private void OnDestroy()
        {
            Detach();
        }

        private void LateUpdate()
        {
            Tick();
        }

        private void OnSpoken(SubtitleSpeech speech)
        {
            var playback = EnsurePlayback();
            if (playback == null)
            {
                return;
            }

            var seconds = playback.DuckSpec.SpeechSeconds(speech.Text ?? string.Empty);
            _pendingTextSeconds = _pending ? Mathf.Max(_pendingTextSeconds, seconds) : seconds;
            _pending = true;
        }

        private double? VoiceSeconds()
        {
            double? longest = null;
            foreach (var source in _voiceSources)
            {
                if (source == null)
                {
                    continue;
                }

                var remaining = _remainingOf(source);
                if (remaining.HasValue && remaining.Value > 0.0 && !double.IsInfinity(remaining.Value) && (!longest.HasValue || remaining.Value > longest.Value))
                {
                    longest = remaining.Value;
                }
            }

            return longest;
        }

        private string ReasonToUse()
        {
            return string.IsNullOrWhiteSpace(_reason) ? DefaultReason : _reason.Trim();
        }

        private MusicPlayback EnsurePlayback()
        {
            if (_playback == null)
            {
                _playback = FindAnyObjectByType<MusicPlayback>();
            }

            return _playback;
        }

        // くり返す声は終わりが無いので、長さは文から見積もる。
        private static double? PlayingRemaining(AudioSource source)
        {
            var clip = source.clip;
            if (!source.isPlaying || clip == null || source.loop || clip.frequency <= 0)
            {
                return null;
            }

            var rate = Math.Abs((double)source.pitch);
            if (rate <= 0.0)
            {
                return null;
            }

            var left = (double)(clip.samples - source.timeSamples) / clip.frequency;
            return left / rate;
        }
    }
}
