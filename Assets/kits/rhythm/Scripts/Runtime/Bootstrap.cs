using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Rhythm.Core;
using UnityEngine;

namespace Rhythm.Runtime
{
    // 曲を選ぶ → (補正値が保存されていなければ) 音の遅れを測る → 遊ぶ → 結果、の流れを組む。
    // 画面の文 (曲の名前・判定の文字・結果の表) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは PhaseChanged・SongSelected・GameStarted などの
    // イベントと状態 (Selected・Game・Calibration) から自分の UI を作り、曲の名前は SongSpec.NameKey のキーで引く。
    // UI が無くても遊べるよう、曲を選ぶ間はレーンのキーで選ぶ (最初のレーンで前の曲・最後のレーンで次の曲・ほかのレーンで決める)。
    // 効果音・手触り・BGM・一時停止と設定・タッチ操作は、同じ GameObject の KitHost に用意させてつなぐ。
    public sealed class Bootstrap : MonoBehaviour
    {
        public const string SongName = "Song";

        public const string SettingsKeyPrefix = "Rhythm";

        // 曲の位置とずれるので、時間を遅くするヒットストップは使わない。BGM を下げる仕組みは演奏中の曲 (SongClock が鳴らす) に掛けないので用意しない。
        public const KitHostParts RefusedHostParts = KitHostParts.HitStop | KitHostParts.SpeechDucking;

        public const KitHostParts DefaultHostParts = KitHostParts.All & ~RefusedHostParts;

