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

        // AudioHighPassFilter の下限で、聞こえる音を切らない。
        private const float OpenLowCutHz = 10f;

        private AudioSource _source;
        private AudioSource _nextSource;
        private bool _switchScheduled;
        private double _switchDspTime;
        private double _mixSeconds;
        private bool _mixing;
        private float _pitchPerSecond;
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
        private MusicDuckModel _duck;
        private double _duckClock;

        public MusicCue Cue => _cue;

        public string Area => _area;

        public AudioClip TargetClip => _target;

        public AudioSource Source => EnsureSource();

        public float Level => _level;

        public bool IsAttached => _attached;

        public bool IsSwitchScheduled => _switchScheduled;

        public bool IsMixing => _mixing;

        // 0 なら、切れ目で重ねずに替える。
        public double MixSeconds => _mixSeconds;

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

        // 置き換えると、頼まれている理由を捨てて元の大きさから始める。
        public MusicDuckSpec DuckSpec
        {
            get => EnsureDuck().Spec;
            set => _duck = new MusicDuckModel(value ?? throw new ArgumentNullException(nameof(value)));
        }

        // 声や台詞の間に BGM に掛けている倍率。
        public float DuckLevel => EnsureDuck().LevelAt(_duckClock);

        // 秒数で頼んだ理由は時間を進めたときに消えるので、今の時刻まで進めてから数える。
        public int DuckReasonCount
        {
            get
            {
                var duck = EnsureDuck();
                duck.LevelAt(_duckClock);
                return duck.ReasonCount;
            }
        }

        public bool IsDucking(string reason)
        {
            var duck = EnsureDuck();
            duck.LevelAt(_duckClock);
            return duck.IsDucking(reason);
        }

        // 理由ごとに頼み、同じ理由で Restore するまで BGM を下げておく。理由が重なっている間は、最後の 1 つが取り下げられるまで戻さない。
        public void Duck(string reason)
        {
            EnsureDuck().Duck(reason, _duckClock);
        }

        public void Duck(string reason, float seconds)
        {
            EnsureDuck().Duck(reason, seconds, _duckClock);
        }

        public bool Restore(string reason)
        {
            return EnsureDuck().Release(reason, _duckClock);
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
            // dspTime はポーズ中に止まり、声が終わっても BGM が戻らなくなるので、下げる時間は渡された止まらない時間で数える。
            _duckClock += Mathf.Max(0f, deltaSeconds);
            FinishDueSwitch();
            if (_switchScheduled && AudioListener.pause)
            {
                // 曲はポーズ中も流れるのに dspTime は止まり、予約した時刻が切れ目からずれるので、フェードに替える。
                CancelSwitch();
            }

            var fadeSeconds = FadeSeconds();
            var step = fadeSeconds > 0f ? Mathf.Max(0f, deltaSeconds) / fadeSeconds : 1f;
            if (_mixing)
            {
                TickMix(deltaSeconds, step);
                ApplyVolume();
                return;
            }

            var source = EnsureSource();
            // 切れ目を予約した後に速さを変えると、予約した時刻が切れ目からずれる。
            if (!_switchScheduled && source.pitch != 1f)
            {
                source.pitch = Mathf.MoveTowards(source.pitch, 1f, _pitchPerSecond * Mathf.Max(0f, deltaSeconds));
            }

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
            var full = catalog != null ? catalog.Volume * AppliedVolumeSettings.LevelFor(source, VolumeChannel.Music) * DuckLevel : 0f;
            if (_mixing)
            {
                var levels = MusicMixLevels.At((_dspTime() - _switchDspTime) / _mixSeconds);
                source.volume = full * _level * levels.OutVolume;
                _nextSource.volume = full * _level * levels.InVolume;
                SetLowCut(source, levels.OutLowCut);
                SetLowCut(_nextSource, levels.InLowCut);
                return;
            }

            source.volume = full * _level;
            if (_switchScheduled)
            {
                _nextSource.volume = _mixSeconds > 0.0 ? 0f : full;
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
            if (_mixing)
            {
                // 重ねている途中で次の曲を替えると拍が崩れるので、続きは TickMix に任せる。
                if (_target != null && _nextSource.clip == _target)
                {
                    _nextSource.loop = catalog.Loops(_cue);
                }

                ApplyVolume();
                return;
            }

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

            var seams = SeamsOf(catalog, source.clip);
            var position = _positionOf(source);
            var rate = (double)source.pitch;
            if (seams == null
                || !position.HasValue
                || !seams.TryWait(position.Value, ClipSeconds(source.clip), source.loop, SeamLeadSeconds * rate, out var clipWait)
                || clipWait / rate > catalog.MaxSeamWaitSeconds)
            {
                return;
            }

            var wait = clipWait / rate;
            var loops = catalog.Loops(_cue);
            var plan = PlanMix(catalog, source, seams, rate, position.Value + clipWait, loops);
            _switchDspTime = _dspTime() + wait;
            _mixSeconds = plan != null ? plan.Seconds : 0.0;
            var next = EnsureNextSource(source);
            next.clip = _target;
            next.loop = loops;
            next.pitch = plan != null ? (float)plan.Rate : 1f;
            next.time = plan != null ? (float)plan.StartSeconds : 0f;
            next.PlayScheduled(_switchDspTime);
            next.SetScheduledEndTime(_switchDspTime + NeverEndsSeconds);
            _switchScheduled = true;
            if (plan != null)
            {
                SetLowCut(next, 1f);
                Debug.Log(MusicPlaybackLog.MixScheduled(_target, wait, plan), this);
                return;
            }

            source.SetScheduledEndTime(_switchDspTime);
            Debug.Log(MusicPlaybackLog.SwitchScheduled(_target, wait), this);
        }

        private MusicMixPlan PlanMix(MusicCatalog catalog, AudioSource source, MusicSeamSpec seams, double rate, double seamSeconds, bool loops)
        {
            var next = SeamsOf(catalog, _target);
            if (next == null)
            {
                return null;
            }

            MusicMixPlan.TryCreate(
                seams.Tempo,
                ClipSeconds(source.clip),
                source.loop,
                rate,
                seamSeconds,
                next.Tempo,
                ClipSeconds(_target),
                loops,
                catalog.MixBars,
                catalog.MaxTempoShiftPercent / 100.0,
                out var plan);
            return plan;
        }

        private MusicSeamSpec SeamsOf(MusicCatalog catalog, AudioClip clip)
        {
            var timing = catalog.TimingFor(clip);
            if (timing == null)
            {
                return null;
            }

            if (!timing.TryBuild(out var seams, out var problem) && problem.Length > 0)
            {
                Debug.LogWarning(MusicPlaybackLog.InvalidTiming(clip, problem), this);
            }

            return seams;
        }

        private void TickMix(float deltaSeconds, float step)
        {
            if (AudioListener.pause)
            {
                // ポーズ中は dspTime が止まるのに 2 曲とも流れ続けるので、流れた分だけ始まりをずらして進める。
                _switchDspTime -= Mathf.Max(0f, deltaSeconds);
            }

            // 切れ目を待たない場面に替わったら、重ね終わるのを待たずに 2 曲とも下げる。
            var catalog = Catalog;
            var leaves = _target != _nextSource.clip && (_target == null || !catalog.WaitsForSeam(_cue));
            _level = leaves ? Mathf.Max(0f, _level - step) : Mathf.Min(1f, _level + step);
            if (leaves && _level <= 0f)
            {
                _mixing = false;
                Silence(_nextSource);
                SwitchClip(_source);
                return;
            }

            if (_dspTime() - _switchDspTime < _mixSeconds)
            {
                return;
            }

            _mixing = false;
            SwapSources();
            _pitchPerSecond = Mathf.Abs(_source.pitch - 1f) / (float)_mixSeconds;
            if (_source.clip != _target)
            {
                TryScheduleSwitch(catalog, _source);
            }
        }

        private void FinishDueSwitch()
        {
            if (!_switchScheduled || _dspTime() < _switchDspTime)
            {
                return;
            }

            _switchScheduled = false;
            if (_mixSeconds > 0.0)
            {
                _mixing = true;
                return;
            }

            SwapSources();
            _level = 1f;
        }

        private void SwapSources()
        {
            var previous = _source;
            _source = _nextSource;
            _nextSource = previous;
            SetLowCut(_source, 0f);
            Silence(previous);
        }

        private void CancelSwitch()
        {
            _switchScheduled = false;
            Silence(_nextSource);
            _source.SetScheduledEndTime(_dspTime() + NeverEndsSeconds);
        }

        private void Silence(AudioSource source)
        {
            source.Stop();
            source.clip = null;
            source.volume = 0f;
            source.pitch = 1f;
            SetLowCut(source, 0f);
        }

        private void SetLowCut(AudioSource source, float amount)
        {
            var filter = source.GetComponent<AudioHighPassFilter>();
            if (filter == null)
            {
                if (amount <= 0f)
                {
                    return;
                }

                filter = source.gameObject.AddComponent<AudioHighPassFilter>();
            }

            var catalog = Catalog;
            var cutHz = catalog != null ? catalog.LowCutHz : MusicCatalog.DefaultLowCutHz;
            // 音の高さは比で聞こえるので、周波数も比で動かす。
            filter.cutoffFrequency = OpenLowCutHz * Mathf.Pow(cutHz / OpenLowCutHz, Mathf.Clamp01(amount));
            filter.enabled = amount > 0f;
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
            source.pitch = 1f;
            SetLowCut(source, 0f);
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

        private MusicDuckModel EnsureDuck()
        {
            if (_duck == null)
            {
                _duck = new MusicDuckModel(ReadDuckSpec());
            }

            return _duck;
        }

        // 下げ方を書かないゲームも多いので、JSON が無いときは黙って既定の値で下げる。
        private MusicDuckSpec ReadDuckSpec()
        {
            var source = TuningAssets.Read(null, MusicDuckJson.ResourcePath);
            return ContentSourceReader.ReadOr(source, MusicDuckJson.Parse, MusicDuckSpec.Default, (problem, detail) =>
            {
                if (problem == ContentSourceProblem.Rejected)
                {
                    Debug.LogError(MusicPlaybackLog.DuckTuningRejected(detail), this);
                }
            });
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
                // AudioHighPassFilter は同じ GameObject の音源すべてに掛かるので、片方の低音だけを切れるよう分ける。
                var holder = new GameObject("NextMusic");
                holder.transform.SetParent(transform, false);
                _nextSource = holder.AddComponent<AudioSource>();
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
