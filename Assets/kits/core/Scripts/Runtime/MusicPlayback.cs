using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // どの場面かはゲームごとに決め方が違うので、ここでは決めず Play で受け取り、その場面の曲を鳴らして切り替えるだけを受け持つ。
    [DisallowMultipleComponent]
    public sealed class MusicPlayback : MonoBehaviour
    {
        // 次の曲の音の準備が間に合うよう、これより近い切れ目は見送る。
        private const double SeamLeadSeconds = 0.1;

        // 予約した終わりを取り消す口が AudioSource に無いので、届かないほど先へ延ばして取り消しに代える。
        private const double NeverEndsSeconds = 1000000.0;

        private AudioSource _source;
        private AudioSource _nextSource;
        private bool _switchScheduled;
        private double _switchDspTime;
        private Func<double> _dspTime = () => AudioSettings.dspTime;
        private Func<AudioSource, double?> _positionOf = PlayingPosition;
        private MusicCatalog _catalog;
        private bool _catalogResolved;
        private Func<MusicCatalog> _catalogSource = LoadFromResources;
        private bool _attached;
        private MusicCue _cue = MusicCue.None;
        private string _area = string.Empty;
        private AudioClip _target;
        private float _level;

        public MusicCue Cue => _cue;

        public string Area => _area;

        public AudioClip TargetClip => _target;

        public AudioSource Source => EnsureSource();

        public float Level => _level;

        public bool IsAttached => _attached;

        public bool IsSwitchScheduled => _switchScheduled;

        public double SwitchDspTime => _switchDspTime;

        public AudioSource NextSource => _nextSource;

        // 差し替えられるのは、テストで音を鳴らさずに時刻と曲の位置を進めるため。
        public Func<double> DspTime
        {
            get => _dspTime;
            set => _dspTime = value ?? throw new ArgumentNullException(nameof(value));
        }

        public Func<AudioSource, double?> PositionOf
        {
            get => _positionOf;
            set => _positionOf = value ?? throw new ArgumentNullException(nameof(value));
        }

        // 関数で受けるのは、最初に曲を鳴らすときまで読まずにおき、ゲームの中身が入れ替わった後の値を使うため。
        public Func<MusicCatalog> CatalogSource
        {
            get => _catalogSource;
            set
            {
                _catalogSource = value ?? throw new ArgumentNullException(nameof(value));
                _catalog = null;
                _catalogResolved = false;
                // 場面が決まる前は鳴らす曲が無いので、ここでは読まず、最初の Play まで読むのを待つ。
                if (_cue != MusicCue.None)
                {
                    Retarget();
                }
            }
        }

        public MusicCatalog Catalog
        {
            get
            {
                if (!_catalogResolved)
                {
                    _catalogResolved = true;
                    _catalog = ResolveCatalog();
                    Debug.Log(_catalog != null ? MusicPlaybackLog.UsingCatalog(_catalog) : MusicPlaybackLog.NoCatalog(), this);
                }

                return _catalog;
            }

            set
            {
                _catalog = value;
                _catalogResolved = true;
                Retarget();
            }
        }

        public void Attach()
        {
            if (_attached)
            {
                return;
            }

            _attached = true;
            AppliedVolumeSettings.Changed += OnVolumeChanged;
        }

        public void Detach()
        {
            if (!_attached)
            {
                return;
            }

            _attached = false;
            AppliedVolumeSettings.Changed -= OnVolumeChanged;
        }

        public void Play(MusicCue cue)
        {
            // 知らない場面で今の場面を消してから ClipFor で投げると、曲と場面が食い違ったまま残るので、先に断る。
            if (!Enum.IsDefined(typeof(MusicCue), cue))
            {
                throw new ArgumentOutOfRangeException(nameof(cue), cue, "unknown music cue");
            }

            if (cue == _cue)
            {
                return;
            }

            var previous = _cue;
            _cue = cue;
            Retarget();
            Debug.Log(MusicPlaybackLog.CueChanged(previous, cue, _target), this);
        }

        // 空ならどのエリアにもいない。場面とは別に覚え、メニューから試合に戻ったときに、そのエリアの曲から始める。
        public void SetArea(string areaId)
        {
            var id = SpecGuard.ReferenceId(areaId);
            if (id == _area)
            {
                return;
            }

            var previous = _area;
            _area = id;
            if (_cue != MusicCue.None)
            {
                Retarget();
            }

            Debug.Log(MusicPlaybackLog.AreaChanged(previous, id, _target), this);
        }

        // フェードでは 2 つの音源を重ねず、1 つで下げきってから替えるのは、拍の合わない曲同士が重なって濁らないようにするため。
        public void Tick(float deltaSeconds)
        {
            FinishDueSwitch();
            if (_switchScheduled && AudioListener.pause)
            {
                // 曲はポーズ中も流れるのに dspTime は止まり、予約した時刻が切れ目からずれるので、フェードに替える。
                CancelSwitch();
            }

            var source = EnsureSource();
            var fadeSeconds = FadeSeconds();
            var step = fadeSeconds > 0f ? Mathf.Max(0f, deltaSeconds) / fadeSeconds : 1f;
            if (source.clip != _target && !_switchScheduled)
            {
                _level = source.clip == null ? 0f : Mathf.Max(0f, _level - step);
                if (_level <= 0f)
                {
                    SwitchClip(source);
                }
            }
            else if (_target != null && _level < 1f)
            {
                _level = Mathf.Min(1f, _level + step);
            }

            ApplyVolume();
        }

        public void ApplyVolume()
        {
            var catalog = Catalog;
            var source = EnsureSource();
            var full = catalog != null ? catalog.Volume * AppliedVolumeSettings.LevelFor(source, VolumeChannel.Music) : 0f;
            source.volume = full * _level;
            if (_switchScheduled)
            {
                _nextSource.volume = full;
            }
        }

        private static MusicCatalog LoadFromResources()
        {
            return MusicCatalog.Load(() => null);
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

        private void Update()
        {
            Tick(Time.unscaledDeltaTime);
        }

        private void OnVolumeChanged(VolumeSettings settings)
        {
            ApplyVolume();
        }

        private MusicCatalog ResolveCatalog()
        {
            try
            {
                var catalog = _catalogSource();
                return catalog != null ? catalog : null;
            }
            catch (Exception e)
            {
                // 曲が読めなくても試合は続けられるので、止めずに無音にする。
                Debug.LogError(MusicPlaybackLog.CatalogSourceThrew(e.Message), this);
                Debug.LogException(e, this);
                return null;
            }
        }

        private void Retarget()
        {
            var catalog = Catalog;
            // 切れ目を過ぎてから次の Tick までに場面が変わっても、もう鳴り始めた曲を取り消さないようにする。
            FinishDueSwitch();
            var source = EnsureSource();
            var fadingOut = source.clip != _target && !_switchScheduled;
            _target = catalog != null ? catalog.ClipFor(_cue, _area) : null;
            if (_switchScheduled)
            {
                if (_target != null && _nextSource.clip == _target && catalog.WaitsForSeam(_cue))
                {
                    _nextSource.loop = catalog.Loops(_cue);
                    ApplyVolume();
                    return;
                }

                CancelSwitch();
            }

            if (source.clip == _target && catalog != null)
            {
                // 勝ちと終わりに同じ曲を入れたときなど、曲を替えずに場面だけ変わっても、くり返すかは新しい場面に合わせる。
                source.loop = catalog.Loops(_cue);
            }
            else if (!fadingOut)
            {
                TryScheduleSwitch(catalog, source);
            }

            ApplyVolume();
        }

        private void TryScheduleSwitch(MusicCatalog catalog, AudioSource source)
        {
            // 次が無音なら、切れ目で断ち切るより下げて消すほうが自然なので待たない。
            if (_target == null || source.clip == null || AudioListener.pause || !catalog.WaitsForSeam(_cue))
            {
                return;
            }

            var timing = catalog.TimingFor(source.clip);
            if (timing == null)
            {
                return;
            }

            if (!timing.TryBuild(out var seams, out var problem))
            {
                if (problem.Length > 0)
                {
                    Debug.LogWarning(MusicPlaybackLog.InvalidTiming(source.clip, problem), this);
                }

                return;
            }

            var position = _positionOf(source);
            if (!position.HasValue
                || !seams.TryWait(position.Value, ClipSeconds(source.clip), source.loop, SeamLeadSeconds, out var wait)
                || wait > catalog.MaxSeamWaitSeconds)
            {
                return;
            }

            _switchDspTime = _dspTime() + wait;
            var next = EnsureNextSource(source);
            next.clip = _target;
            next.loop = catalog.Loops(_cue);
            next.PlayScheduled(_switchDspTime);
            next.SetScheduledEndTime(_switchDspTime + NeverEndsSeconds);
            source.SetScheduledEndTime(_switchDspTime);
            _switchScheduled = true;
            Debug.Log(MusicPlaybackLog.SwitchScheduled(_target, wait), this);
        }

        private void FinishDueSwitch()
        {
            if (!_switchScheduled || _dspTime() < _switchDspTime)
            {
                return;
            }

            var previous = _source;
            _source = _nextSource;
            _nextSource = previous;
            _switchScheduled = false;
            _level = 1f;
            Silence(previous);
        }

        private void CancelSwitch()
        {
            _switchScheduled = false;
            Silence(_nextSource);
            _source.SetScheduledEndTime(_dspTime() + NeverEndsSeconds);
        }

        private static void Silence(AudioSource source)
        {
            source.Stop();
            source.clip = null;
            source.volume = 0f;
        }

        // 鳴り始めの dspTime から数えないのは、ポーズ中は dspTime が止まり、流れ続ける曲とずれるため。
        private static double? PlayingPosition(AudioSource source)
        {
            return source.isPlaying ? (double)source.timeSamples / source.clip.frequency : (double?)null;
        }

        private static double ClipSeconds(AudioClip clip)
        {
            return (double)clip.samples / clip.frequency;
        }

        private void SwitchClip(AudioSource source)
        {
            source.Stop();
            source.clip = _target;
            var catalog = Catalog;
            source.loop = catalog == null || catalog.Loops(_cue);
            if (_target == null)
            {
                _level = 0f;
                return;
            }

            _level = FadeSeconds() > 0f ? 0f : 1f;
            source.Play();
        }

        private float FadeSeconds()
        {
            var catalog = Catalog;
            return catalog != null ? catalog.FadeSeconds : 0f;
        }

        private AudioSource EnsureSource()
        {
            if (_source != null)
            {
                return _source;
            }

            _source = GetComponent<AudioSource>();
            if (_source == null)
            {
                _source = gameObject.AddComponent<AudioSource>();
            }

            Configure(_source);
            return _source;
        }

        private AudioSource EnsureNextSource(AudioSource current)
        {
            if (_nextSource == null)
            {
                _nextSource = gameObject.AddComponent<AudioSource>();
                Configure(_nextSource);
            }

            _nextSource.outputAudioMixerGroup = current.outputAudioMixerGroup;
            return _nextSource;
        }

        private static void Configure(AudioSource source)
        {
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.priority = 0;
            // ポーズで AudioListener.pause を立てても、メニューの曲は流し続ける。
            source.ignoreListenerPause = true;
            source.volume = 0f;
        }
    }
}