        [SerializeField]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField]
        private AssetOverride<TextAsset> _songs;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField, Tooltip("効果音のキーごとのクリップ・音量・間引きの JSON。空ならキットの Resources/Rhythm/sounds.json")]
        private AssetOverride<TextAsset> _soundData;

        [SerializeField, Tooltip("曲を終えたときの振動と音の JSON。空ならキットの Resources/Rhythm/feedback.json")]
        private AssetOverride<TextAsset> _feedback;

        [SerializeField, Tooltip("タッチ操作の並べ方の JSON。空ならキットの Resources/Rhythm/touch-controls.json。Touchscreen の無い機器では出さない")]
        private AssetOverride<TextAsset> _touchControls;

        [SerializeField, Tooltip("曲の譜面。Id は songs.json の chartId。行の無い譜面はキットの Resources/Rhythm/Charts/<chartId>.json を読む")]
        private List<LookEntry<TextAsset>> _charts = new List<LookEntry<TextAsset>>();

        [SerializeField]
        private Look _look = new Look();

        [SerializeField, Tooltip("効果音・曲・補正のクリックのクリップ。Id は sounds.json の clips か、行の無いキー (曲は songs.json の audioId、補正は calibration)。空なら Resources のカタログを使い、それも無ければ効果音は鳴らさず、曲と補正はクリック音で鳴らす")]
        private SoundCatalog _soundCatalog;

        [SerializeField, Tooltip("曲を選ぶ間に流す BGM (Menu の曲)。空なら Resources のカタログを使い、それも無ければ無音のまま続ける")]
        private MusicCatalog _musicCatalog;

        [SerializeField, Tooltip("音量や割り当ての設定の保存先のキーの頭。ほかのキットと設定が混ざらないよう、キットの名前にしておく")]
        private string _settingsKeyPrefix = SettingsKeyPrefix;

        [SerializeField, Tooltip("KitHost に用意させる部品。ヒットストップと BGM を下げる仕組みは入れても使わない")]
        private KitHostParts _hostParts = DefaultHostParts;

        [SerializeField]
        private Camera _camera;

        private Func<double> _dspTime;
        private Action<string> _log;
        private Action<string> _logError;
        private ISaveStorage _storage;
        private AudioSource _music;
        private AudioClip _madeSong;
        private Field _field;
        private JudgmentLog _judgmentLog;
        private SongSpec _afterCalibration;
        private KitHost _host;
        private SettingsMenuHost _pauseMenu;
        private bool _pauseSeen;
        private bool _pausedClock;
        private bool _listeningVolume;

        public event Action<Phase> PhaseChanged;

        // 選んでいる曲が替わった。決めたときではなく、選び直すたびに届く。
        public event Action<SongSpec> SongSelected;

        public event Action<Calibration> CalibrationStarted;

        public event Action<LatencyCalibrationResult> Calibrated;

        public event Action<Game> GameStarted;

        public event Action<Outcome> Ended;

        public Content Content { get; private set; }

        public Controls Controls { get; private set; }

        public LatencySettingsStore Latency { get; private set; }

        public Cues Cues { get; private set; }

        public Phase Phase { get; private set; }

        public int SelectedIndex { get; private set; }

        public SongSpec Selected => Content == null ? null : Content.Songs.Songs[SelectedIndex];

        // 遊んでいる曲か、最後に遊んだ曲。
        public SongSpec Song { get; private set; }

        public Game Game { get; private set; }

        public SongClock Clock { get; private set; }

        // 測っている間だけ持つ。
        public Calibration Calibration { get; private set; }

        public Field Field => _field;

        public Camera Camera => _camera;

        public Look Look => _look;

        // Prepare の後に、手触り・音・一時停止の部品を持つ。ゲームはここから自分の UI や値を差し替える。
        public KitHost Host => _host;

        // 読んだ sounds.json。SoundPlayer に入れたものと同じで、曲と補正のクリックもこの行から引く。
        public SoundSpec SoundSpec { get; private set; }

        // 演奏中の一時停止の間は、曲の時計と進行を止めている。
        public bool IsPaused => _host != null && _host.IsPaused;

        public string SettingsPrefix => string.IsNullOrWhiteSpace(_settingsKeyPrefix) ? SettingsKeyPrefix : _settingsKeyPrefix.Trim();

        // 使わない部品は入れても外す。
        public KitHostParts HostParts
        {
            get => _hostParts & KitHostParts.All & ~RefusedHostParts;
            set => _hostParts = value;
        }

        public SoundCatalog SoundCatalog
        {
            get
            {
                if (_host != null && _host.Sounds != null)
                {
                    return _host.Sounds.Catalog;
                }

                return SoundCatalog.Load(() => _soundCatalog);
            }
        }

        public MusicCatalog MusicCatalog => _musicCatalog;

        public IReadOnlyList<LookEntry<TextAsset>> Charts => _charts ?? (IReadOnlyList<LookEntry<TextAsset>>)Array.Empty<LookEntry<TextAsset>>();

        public bool IsReady => Content != null && Controls != null;

        // 補正値が保存されているか。読めない保存も保存があるとみなし、LatencySettingsStore が既定値に戻して警告を出す。
        public bool HasSavedLatency => _storage != null && _storage.TryRead(Latency.Slot, out _);

        // 差し替えの欄に入っている JSON。空の欄は null で、Play ではキットの Resources/Rhythm のファイルを読む。
        public DataFileSet Files => ResourcePaths.NewFiles()
            .Set(ResourcePaths.TuningFile, _tuning.Asset)
            .Set(ResourcePaths.SongsFile, _songs.Asset)
            .Set(ResourcePaths.InputActionsFile, _inputActions.Asset)
            .Set(ResourcePaths.SoundsFile, _soundData.Asset)
            .Set(ResourcePaths.FeedbackFile, _feedback.Asset)
            .Set(ResourcePaths.TouchControlsFile, _touchControls.Asset);

        public void Wire(Camera camera)
        {
            _camera = camera;
        }

        // 読むのは Awake の 1 度だけなので、シーンを組むときに入れる。Play の途中で入れても次に Play するまで使われない。
        public void Wire(SoundCatalog sounds, MusicCatalog music = null)
        {
            _soundCatalog = sounds;
            _musicCatalog = music;
        }

        // 読むのは Awake の 1 度だけなので、シーンを組むときに入れる。Play の途中で入れても次に Play するまで使われない。
        // files は ResourcePaths.DataFiles の名前をすべて持つ組 (ResourcePaths.NewFiles か FilesIn で作る)。charts は譜面の欄を置き換える。null なら譜面の欄を空にする。
        public void Use(DataFileSet files, IEnumerable<LookEntry<TextAsset>> charts = null)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            // 1 つでも名前が欠けていれば、どの欄も替えずに断る。
            foreach (var name in ResourcePaths.DataFiles)
            {
                _ = files[name];
            }

            _tuning = files[ResourcePaths.TuningFile];
            _songs = files[ResourcePaths.SongsFile];
            _inputActions = files[ResourcePaths.InputActionsFile];
            _soundData = files[ResourcePaths.SoundsFile];
            _feedback = files[ResourcePaths.FeedbackFile];
            _touchControls = files[ResourcePaths.TouchControlsFile];
            _charts = new List<LookEntry<TextAsset>>(charts ?? Array.Empty<LookEntry<TextAsset>>());
        }

        public static Content LoadContentFromResources(ICollection<string> problems)
        {
            return LoadContent(ResourcePaths.NewFiles(), problems);
        }

        // 空の欄はキットの Resources/Rhythm のファイルで埋めて読む。シーンの組み立てと Play で同じ読み方をするよう、ここに置く。
        public static Content LoadContent(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var resolved = files.WithResources(ResourcePaths.Folder);
            return ContentJson.Read(
                resolved.Source(ResourcePaths.TuningFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.SongsFile, ResourcePaths.Folder),
                problems);
        }

        // 無ければ黙って既定の値にする。SoundPlayer はカタログの Id のとおりに鳴らし、クリップが無ければ鳴らさない。
        public static SoundSpec LoadSounds(DataFileSet files)
        {
            var source = Resolve(files).Source(ResourcePaths.SoundsFile, ResourcePaths.Folder);
            return source.Found ? SoundPlayer.ReadSpec(source.Text, source.Name) : SoundSpec.Default;
        }

        // 手触りの誤りで遊べなくならないよう、読めなければ何も出さずに続ける。
        public static FeedbackSpec LoadFeedback(DataFileSet files)
        {
            var source = Resolve(files).Source(ResourcePaths.FeedbackFile, ResourcePaths.Folder);
            if (!source.Found)
            {
                Debug.LogWarning($"{Log.Tag} no '{source.Name}' was found; no rumble is played at the end of a song");
                return FeedbackSpec.Default;
            }

            return FeedbackPlayer.ReadSpec(source.Text, source.Name);
        }

        // Awake の外でも同じ読み方を確かめられるよう、差し替えの参照を先に見て空なら Resources を読むところを分ける。
        public Content ReadContent(ICollection<string> problems)
        {
            return LoadContent(Files, problems);
        }

        public SoundSpec ReadSounds()
        {
            return LoadSounds(Files);
        }

        public FeedbackSpec ReadFeedback()
        {
            return LoadFeedback(Files);
        }

        public TextAsset ResolveInputActions()
        {
            return _inputActions.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.InputActionsPath));
        }

        public TextAsset ResolveTouchControls()
        {
            return _touchControls.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath));
        }

        // 曲の音。sounds.json とカタログに無ければ null で、遊ぶときは譜面のテンポに合わせたクリック音を作る。
        public AudioClip SongClip(string audioId)
        {
            return SoundClips.Find(SoundSpec, SoundCatalog, SoundKeys.Song(audioId));
        }

        // 音の遅れを測るときのクリック。無ければ null で、測るときにコードで作る。
        public AudioClip CalibrationClip()
        {
            return SoundClips.Find(SoundSpec, SoundCatalog, SoundKeys.Calibration);
        }

        // Awake で呼ぶ。時計・保存先・ログの出し先を渡せるのは、テストで音と機器とファイルを使わずに流れを進めるため。
        // dspTime と inputClock は同じ dspTime を読むようにする。入力の定義が読めなければエラーを出して false を返す。
        // 同じ GameObject の KitHost をここで用意する。ゲームが先に Prepare した KitHost は、そのまま使う。
        public bool Prepare(Func<double> dspTime = null, InputClock inputClock = null, ISaveStorage storage = null, Action<string> log = null, Action<string> logError = null)
        {
            if (Content != null)
            {
                throw new InvalidOperationException("the bootstrap is already prepared");
            }

            _dspTime = dspTime ?? (() => AudioSettings.dspTime);
            _log = log ?? (line => Debug.Log(line));
            _logError = logError ?? (line => Debug.LogError(line, this));

            var problems = new List<string>();
            var content = ReadContent(problems);
            foreach (var problem in problems)
            {
                _logError(problem);
            }

            var laneCount = content.Spec.LaneCount;
            if (!KitStartup.TryLoadControls(
                ResolveInputActions(), Log.Tag, ResourcePaths.InputActionsPath, json => Controls.Load(json, laneCount, inputClock), out var controls, this))
            {
                return false;
            }

            Content = content;
            Controls = controls;
            _storage = storage ?? FileSaveStorage.CreateDefault();
            Latency = new LatencySettingsStore(_storage);
            SoundSpec = ReadSounds();
            _music = NewSongSource(transform);
            PrepareHost();
            Cues = new Cues(PlaySound);
            Cues.Listen(Controls);
            ApplySongVolume();
            // 作ったカメラだけを黒で塗る。シーンに置いたカメラの背景は作り手が決めたものなので替えない。
            _camera = KitStartup.EnsureCamera(_camera, made =>
            {
                made.clearFlags = CameraClearFlags.SolidColor;
                made.backgroundColor = Color.black;
            });
            Choose();
            return true;
        }

        // 曲を選ぶ所へ戻る。鳴っている曲と測っている補正は止め、一時停止・振動も前の遊びから持ち越さない。
        public void Choose()
        {
            RequireReady();
            CancelCalibration();
            StopSong();
            _afterCalibration = null;

            // 曲を止めてから閉じるのは、閉じたときに止めた曲を鳴らし直さないため。
            if (_host != null && _host.IsPrepared)
            {
                _host.Settle();
            }

            SyncPause();
            Controls.Clear();
            ShowField(false);
            SetPhase(Phase.Choosing);
            Select(SelectedIndex);
        }

        // 一覧の端から反対の端へ回る。
        public void Select(int index)
        {
            RequireReady();
            var count = Content.Songs.Songs.Count;
            SelectedIndex = ((index % count) + count) % count;
            _log(Log.Choosing(Selected.Id, SelectedIndex, count));
            SongSelected?.Invoke(Selected);
        }

        public void Select(string songId)
        {
            Select(IndexOf(songId));
        }

        public void SelectNext()
        {
            Select(SelectedIndex + 1);
        }

        public void SelectPrevious()
        {
            Select(SelectedIndex - 1);
        }

        // 選んでいる曲を遊ぶ。補正値が保存されていなければ先に測る。
        public bool Confirm()
        {
            RequireReady();
            return Play(Selected);
        }

        public bool Play(string songId)
        {
            RequireReady();
            Select(songId);
            return Play(Selected);
        }

        // 曲の譜面が遊べなければエラーを出して曲を選ぶ所に戻り、false を返す。
        public bool Play(SongSpec song)
        {
            RequireReady();
            if (song == null)
            {
                throw new ArgumentNullException(nameof(song));
            }

            if (!HasSavedLatency)
            {
                Calibrate(song);
                return true;
            }

            return StartSong(song);
        }

        // 音の遅れを測る。測り終えたら next を遊び、null なら曲を選ぶ所に戻る。測っている間は一時停止を開かない。
        public void Calibrate(SongSpec next = null)
        {
            RequireReady();
            CancelCalibration();
            StopSong();
            ShowField(false);
            var spec = Content.Spec;
            try
            {
                Calibration = new Calibration(_music, Latency, spec.CalibrationBpm, spec.CalibrationBeats, CalibrationClip(), _dspTime, _log);
            }
            catch (ArgumentOutOfRangeException e)
            {
                // クリック音が長すぎる組は、曲側と同じくエラーを出して選ぶ所に戻す。
                _logError(Log.CalibrationUnplayable(spec.CalibrationBeats, spec.CalibrationBpm, e.Message));
                Choose();
                return;
            }

            _afterCalibration = next;
            Controls.Clear();
            StopMenuMusic();
            Calibration.Start();
            SetPhase(Phase.Calibrating);
            _log(Log.Calibrating(spec.CalibrationBeats, spec.CalibrationBpm));
            CalibrationStarted?.Invoke(Calibration);
        }

        // 1 フレーム分進める。Update から呼ぶ。テストからも同じ流れを進められるよう開ける。
        // 一時停止の間は進めず、その間に溜まった押下も捨てる。閉じた後に古い時刻で叩いたことにしないため。
        public void Tick()
        {
            if (!IsReady)
            {
                return;
            }

            // Pause の操作は測っている間止めているが、フォーカスを失ったときの自動の一時停止は開くので、すぐ閉じて測り続ける。
            if (Phase == Phase.Calibrating && IsPaused && _pauseMenu != null)
            {
                _pauseMenu.Close();
            }

            SyncPause();
            if (_pauseSeen)
            {
                Controls.Clear();
                return;
            }

            switch (Phase)
            {
                case Phase.Choosing:
                    TickChoosing();
                    break;
                case Phase.Calibrating:
                    TickCalibrating();
                    break;
                case Phase.Playing:
                    TickPlaying();
                    break;
                case Phase.Results:
                    TickResults();
                    break;
            }
        }

        private void Awake()
        {
            if (!Prepare())
            {
                enabled = false;
            }
        }

        private void OnEnable()
        {
            Controls?.Enable();
            UpdatePauseInput();
            if (!_listeningVolume)
            {
                AppliedVolumeSettings.Changed += OnVolumeChanged;
                _listeningVolume = true;
                ApplySongVolume();
            }
        }

        private void OnDisable()
        {
            Controls?.Disable();
            if (_listeningVolume)
            {
                AppliedVolumeSettings.Changed -= OnVolumeChanged;
                _listeningVolume = false;
            }
        }

        private void OnDestroy()
        {
            CancelCalibration();
            StopSong();
            UnwatchGame();
            UnwatchPause();
            _judgmentLog?.Dispose();
            _judgmentLog = null;
            Cues?.Dispose();
            Cues = null;
            Controls?.Dispose();
            Controls = null;
            DestroyField();
        }

        private void Update()
        {
            Tick();
        }

        private void LateUpdate()
        {
            if (_field != null && _camera != null && _field.gameObject.activeSelf)
            {
                Field.Frame(_camera, _field);
            }
        }

        private void TickChoosing()
        {
            var lanes = Controls.LaneCount;
            while (Phase == Phase.Choosing && Controls.TryRead(out var input))
            {
                if (!input.IsPress)
                {
                    continue;
                }

                // 2 レーン以下では前と次に割くと決めるレーンが残らないので、どのレーンでも決める。
                if (lanes >= 3 && input.Lane == 0)
                {
                    SelectPrevious();
                }
                else if (lanes >= 3 && input.Lane == lanes - 1)
                {
                    SelectNext();
                }
                else
                {
                    Confirm();
                }
            }
        }

        private void TickCalibrating()
        {
            Calibration.Feed(Controls);
            if (!Calibration.IsDue)
            {
                return;
            }

            var result = Calibration.Finish();
            var next = _afterCalibration;
            CancelCalibration();
            Calibrated?.Invoke(result);
            if (next == null || !StartSong(next))
            {
                Choose();
            }
        }

        private void TickPlaying()
        {
            Controls.Feed(Game, Clock);
            if (!Game.IsOver)
            {
                Game.Advance(Clock.Beat);
            }

            // 譜面の終わりより先に曲の音が終わったら、残りを外れにして終える。
            var clip = _music.clip;
            if (!Game.IsOver && clip != null && Clock.AudioSeconds >= clip.length)
            {
                Game.Finish(Clock.Beat);
            }

            SyncField();
        }

        // 曲は終わりまで鳴らし続け、どれかのレーンを叩くと曲を選ぶ所に戻る。
        private void TickResults()
        {
            SyncField();
            while (Controls.TryRead(out var input))
            {
                if (input.IsPress)
                {
                    Choose();
                    return;
                }
            }
        }

        private bool StartSong(SongSpec song)
        {
            var problems = new List<string>();
            var game = ChartFiles.NewGame(Content.Spec, song, Charts, problems);
            AudioClip clip = null;
            var made = false;
            if (game != null)
            {
                try
                {
                    clip = SongClip(song.AudioId);
                    made = clip == null;
                    if (made)
                    {
                        clip = ClickTrack.For(game.Chart);
                    }
                }
                catch (ArgumentOutOfRangeException e)
                {
                    problems.Add(Log.ChartUnplayable(song.Id, song.ChartId, e.Message));
                    game = null;
                }
            }

            if (game == null)
            {
                foreach (var problem in problems)
                {
                    _logError(problem);
                }

                Choose();
                return false;
            }

            CancelCalibration();
            StopSong();
            UnwatchGame();
            _madeSong = made ? clip : null;
            _music.clip = clip;

            Song = song;
            Game = game;
            Game.Ended += OnEnded;
            if (_judgmentLog == null)
            {
                _judgmentLog = new JudgmentLog(game, _log);
            }
            else
            {
                _judgmentLog.Watch(game);
            }

            Cues.Watch(game);
            if (_field != null && _field.Fits(game))
            {
                _field.Bind(game);
            }
            else
            {
                DestroyField();
                _field = Field.Create(game, _look);
            }

            ShowField(true);
            Clock = new SongClock(_music, game.Chart.Tempo, _dspTime) { OffsetMs = Latency.Load() };
            Controls.Clear();
            StopMenuMusic();
            Clock.Play();
            SetPhase(Phase.Playing);
            _log(Log.Started(song.Id, song.ChartId, game.Chart.Notes.Count, Clock.OffsetMs));
            GameStarted?.Invoke(game);
            SyncField();
            return true;
        }

        private void OnEnded(Outcome outcome)
        {
            SetPhase(Phase.Results);
            PlayFeedback(outcome == Outcome.Won ? FeedbackKeys.Won : FeedbackKeys.Lost, outcome == Outcome.Won ? SoundKeys.Won : SoundKeys.Lost);
            Ended?.Invoke(outcome);
        }

        private void SyncField()
        {
            if (_field != null && Clock != null)
            {
                _field.Sync(Clock.Beat);
            }
        }

        private void StopSong()
        {
            if (Clock != null && _music != null)
            {
                Clock.Stop();
            }

            Clock = null;
            _pausedClock = false;
            if (_music != null)
            {
                _music.clip = null;
            }

            UnityObjects.DestroySafely(_madeSong);
            _madeSong = null;
        }

        private void UnwatchGame()
        {
            if (Game != null)
            {
                Game.Ended -= OnEnded;
            }

            Cues?.Watch(null);
            _judgmentLog?.Watch(null);
        }

        private void CancelCalibration()
        {
            if (Calibration == null)
            {
                return;
            }

            // Cancel でなく Dispose で止めるのは、片付けの順で曲の AudioSource が先に消えていても例外にしないため。
            Calibration.Dispose();
            Calibration = null;
        }

        private void ShowField(bool shown)
        {
            if (_field != null)
            {
                _field.gameObject.SetActive(shown);
            }
        }

        private void DestroyField()
        {
            if (_field != null)
            {
                UnityObjects.DestroySafely(_field.gameObject);
            }

            _field = null;
        }

        private void SetPhase(Phase phase)
        {
            if (Phase == phase)
            {
                return;
            }

            Phase = phase;
            UpdatePauseInput();
            PlayMusicFor(phase);
            PhaseChanged?.Invoke(phase);
        }

        private void PrepareHost()
        {
            _host = GetComponent<KitHost>();
            if (_host == null)
            {
                _host = gameObject.AddComponent<KitHost>();
            }

            if (!_host.IsPrepared)
            {
                var touch = ResolveTouchControls();
                if (touch != null)
                {
                    // KitHost は自分の欄が空だと Resources/Tuning の並べ方を読み、キットのフォルダを見ないので、読み口を包んでキットの並べ方を渡す。
                    var inner = _host.ResourceReader;
                    _host.ResourceReader = path => string.Equals(path, TouchControlsJson.ResourcePath, StringComparison.Ordinal)
                        ? touch
                        : inner != null ? inner(path) : Resources.Load<TextAsset>(path);
                }

                try
                {
                    _host.Prepare(new KitHostOptions(SettingsPrefix, Controls.Actions, InputActions.MapName, Controls.Pause, HostParts));
                }
                catch (ArgumentException e)
                {
                    // 保存先の頭の書き誤りで遊べなくせず、音・手触り・一時停止の無いまま続ける。
                    _logError(Log.HostNotPrepared(SettingsPrefix, e.Message));
                    return;
                }
            }

            if (_host.Sounds != null)
            {
                _host.Sounds.Use(SoundSpec);
                if (_soundCatalog != null)
                {
                    _host.Sounds.Catalog = _soundCatalog;
                }
            }

            if (_host.Feedback != null)
            {
                _host.Feedback.Use(ReadFeedback());
            }

            if (_host.Music != null && _musicCatalog != null)
            {
                _host.Music.Catalog = _musicCatalog;
            }

            _pauseMenu = _host.PauseMenu;
            if (_pauseMenu != null)
            {
                _pauseMenu.Opened += OnPauseChanged;
                _pauseMenu.Closed += OnPauseChanged;
            }
        }

        private void UnwatchPause()
        {
            if (_pauseMenu != null)
            {
                _pauseMenu.Opened -= OnPauseChanged;
                _pauseMenu.Closed -= OnPauseChanged;
            }

            _pauseMenu = null;
        }

        private void OnPauseChanged()
        {
            if (IsReady)
            {
                SyncPause();
            }
        }

        // 開け閉めのイベントを待つだけでなく Tick でも見るのは、AutoPauser が閉じたときなど、イベントを通らずに閉じることがあるため。
        private void SyncPause()
        {
            var paused = IsPaused;
            if (paused == _pauseSeen)
            {
                return;
            }

            _pauseSeen = paused;
            Controls.Clear();
            if (paused)
            {
                PauseClock();
            }
            else
            {
                ResumeClock();
            }
        }

        // 測っている間の時計は Calibration が持ち、Clock は null なので止めない。
        private void PauseClock()
        {
            if (Clock == null || Phase == Phase.Calibrating || !Clock.Pause())
            {
                return;
            }

            _pausedClock = true;
            ReleaseHeld();
            _log(Log.Paused(Song.Id, Clock.AudioSeconds));
        }

        // 一時停止の間はレーンのアクションが止まり、離しの出来事が捨てられる。押したままを持ち越さないよう、止めた位置の拍で離したことにする。
        private void ReleaseHeld()
        {
            if (Game == null || Game.IsOver)
            {
                return;
            }

            var beat = Clock.Beat;
            for (var lane = 0; lane < Game.Spec.LaneCount; lane++)
            {
                if (Game.IsHolding(lane))
                {
                    Game.Release(lane, beat);
                }
            }
        }

        // 演奏中は止めた位置より少し前から鳴らし直し、次のノーツまでに拍を取り戻せるようにする。止めた時計は進んでいないので、止めていた間のノーツは外れにならない。
        // 鳴り始める前に止めたときと結果の間は、巻き戻さずに止めた位置から続ける。
        private void ResumeClock()
        {
            if (!_pausedClock)
            {
                return;
            }

            _pausedClock = false;
            if (Clock == null || Clock.State != SongClockState.Paused)
            {
                return;
            }

            var paused = Clock.AudioSeconds;
            var from = Math.Max(0.0, paused - Content.Spec.ResumeRewindSeconds);
            var clip = Clock.Source.clip;
            if (Phase != Phase.Playing || paused <= 0.0 || (clip != null && from >= clip.length))
            {
                Clock.Resume();
                _log(Log.Resumed(Song.Id, paused, paused));
                return;
            }

            Clock.Play(SongClock.DefaultLeadSeconds, from);
            _log(Log.Resumed(Song.Id, paused, from));
        }

        // 測っている間に開くと、閉じるまでの叩きを拾えず補正値がずれるので、Pause の操作を止めておく。
        private void UpdatePauseInput()
        {
            var pause = _host != null ? _host.PauseAction : null;
            if (pause == null || Controls == null || !Controls.IsEnabled)
            {
                return;
            }

            if (Phase == Phase.Calibrating)
            {
                pause.Disable();
            }
            else if (!pause.enabled)
            {
                pause.Enable();
            }
        }

        // 演奏中と補正中の曲は SongClock が鳴らすので、MusicPlayback は曲を選ぶ間だけ鳴らす。カタログが空なら MusicPlayback が無音のまま続ける。
        private void PlayMusicFor(Phase phase)
        {
            if (phase == Phase.Choosing)
            {
                var music = _host != null ? _host.Music : null;
                if (music != null)
                {
                    music.Play(MusicCue.Menu);
                }

                return;
            }

            StopMenuMusic();
        }

        // フェードで下げ終わるのを待つと演奏の頭に BGM が重なるので、下げきるだけの時間を 1 度に進めて止める。
        private void StopMenuMusic()
        {
            var music = _host != null ? _host.Music : null;
            if (music == null || music.Cue == MusicCue.None)
            {
                return;
            }

            music.Play(MusicCue.None);
            music.Tick(MusicCatalog.MaxFadeSeconds);
        }

        // 叩いた音は遅れを増やさないよう、SoundPlayer に直に渡す。SoundPlayer が無い (部品を外した) ときは鳴らさない。
        private bool PlaySound(string key)
        {
            var sounds = _host != null ? _host.Sounds : null;
            return sounds != null && sounds.Play(key);
        }

        // 手触りの部品を外したときも、同じ出来事の音は鳴らす。
        private void PlayFeedback(string feedbackKey, string soundKey)
        {
            var feedback = _host != null ? _host.Feedback : null;
            if (feedback != null)
            {
                feedback.Play(feedbackKey);
                return;
            }

            PlaySound(soundKey);
        }

        private void OnVolumeChanged(VolumeSettings settings)
        {
            ApplySongVolume();
        }

        // 曲は SoundPlayer と MusicPlayback を通らないので、設定の BGM の音量をここで掛ける。
        private void ApplySongVolume()
        {
            if (_music != null)
            {
                _music.volume = AppliedVolumeSettings.LevelFor(_music, VolumeChannel.Music);
            }
        }

        private int IndexOf(string songId)
        {
            var songs = Content.Songs.Songs;
            for (var i = 0; i < songs.Count; i++)
            {
                if (string.Equals(songs[i].Id, songId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            throw new ArgumentException("no song has the id '" + songId + "' in songs.json", nameof(songId));
        }

        private void RequireReady()
        {
            if (!IsReady)
            {
                throw new InvalidOperationException("the content is read in Awake; call this after it");
            }
        }

        private static DataFileSet Resolve(DataFileSet files)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            return files.WithResources(ResourcePaths.Folder);
        }

        // 曲の AudioSource を子に分けるのは、KitHost が同じ GameObject に足す MusicPlayback が、そこにある AudioSource を BGM 用に取るため。
        private static AudioSource NewSongSource(Transform parent)
        {
            var host = new GameObject(SongName);
            host.transform.SetParent(parent, false);
            return KitStartup.EnsureAudio(host);
        }
    }
}
