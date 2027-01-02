using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // 乱数はゲームの進行の乱数を使わず、自分だけの列を持つ。演出で乱数を引いても、入力のリプレイの結果を変えないため。
    // 時刻を呼ぶ側が渡すのは、テストで進められるようにし、ヒットストップやポーズで止まらない時間で数えさせるため。
    public sealed class SoundModel
    {
        private readonly Func<double> _random;
        private readonly Dictionary<string, double> _lastPlayedAt = new Dictionary<string, double>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _lastClip = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly List<string> _candidates = new List<string>();
        private readonly List<float> _candidateSeconds = new List<float>();

        private const int _stopNone = -1;
        private const int _refuse = -2;

        // 上限で止める音をいちばん古いものから探すので、鳴らした順に並べておく。
        private readonly List<Voice> _voices = new List<Voice>();

        private SoundSpec _spec;
        private int _nextVoice = SoundPlay.NoVoice + 1;

        public SoundModel(SoundSpec spec, ulong seed)
            : this(spec, SeededRandom(seed))
        {
        }

        public SoundModel(SoundSpec spec, Func<double> random)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public SoundSpec Spec => _spec;

        public int ActiveCount => _voices.Count;

        public static Func<double> SeededRandom(ulong seed)
        {
            var state = seed;
            return () => HashRandom.Unit(HashRandom.Next(ref state));
        }

        // 鳴っている音は、前のデータの上限のまま数えると新しい上限を超えうるので、すべて止めたものとして忘れる。
        public void Use(SoundSpec spec, List<int> stopped)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            StopAll(stopped);
        }

        public SoundPlay Play(string key, double now, ISoundClips clips)
        {
            if (clips == null)
            {
                throw new ArgumentNullException(nameof(clips));
            }

            RequireTime(now);
            var id = SpecGuard.ReferenceId(key);
            var entry = id.Length == 0 ? null : _spec.Find(id);
            if (entry == null)
            {
                if (id.Length == 0 || !clips.TryGetSeconds(id, out _))
                {
                    return SoundPlay.Refused(SoundOutcome.UnknownKey, id);
                }

                entry = new SoundEntry(id);
            }

            if (_lastPlayedAt.TryGetValue(entry.Key, out var last) && now - last < entry.MinIntervalSeconds)
            {
                return SoundPlay.Refused(SoundOutcome.TooSoon, entry.Key);
            }

            _candidates.Clear();
            _candidateSeconds.Clear();
            foreach (var clip in entry.Clips)
            {
                if (clips.TryGetSeconds(clip, out var clipSeconds))
                {
                    _candidates.Add(clip);
                    _candidateSeconds.Add(clipSeconds);
                }
            }

            if (_candidates.Count == 0)
            {
                return SoundPlay.Refused(SoundOutcome.NoClip, entry.Key);
            }

            var stolen = PickVoiceToStop(entry);
            if (stolen == _refuse)
            {
                return SoundPlay.Refused(SoundOutcome.VoicesFull, entry.Key);
            }

            var stoppedVoice = SoundPlay.NoVoice;
            if (stolen != _stopNone)
            {
                stoppedVoice = _voices[stolen].Id;
                _voices.RemoveAt(stolen);
            }

            var picked = PickClip(entry.Key);
            var clipId = _candidates[picked];
            var seconds = _candidateSeconds[picked];

            // 音量は 1 を超えられないので、揺らす向きは下げる側だけにする。
            var volume = entry.Volume * (1f - (entry.VolumeJitter * Sample()));
            var pitch = 1f + (entry.PitchJitter * ((2f * Sample()) - 1f));

            // 速く鳴らすほど早く終わるので、長さをピッチで割って鳴り終わる時刻を決める。
            var length = SpecGuard.IsFinite(seconds) && seconds > 0f ? seconds / pitch : 0f;
            var voice = _nextVoice++;
            _voices.Add(new Voice(voice, entry.Key, entry.Priority, now + length));
            _lastPlayedAt[entry.Key] = now;
            _lastClip[entry.Key] = clipId;
            return new SoundPlay(SoundOutcome.Played, entry.Key, clipId, volume, pitch, voice, stoppedVoice);
        }

        public int Expire(double now, List<int> finished)
        {
            if (finished == null)
            {
                throw new ArgumentNullException(nameof(finished));
            }

            RequireTime(now);
            finished.Clear();
            for (var i = 0; i < _voices.Count; i++)
            {
                if (_voices[i].EndsAt <= now)
                {
                    finished.Add(_voices[i].Id);
                    _voices.RemoveAt(i);
                    i--;
                }
            }

            return finished.Count;
        }

        public bool Stop(int voice)
        {
            for (var i = 0; i < _voices.Count; i++)
            {
                if (_voices[i].Id == voice)
                {
                    _voices.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        public void StopAll(List<int> stopped)
        {
            if (stopped == null)
            {
                throw new ArgumentNullException(nameof(stopped));
            }

            stopped.Clear();
            foreach (var voice in _voices)
            {
                stopped.Add(voice.Id);
            }

            _voices.Clear();
        }

        public int CountOf(string key)
        {
            var id = SpecGuard.ReferenceId(key);
            var count = 0;
            foreach (var voice in _voices)
            {
                if (string.Equals(voice.Key, id, StringComparison.Ordinal))
                {
                    count++;
                }
            }

            return count;
        }

        private static void RequireTime(double now)
        {
            if (!SpecGuard.IsFinite(now))
            {
                throw new ArgumentOutOfRangeException(nameof(now), now, "now must be a finite number");
            }
        }

        // 行の上限は同じ音の重なりを抑えるためのものなので、優先度を見ずにその行の古い音を止める。
        private int PickVoiceToStop(SoundEntry entry)
        {
            if (entry.HasVoiceLimit && CountOf(entry.Key) >= entry.MaxVoices)
            {
                return OldestOf(entry.Key);
            }

            if (_voices.Count < _spec.MaxVoices)
            {
                return _stopNone;
            }

            for (var i = 0; i < _voices.Count; i++)
            {
                if (_voices[i].Priority <= entry.Priority)
                {
                    return i;
                }
            }

            return _refuse;
        }

        private int OldestOf(string key)
        {
            for (var i = 0; i < _voices.Count; i++)
            {
                if (string.Equals(_voices[i].Key, key, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        // 直前の音を候補から抜いた数で振り、抜いた位置より後ろは 1 つずらす。振り直しをくり返さずに必ず別の音になる。
        private int PickClip(string key)
        {
            if (_candidates.Count == 1)
            {
                return 0;
            }

            var previous = _lastClip.TryGetValue(key, out var last) ? _candidates.IndexOf(last) : -1;
            var count = previous < 0 ? _candidates.Count : _candidates.Count - 1;
            var roll = Math.Min((int)(Sample() * count), count - 1);
            return previous >= 0 && roll >= previous ? roll + 1 : roll;
        }

        private float Sample()
        {
            var value = _random();
            if (!(value >= 0.0 && value < 1.0))
            {
                throw new InvalidOperationException("the random source returned " + value.ToString("R", CultureInfo.InvariantCulture) + ", which is outside [0, 1)");
            }

            return (float)value;
        }

        private readonly struct Voice
        {
            public Voice(int id, string key, int priority, double endsAt)
            {
                Id = id;
                Key = key;
                Priority = priority;
                EndsAt = endsAt;
            }

            public int Id { get; }

            public string Key { get; }

            public int Priority { get; }

            public double EndsAt { get; }
        }
    }
}
