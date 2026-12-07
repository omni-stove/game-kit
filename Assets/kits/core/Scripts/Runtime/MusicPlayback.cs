using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // どの場面かはゲームごとに決め方が違うので、ここでは決めず Play で受け取り、その場面の曲を鳴らして切り替えるだけを受け持つ。
    [DisallowMultipleComponent]
    public sealed class MusicPlayback : MonoBehaviour
    {
        private AudioSource _source;
        private MusicCatalog _catalog;
        private bool _catalogResolved;
        private Func<MusicCatalog> _catalogSource = LoadFromResources;
        private bool _attached;
        private MusicCue _cue = MusicCue.None;
        private AudioClip _target;
        private float _level;

        public MusicCue Cue => _cue;

        public AudioClip TargetClip => _target;

        public AudioSource Source => EnsureSource();

        public float Level => _level;

        public bool IsAttached => _attached;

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

        // 2 つの音源で重ねず、1 つで下げきってから替えるのは、拍の合わない曲同士が重なって濁らないようにするため。
        public void Tick(float deltaSeconds)
        {
            var source = EnsureSource();
            var fadeSeconds = FadeSeconds();
            var step = fadeSeconds > 0f ? Mathf.Max(0f, deltaSeconds) / fadeSeconds : 1f;
            if (source.clip != _target)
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
            source.volume = catalog != null ? catalog.Volume * AppliedVolumeSettings.LevelFor(source, VolumeChannel.Music) * _level : 0f;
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
            _target = catalog != null ? catalog.ClipFor(_cue) : null;
            var source = EnsureSource();
            if (source.clip == _target && catalog != null)
            {
                // 勝ちと終わりに同じ曲を入れたときなど、曲を替えずに場面だけ変わっても、くり返すかは新しい場面に合わせる。
                source.loop = catalog.Loops(_cue);
            }

            ApplyVolume();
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

            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.priority = 0;
            // ポーズで AudioListener.pause を立てても、メニューの曲は流し続ける。
            _source.ignoreListenerPause = true;
            _source.volume = 0f;
            return _source;
        }
    }
}
