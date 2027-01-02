using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace GameKit.Runtime
{
    // 音源を子に置くのは、SoundPlayer と一緒に消えるようにするため。3D の音も子なので、動く物でなくシーンに置いたままの物に付ける。
    [DisallowMultipleComponent]
    public sealed class SoundPlayer : MonoBehaviour
    {
        public const string LogTag = "[Sound]";

        public const string VoiceObjectName = "Sound Voice";

        public const float DefaultMinDistance = 1f;

        public const float DefaultMaxDistance = 50f;

        private const float _rentForever = float.MaxValue;

        [SerializeField, Tooltip("キーごとのクリップ・音量・上限の JSON。空なら Resources/" + SoundJson.ResourcePath + " から読み、それも無ければカタログの Id のとおりに既定の値で鳴らす")]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField, Tooltip("クリップの Id から効果音を引くカタログ。空なら Resources のカタログを使い、それも無ければ何も鳴らさない")]
        private SoundCatalog _catalog;

        [SerializeField, Tooltip("音を出す AudioMixer のグループ。空なら AudioListener へ直に出し、設定の効果音の音量を音源ごとに掛ける")]
        private AudioMixerGroup _output;

        [SerializeField, Min(0f), Tooltip("3D で鳴らす音が、この距離 (m) までは小さくならない")]
        private float _minDistance = DefaultMinDistance;

        [SerializeField, Min(0f), Tooltip("3D で鳴らす音が、この距離 (m) より先では小さくならない")]
        private float _maxDistance = DefaultMaxDistance;

        private readonly HashSet<string> _warnedKeys = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<int, Voice> _playing = new Dictionary<int, Voice>();
        private readonly List<int> _stopped = new List<int>();
        private readonly CatalogClips _clips = new CatalogClips();
        private SoundSpec _spec;
        private SoundModel _model;
        private PresentationPool<Voice> _pool;
        private SoundCatalog _resolvedCatalog;
        private bool _catalogResolved;
        private Func<double> _clock = () => Time.unscaledTimeAsDouble;
        private Func<double> _random;

        public SoundSpec Spec => _spec ??= LoadSpec();

        public SoundCatalog Catalog
        {
            get
            {
                if (!_catalogResolved)
                {
                    _catalogResolved = true;
                    _resolvedCatalog = SoundCatalog.Load(() => _catalog);
                }

                return _resolvedCatalog;
            }

            set
            {
                _catalog = value;
                _resolvedCatalog = null;
                _catalogResolved = false;
                _warnedKeys.Clear();
            }
        }

        public AudioMixerGroup Output
        {
            get => _output;
            set => _output = value;
        }

        // ヒットストップやポーズで時間を止めても間隔と鳴り終わりがずれないよう、既定は止まらない時間を読む。
        public Func<double> Clock
        {
            get => _clock;
            set => _clock = value ?? throw new ArgumentNullException(nameof(value));
        }

        // 渡さなければ演出だけの乱数の列を作る。ゲームの進行の乱数を渡すと、入力のリプレイの結果が変わる。
        public Func<double> Random
        {
            get => _random;
            set
            {
                StopAll();
                _random = value;
                _model = null;
            }
        }

        public int ActiveVoices => _playing.Count;

        public SoundPlay LastPlay { get; private set; }

        private SoundModel Model => _model ??= new SoundModel(Spec, _random ?? SoundModel.SeededRandom(unchecked((ulong)DateTime.UtcNow.Ticks)));

        public static SoundSpec ReadSpec(string text, string sourceName)
        {
            // 誤りでゲームを止めず、行の無いまま続けて誤りの場所をログに残す。カタログの Id のとおりには鳴る。
            return TuningAssets.ReadOr(
                text, sourceName, SoundJson.Parse, SoundSpec.Default, message => Debug.LogError($"{LogTag} {message}; playing the catalog clips with the default values"));
        }

        // 新しいデータには前に知らなかったキーが入っているかもしれないので、警告したキーを忘れる。
        public void Use(SoundSpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _warnedKeys.Clear();
            if (_model != null)
            {
                _model.Use(spec, _stopped);
                StopVoices(_stopped);
            }

            // PresentationPool の上限は作るときに決まるので、上限が変わったら作り直す。
            if (_pool != null && _pool.Capacity != spec.MaxVoices)
            {
                _pool.Clear(DestroyVoice);
                _pool = null;
            }
        }

        public bool Play(string key)
        {
            return PlayAt(key, null);
        }

        public bool Play(string key, Vector3 position)
        {
            return PlayAt(key, position);
        }

        public AudioSource SourceOf(int voice)
        {
            return _playing.TryGetValue(voice, out var playing) ? playing.Source : null;
        }

        // 鳴り終わった音源を返し、設定の効果音の音量を鳴っている音源に入れ直す。鳴っている間に音量を下げても、すぐ効かせるため。
        public void Tick()
        {
            if (_model == null)
            {
                return;
            }

            _model.Expire(Now(), _stopped);
            StopVoices(_stopped);
            foreach (var voice in _playing.Values)
            {
                voice.ApplyVolume();
            }
        }

        public void StopAll()
        {
            if (_model == null)
            {
                return;
            }

            _model.StopAll(_stopped);
            StopVoices(_stopped);
        }

        private void Update()
        {
            Tick();
        }

        private void OnDisable()
        {
            StopAll();
        }

        private bool PlayAt(string key, Vector3? position)
        {
            var model = Model;
            var now = Now();
            model.Expire(now, _stopped);
            StopVoices(_stopped);

            _clips.Catalog = Catalog;
            var play = model.Play(key, now, _clips);
            LastPlay = play;
            if (play.Outcome == SoundOutcome.UnknownKey)
            {
                WarnUnknown(play.Key);
                return false;
            }

            if (!play.Played)
            {
                return false;
            }

            if (play.StoppedAnother)
            {
                StopVoice(play.StoppedVoice);
            }

            var voice = Pool().Rent(_rentForever);
            voice.Start(_clips.Catalog.Find(play.ClipId), play.Volume, play.Pitch, position, _output, _minDistance, _maxDistance);
            _playing[play.Voice] = voice;
            return true;
        }

        private void WarnUnknown(string key)
        {
            if (_warnedKeys.Add(key))
            {
                Debug.LogWarning($"{LogTag} unknown key '{key}'; add it to the {SoundJson.SoundsItem} of the sound data or a clip with that id to the {nameof(SoundCatalog)}", this);
            }
        }

        private double Now()
        {
            var now = _clock();
            if (double.IsNaN(now) || double.IsInfinity(now))
            {
                throw new InvalidOperationException($"{LogTag} the clock returned a number that is not finite");
            }

            return now;
        }

        private PresentationPool<Voice> Pool()
        {
            return _pool ??= new PresentationPool<Voice>(Spec.MaxVoices, () => new Voice(transform), deactivate: voice => voice.Stop());
        }

        private void StopVoices(List<int> voices)
        {
            foreach (var voice in voices)
            {
                StopVoice(voice);
            }

            voices.Clear();
        }

        private void StopVoice(int id)
        {
            if (_playing.TryGetValue(id, out var voice))
            {
                _playing.Remove(id);
                _pool?.Release(voice);
            }
        }

        private static void DestroyVoice(Voice voice)
        {
            voice.Destroy();
        }

        private SoundSpec LoadSpec()
        {
            var source = TuningAssets.Read(_tuning.Asset, SoundJson.ResourcePath);
            return ReadSpec(source.Text, source.Name);
        }

        private sealed class CatalogClips : ISoundClips
        {
            public SoundCatalog Catalog { get; set; }

            public bool TryGetSeconds(string clipId, out float seconds)
            {
                var clip = Catalog != null ? Catalog.Find(clipId) : null;
                seconds = clip != null ? clip.length : 0f;
                return clip != null;
            }
        }

        private sealed class Voice
        {
            private readonly Transform _parent;
            private float _volume;

            public Voice(Transform parent)
            {
                _parent = parent;
            }

            public AudioSource Source { get; private set; }

            public void Start(AudioClip clip, float volume, float pitch, Vector3? position, AudioMixerGroup output, float minDistance, float maxDistance)
            {
                var source = EnsureSource();
                _volume = volume;
                source.outputAudioMixerGroup = output;
                source.clip = clip;
                source.pitch = pitch;
                source.loop = false;
                if (position.HasValue)
                {
                    source.spatialBlend = 1f;
                    source.minDistance = minDistance;
                    source.maxDistance = Mathf.Max(minDistance, maxDistance);
                    source.transform.position = position.Value;
                }
                else
                {
                    source.spatialBlend = 0f;
                    source.transform.localPosition = Vector3.zero;
                }

                ApplyVolume();
                source.Play();
            }

            public void ApplyVolume()
            {
                if (Source != null)
                {
                    Source.volume = _volume * AppliedVolumeSettings.LevelFor(Source, VolumeChannel.Effects);
                }
            }

            public void Stop()
            {
                if (Source != null)
                {
                    Source.Stop();
                    Source.clip = null;
                }
            }

            public void Destroy()
            {
                if (Source != null)
                {
                    UnityObjects.DestroySafely(Source.gameObject);
                }

                Source = null;
            }

            // 音源の GameObject をゲームの側で消されても鳴らし続けられるよう、消えていたら作り直す。
            private AudioSource EnsureSource()
            {
                if (Source == null)
                {
                    var host = new GameObject(VoiceObjectName);
                    host.transform.SetParent(_parent, false);
                    Source = host.AddComponent<AudioSource>();
                    Source.playOnAwake = false;
                }

                return Source;
            }
        }
    }
}
