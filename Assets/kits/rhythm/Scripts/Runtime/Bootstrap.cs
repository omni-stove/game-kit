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
    public sealed class Bootstrap : MonoBehaviour
    {
        public const string CuesName = "Cues";

        [SerializeField]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField]
        private AssetOverride<TextAsset> _songs;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField, Tooltip("曲の譜面。Id は songs.json の chartId。行の無い譜面はキットの Resources/Rhythm/Charts/<chartId>.json を読む")]
        private List<LookEntry<TextAsset>> _charts = new List<LookEntry<TextAsset>>();

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private Sounds _sounds = new Sounds();

        [SerializeField]
        private Camera _camera;

        private Func<double> _dspTime;
        private Action<string> _log;
        private Action<string> _logError;
        private ISaveStorage _storage;
        private AudioSource _music;
        private AudioSource _cueSource;
        private AudioClip _madeSong;
        private Field _field;
        private JudgmentLog _judgmentLog;
        private SongSpec _afterCalibration;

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

        public Sounds Sounds => _sounds;

        public IReadOnlyList<LookEntry<TextAsset>> Charts => _charts ?? (IReadOnlyList<LookEntry<TextAsset>>)Array.Empty<LookEntry<TextAsset>>();

        public bool IsReady => Content != null && Controls != null;

        // 補正値が保存されているか。読めない保存も保存があるとみなし、LatencySettingsStore が既定値に戻して警告を出す。
        public bool HasSavedLatency => _storage != null && _storage.TryRead(Latency.Slot, out _);

        // 差し替えの欄に入っている JSON。空の欄は null で、Play ではキットの Resources/Rhythm のファイルを読む。
        public DataFileSet Files => ResourcePaths.NewFiles()
            .Set(ResourcePaths.TuningFile, _tuning.Asset)
            .Set(ResourcePaths.SongsFile, _songs.Asset)
            .Set(ResourcePaths.InputActionsFile, _inputActions.Asset);

        public void Wire(Camera camera)
        {
            _camera = camera;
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

        // Awake の外でも同じ読み方を確かめられるよう、差し替えの参照を先に見て空なら Resources を読むところを分ける。
        public Content ReadContent(ICollection<string> problems)
        {
            return LoadContent(Files, problems);
        }

        public TextAsset ResolveInputActions()
        {
            return _inputActions.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.InputActionsPath));
        }

        // Awake で呼ぶ。時計・保存先・ログの出し先を渡せるのは、テストで音と機器とファイルを使わずに流れを進めるため。
        // dspTime と inputClock は同じ dspTime を読むようにする。入力の定義が読めなければエラーを出して false を返す。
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
            _music = KitStartup.EnsureAudio(gameObject);
            _cueSource = NewCueSource(transform);
            Cues = new Cues(_cueSource, _sounds);
            Cues.Listen(Controls);
            // 作ったカメラだけを黒で塗る。シーンに置いたカメラの背景は作り手が決めたものなので替えない。
            _camera = KitStartup.EnsureCamera(_camera, made =>
            {
                made.clearFlags = CameraClearFlags.SolidColor;
                made.backgroundColor = Color.black;
            });
            Choose();
            return true;
        }

        // 曲を選ぶ所へ戻る。鳴っている曲と測っている補正は止める。
        public void Choose()
        {
            RequireReady();
            CancelCalibration();
            StopSong();
            _afterCalibration = null;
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

        // 音の遅れを測る。測り終えたら next を遊び、null なら曲を選ぶ所に戻る。
        public void Calibrate(SongSpec next = null)
        {
            RequireReady();
            CancelCalibration();
            StopSong();
            ShowField(false);
            var spec = Content.Spec;
            try
            {
                Calibration = new Calibration(_music, Latency, spec.CalibrationBpm, spec.CalibrationBeats, _sounds.Calibration.Asset, _dspTime, _log);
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
            Calibration.Start();
            SetPhase(Phase.Calibrating);
            _log(Log.Calibrating(spec.CalibrationBeats, spec.CalibrationBpm));
            CalibrationStarted?.Invoke(Calibration);
        }

        // 1 フレーム分進める。Update から呼ぶ。テストからも同じ流れを進められるよう開ける。
        public void Tick()
        {
            if (!IsReady)
            {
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
        }

        private void OnDisable()
        {
            Controls?.Disable();
        }

        private void OnDestroy()
        {
            CancelCalibration();
            StopSong();
            UnwatchGame();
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
                    clip = _sounds.SongOrClicks(song.AudioId, game.Chart, out made);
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
            PhaseChanged?.Invoke(phase);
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

        private static AudioSource NewCueSource(Transform parent)
        {
            var host = new GameObject(CuesName);
            host.transform.SetParent(parent, false);
            var source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
