using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using GameKit.Runtime;
using Shmup.Core;
using UnityEngine;

namespace Shmup.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を受け取り、
    // そのイベントと状態 (Score・Player.Lives など) から自分の UI を作る。ポーズの画面も作らず、PauseMenu の状態とイベントからゲームが作る。
    // 手触り・音・BGM・ポーズ・タッチ操作は KitHost に用意させ、ここは Game の出来事をキーに読み替えて渡すだけにする。
    public sealed class Bootstrap : MonoBehaviour
    {
        // 設定の保存先のキーの頭。キット同士で音量や割り当ての保存が混ざらないよう、キットの名前にする。
        public const string SettingsKeyPrefix = "Shmup";

        public const string ReplaySlotPrefix = "shmup-replay";

        public const string RumbleStopNewGame = KitHost.RumbleStopNewGame;

        [SerializeField]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField]
        private AssetOverride<TextAsset> _patterns;

        [SerializeField]
        private AssetOverride<TextAsset> _enemies;

        [SerializeField]
        private AssetOverride<TextAsset> _stage;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField]
        private AssetOverride<TextAsset> _feedback;

        [SerializeField, Tooltip("効果音のキーごとの音量・間引き・上限の JSON。空ならキットの Resources/Shmup/sounds.json")]
        private AssetOverride<TextAsset> _soundTuning;

        [SerializeField, Tooltip("タッチ操作の並べ方の JSON。空ならキットの Resources/Shmup/touch-controls.json")]
        private AssetOverride<TextAsset> _touchControls;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField, Tooltip("sounds.json のクリップの Id (キー) ごとの効果音。空なら Resources のカタログを使い、それも無ければ鳴らさない")]
        private SoundCatalog _soundCatalog;

        [SerializeField, Tooltip("遊んでいる間・勝ち・負けの曲。空なら Resources のカタログを使い、それも無ければ無音のまま続ける")]
        private MusicCatalog _musicCatalog;

        [SerializeField]
        private Camera _camera;

        private Field _field;
        private FrameClock<InputFrame> _clock;
        private KitHost _host;
        private SettingsMenuHost _pauseMenu;
        private ISaveStorage _storage;
        private InputReplayStore _replays;
        private InputReplayRecorder<InputFrame> _recorder;
        private InputReplay _replaying;
        private InputReplayPlayer<InputFrame> _replayPlayer;
        private string _replayId;
        private Func<DateTime> _utcNow = () => DateTime.UtcNow;

        public event Action<Game> GameStarted;

        public event Action<string> ReplaySaved;

        public event Action<string, ReplayResult> ReplayEnded;

        public Content Content { get; private set; }

        public Game Game { get; private set; }

        public Controls Controls { get; private set; }

        public Field Field => _field;

        public Camera Camera => _camera;

        public Look Look => _look;

        // Prepare の前は null。KitHost が用意しなかった部品も null。
        public KitHost Host => _host;

        public SoundPlayer Sounds => _host != null ? _host.Sounds : null;

        public MusicPlayback Music => _host != null ? _host.Music : null;

        public FeedbackPlayer Feedback => _host != null ? _host.Feedback : null;

        // ゲームの UI はこの部品の Menu・Opened・Closed から画面を作り、Move・Adjust・Decide・Back で操作を渡す。
        public SettingsMenuHost PauseMenu => _pauseMenu;

        public bool IsPaused => _host != null && _host.IsPaused;

        // 読むのは Prepare の 1 度だけなので、シーンを組むときか Awake より前に入れる。
        public SoundCatalog SoundCatalog
        {
            get => _soundCatalog;
            set => _soundCatalog = value;
        }

        public MusicCatalog MusicCatalog
        {
            get => _musicCatalog;
            set => _musicCatalog = value;
        }

        // 再生を始めてから次の NewGame まで true のまま。再生し終えた後も、記録の終わりの状態を見せたままプレイヤーの操作で動かさないため。
        public bool IsReplaying => _replayPlayer != null;

        public string ReplayId => _replayId;

        // 置き場が無ければ null で、記録は保存しない。
        public InputReplayStore Replays => _replays;

        // 勝ち負けが決まったか、再生する記録を使い切った。やり直しの操作はこの後だけ効く。
        public bool IsFinished => Game != null && (Game.IsOver || (_replayPlayer != null && _replayPlayer.IsEnded));

        public bool IsReady => Game != null && Controls != null && _field != null;

        // 差し替えの欄に入っている JSON。空の欄は null で、Play ではキットの Resources/Shmup のファイルを読む。
        public DataFileSet Files => ResourcePaths.NewFiles()
            .Set(ResourcePaths.TuningFile, _tuning.Asset)
            .Set(ResourcePaths.PatternsFile, _patterns.Asset)
            .Set(ResourcePaths.EnemiesFile, _enemies.Asset)
            .Set(ResourcePaths.StageFile, _stage.Asset)
            .Set(ResourcePaths.InputActionsFile, _inputActions.Asset)
            .Set(ResourcePaths.FeedbackFile, _feedback.Asset)
            .Set(ResourcePaths.SoundsFile, _soundTuning.Asset)
            .Set(ResourcePaths.TouchControlsFile, _touchControls.Asset);

        public void Wire(Camera camera)
        {
            _camera = camera;
        }

        // 読むのは Awake の 1 度だけなので、シーンを組むときに入れる。Play の途中で入れても次に Play するまで使われない。
        // files は ResourcePaths.DataFiles の名前をすべて持つ組 (ResourcePaths.NewFiles か FilesIn で作る)。
        public void Use(DataFileSet files)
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
            _patterns = files[ResourcePaths.PatternsFile];
            _enemies = files[ResourcePaths.EnemiesFile];
            _stage = files[ResourcePaths.StageFile];
            _inputActions = files[ResourcePaths.InputActionsFile];
            _feedback = files[ResourcePaths.FeedbackFile];
            _soundTuning = files[ResourcePaths.SoundsFile];
            _touchControls = files[ResourcePaths.TouchControlsFile];
        }

        // 記録を書く置き場。Awake より前に入れなければ、Play では FileSaveStorage を使う。
        public void UseSaves(ISaveStorage storage)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        // シーンの組み立てと Play で同じ読み方をするよう、読む元を差し替えの参照か Resources から決めるところまでをここに置く。
        public static Content LoadContent(TextAsset tuning, TextAsset patterns, TextAsset enemies, TextAsset stage, ICollection<string> problems)
        {
            return ContentJson.Read(
                KitDataPaths.Source(tuning, ResourcePaths.TuningPath),
                KitDataPaths.Source(patterns, ResourcePaths.PatternsPath),
                KitDataPaths.Source(enemies, ResourcePaths.EnemiesPath),
                KitDataPaths.Source(stage, ResourcePaths.StagePath),
                problems);
        }

        public static Content LoadContentFromResources(ICollection<string> problems)
        {
            return LoadContent(ResourcePaths.NewFiles(), problems);
        }

        // 空の欄はキットの Resources/Shmup のファイルで埋めて読む。
        public static Content LoadContent(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var resolved = files.WithResources(ResourcePaths.Folder);
            return ContentJson.Read(
                resolved.Source(ResourcePaths.TuningFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.PatternsFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.EnemiesFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.StageFile, ResourcePaths.Folder),
                problems);
        }

        // 読めなければ何も出さない空の組に戻し、誤りの場所を problems に残す。手触りが無くても遊べるので止めない。
        public static FeedbackSpec LoadFeedback(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var source = files.WithResources(ResourcePaths.Folder).Source(ResourcePaths.FeedbackFile, ResourcePaths.Folder);
            return ContentSourceReader.ReadOr(source, FeedbackJson.Parse, FeedbackSpec.Default, Log.Tag, problems);
        }

        // 読めなければ行の無い組に戻し、誤りの場所を problems に残す。音が無くても遊べるので止めない。
        public static SoundSpec LoadSounds(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var source = files.WithResources(ResourcePaths.Folder).Source(ResourcePaths.SoundsFile, ResourcePaths.Folder);
            return ContentSourceReader.ReadOr(source, SoundJson.Parse, SoundSpec.Default, Log.Tag, problems);
        }

        // Awake の外でも同じ読み方を確かめられるよう、差し替えの参照を先に見て空なら Resources を読むところを分ける。
        public Content ReadContent(ICollection<string> problems)
        {
            return LoadContent(Files, problems);
        }

        public FeedbackSpec ReadFeedback(ICollection<string> problems)
        {
            return LoadFeedback(Files, problems);
        }

        public SoundSpec ReadSounds(ICollection<string> problems)
        {
            return LoadSounds(Files, problems);
        }

        public TextAsset ResolveInputActions()
        {
            return _inputActions.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.InputActionsPath));
        }

        // 無ければ null で、KitHost が core の既定の並べ方を読む。
        public TextAsset ResolveTouchControls()
        {
            return _touchControls.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath));
        }

        // Awake で呼ぶ。置き場・設定の保存先の頭・時計を渡せるのは、テストでファイルと本物の設定と今の時刻を使わずに流れを進めるため。
        // 入力の定義が読めなければエラーを出して false を返す。
        public bool Prepare(ISaveStorage storage = null, string settingsKeyPrefix = SettingsKeyPrefix, Func<DateTime> utcNow = null)
        {
            if (Controls != null)
            {
                throw new InvalidOperationException("the bootstrap is already prepared");
            }

            var problems = new List<string>();
            Content = ReadContent(problems);
            var feedback = ReadFeedback(problems);
            var sounds = ReadSounds(problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            if (!KitStartup.TryLoadControls(ResolveInputActions(), Log.Tag, ResourcePaths.InputActionsPath, Controls.Load, out var controls, this))
            {
                return false;
            }

            Controls = controls;
            _utcNow = utcNow ?? _utcNow;
            // 作ったカメラだけを黒で塗る。シーンに置いたカメラの背景は作り手が決めたものなので替えない。
            _camera = KitStartup.EnsureCamera(_camera, made =>
            {
                made.clearFlags = CameraClearFlags.SolidColor;
                made.backgroundColor = Color.black;
            });
            PrepareHost(settingsKeyPrefix, feedback, sounds);
            PrepareReplays(storage);
            NewGame();
            return true;
        }

        public void NewGame()
        {
            Begin(null, null);
        }

        // 古い順に並ぶ。置き場が無ければ空。
        public IReadOnlyList<string> ReplayIds()
        {
            return _replays != null ? _replays.Ids() : (IReadOnlyList<string>)Array.Empty<string>();
        }

        // 保存した記録から新しい Game を始め、同じ刻みで進める。読めない記録や内容・刻みの違う記録は警告を出して false を返し、今の遊びを続ける。
        public bool PlayReplay(string id)
        {
            if (Content == null || Controls == null)
            {
                throw new InvalidOperationException("the content is read in Awake; call PlayReplay after it");
            }

            if (_replays == null)
            {
                Debug.LogWarning(Log.ReplayNotPlayed(id, "there is no save storage"), this);
                return false;
            }

            var read = _replays.Read(id, Core.Replays.KitId, GameHash.Content(Content), Content.Spec.StepsPerSecond);
            if (!read.IsFound)
            {
                Debug.LogWarning(Log.ReplayNotPlayed(id, read.Status + (read.Problem.Length > 0 ? " (" + read.Problem + ")" : string.Empty)), this);
                return false;
            }

            var verdict = Core.Replays.Check(read.Replay, Content);
            if (verdict != InputReplayVerdict.Playable)
            {
                Debug.LogWarning(Log.ReplayNotPlayed(id, verdict.ToString()), this);
                return false;
            }

            Begin(read.Replay, id);
            Debug.Log(Log.ReplayStarted(id, read.Replay.StepCount), this);
            if (_replayPlayer.IsEnded)
            {
                EndReplay();
            }

            return true;
        }

        // Pause の操作は KitHost が Update で拾ってここと同じ開け閉めをする。ゲームの UI のボタンからも呼べる。
        public bool TogglePause()
        {
            return _host != null && _host.TogglePause();
        }

        // 1 フレーム分の刻みを進め、進めた数を返す。ポーズ中と終わった後は進めない。再生中は input を捨て、記録の入力で進める。
        // Update から呼ぶ。テストからも同じ流れを進められるよう開ける。
        public int Tick(float deltaSeconds, InputFrame input)
        {
            if (!IsReady || IsPaused || Game.IsOver)
            {
                return 0;
            }

            var frame = IsReplaying ? InputFrame.None : input;
            return _clock.Advance(frame, frame.Presses, deltaSeconds);
        }

        private void Awake()
        {
            if (!Prepare(_storage))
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
            if (Game != null)
            {
                Unsubscribe(Game);
            }

            // 止めたマップを戻すのはポーズを閉じるときなので、Controls を片付ける前に閉じる。残りの片付けは KitHost が自分の OnDestroy でする。
            if (_pauseMenu != null)
            {
                _pauseMenu.Opened -= OnPauseOpened;
                _pauseMenu.Closed -= OnPauseClosed;
                _pauseMenu.Close();
            }

            Controls?.Dispose();
            Controls = null;
            if (_field != null)
            {
                Destroy(_field.gameObject);
            }
        }

        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            if (!IsPaused)
            {
                if (IsFinished && Controls.Restart.WasPressedThisFrame())
                {
                    NewGame();
                }

                // 再生中は機器を読まない。読むとボムの押下を拾い、再生の後の遊びへ持ち込むため。
                Tick(Time.deltaTime, IsReplaying ? InputFrame.None : Controls.Read());
            }

            _field.Sync(Game);
            _field.Draw();
        }

        private void LateUpdate()
        {
            if (IsReady && _camera != null)
            {
                Field.Frame(_camera, Content.Spec);
            }
        }

        private void PrepareHost(string keyPrefix, FeedbackSpec feedback, SoundSpec sounds)
        {
            _host = GetComponent<KitHost>();
            if (_host == null)
            {
                _host = gameObject.AddComponent<KitHost>();
            }

            if (!_host.IsPrepared)
            {
                // KitHost の並べ方の欄はインスペクタにしか無くここから入れられないので、欄が空のときに読む Resources のパスをキットの JSON に向ける。
                var touch = ResolveTouchControls();
                if (touch != null)
                {
                    var read = _host.ResourceReader;
                    _host.ResourceReader = path => path == TouchControlsJson.ResourcePath ? touch : read != null ? read(path) : Resources.Load<TextAsset>(path);
                }

                _host.Prepare(new KitHostOptions(keyPrefix, Controls.Actions, InputActions.MapName, Controls.Pause));
            }

            var soundPlayer = _host.Sounds;
            if (soundPlayer != null)
            {
                soundPlayer.Use(sounds);
                if (_soundCatalog != null)
                {
                    soundPlayer.Catalog = _soundCatalog;
                }
            }

            var feedbackPlayer = _host.Feedback;
            if (feedbackPlayer != null)
            {
                feedbackPlayer.Use(feedback);
            }

            var music = _host.Music;
            if (music != null && _musicCatalog != null)
            {
                music.Catalog = _musicCatalog;
            }

            _pauseMenu = _host.PauseMenu;
            if (_pauseMenu != null)
            {
                _pauseMenu.Opened += OnPauseOpened;
                _pauseMenu.Closed += OnPauseClosed;
            }
        }

        private void PrepareReplays(ISaveStorage storage)
        {
            _storage = storage ?? _storage ?? CreateStorage();
            _replays = _storage != null ? new InputReplayStore(_storage, ReplaySlotPrefix, Content.Spec.MaxReplays) : null;
        }

        // 置き場を作れない環境 (書き込めない persistentDataPath など) でも遊べるよう、記録を保存せずに続ける。
        private static ISaveStorage CreateStorage()
        {
            try
            {
                return FileSaveStorage.CreateDefault();
            }
            catch (Exception e) when (e is ArgumentException || e is IOException || e is UnauthorizedAccessException || e is NotSupportedException)
            {
                Debug.LogWarning(Log.ReplayNotSaved("the save folder could not be used (" + e.Message + ")"));
                return null;
            }
        }

        private void Begin(InputReplay replay, string replayId)
        {
            if (Content == null)
            {
                throw new InvalidOperationException("the content is read in Awake; call NewGame after it");
            }

            // 前の遊びのヒットストップ・振動・ポーズで止めた時間を、新しい遊びに残さない。
            if (_host != null)
            {
                _host.Settle();
            }

            if (Game != null)
            {
                Unsubscribe(Game);
            }

            Game = new Game(Content);
            Subscribe(Game);
            _recorder = null;
            _replaying = replay;
            _replayId = replayId;
            _replayPlayer = replay != null ? Core.Replays.NewPlayer(replay) : null;
            if (replay == null && _replays != null)
            {
                _recorder = Core.Replays.NewRecorder(Content, _utcNow());
            }

            _clock = new FrameClock<InputFrame>(
                Content.Spec.StepsPerSecond,
                Content.Spec.MaxStepsPerFrame,
                (input, presses) => input.WithPresses(presses),
                () => !Game.IsOver && (_replayPlayer == null || !_replayPlayer.IsEnded),
                StepOnce);
            if (_field != null && _field.Fits(Game))
            {
                _field.Bind(Game);
            }
            else
            {
                if (_field != null)
                {
                    Destroy(_field.gameObject);
                }

                _field = Field.Create(Game, _look);
            }

            PlayMusic(MusicCue.Match);
            Debug.Log(Log.Started(Content.Stage.Spawns.Count, Content.Stage.Boss.EnemyId));
            GameStarted?.Invoke(Game);
        }

        // FrameClock が 1 刻みごとに呼ぶ。記録はここで取り、進まなかった刻みや捨てた刻みを記録に入れない。
        private void StepOnce(InputFrame input)
        {
            if (_replayPlayer != null)
            {
                if (!_replayPlayer.TryNext(out var recorded))
                {
                    return;
                }

                Game.Step(recorded);
                if (Game.IsOver || _replayPlayer.IsEnded)
                {
                    EndReplay();
                }

                return;
            }

            _recorder?.Record(input);
            Game.Step(input);
            if (Game.IsOver)
            {
                SaveRecording();
            }
        }

        private void EndReplay()
        {
            var result = Core.Replays.Result(Game, _replaying);
            if (result.Matches)
            {
                Debug.Log(Log.ReplayMatched(_replayId, result.Steps), this);
            }
            else
            {
                Debug.LogError(Log.ReplayDiverged(_replayId, result.Steps, result.ExpectedStateHash, result.FinalStateHash), this);
            }

            ReplayEnded?.Invoke(_replayId, result);
        }

        private void SaveRecording()
        {
            var recorder = _recorder;
            _recorder = null;
            if (recorder == null || _replays == null)
            {
                return;
            }

            var replay = Core.Replays.Finish(recorder, Game);
            string id;
            try
            {
                id = _replays.Save(replay);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                // 書けなくても遊びは続けられるので、止めずに理由をログに残す。
                Debug.LogError(Log.ReplayNotSaved(e.Message), this);
                return;
            }

            Debug.Log(Log.ReplaySaved(id, replay.StepCount, _replays.MaxReplays), this);
            ReplaySaved?.Invoke(id);
        }

        // 音は feedback.json の行の sound から手触りと同じ呼び出しで鳴らす。
        private void PlayFeedback(string key)
        {
            var feedback = Feedback;
            if (feedback != null)
            {
                feedback.Play(key);
            }
        }

        private void PlaySound(string key)
        {
            var sounds = Sounds;
            if (sounds != null)
            {
                sounds.Play(key);
            }
        }

        private void PlayMusic(MusicCue cue)
        {
            var music = Music;
            if (music != null)
            {
                music.Play(cue);
            }
        }

        // 閉じる前の時間と押下を持ち越すと、閉じたフレームに止まっていた分の刻みとボムがまとめて出るので、開くときと閉じるときに捨てる。
        private void OnPauseOpened()
        {
            _clock?.Reset();
        }

        private void OnPauseClosed()
        {
            _clock?.Reset();
        }

        private void Subscribe(Game game)
        {
            game.Logged += OnLogged;
            game.PlayerHit += OnPlayerHit;
            game.Bombed += OnBombed;
            game.EnemyAppeared += OnEnemyAppeared;
            game.EnemyKilled += OnEnemyKilled;
            game.PhaseChanged += OnPhaseChanged;
            game.Ended += OnEnded;
        }

        private void Unsubscribe(Game game)
        {
            game.Logged -= OnLogged;
            game.PlayerHit -= OnPlayerHit;
            game.Bombed -= OnBombed;
            game.EnemyAppeared -= OnEnemyAppeared;
            game.EnemyKilled -= OnEnemyKilled;
            game.PhaseChanged -= OnPhaseChanged;
            game.Ended -= OnEnded;
        }

        private static void OnLogged(string line) => Debug.Log(line);

        private void OnPlayerHit(Player player)
        {
            PlayFeedback(FeedbackKeys.PlayerHit);
        }

        private void OnBombed(Player player)
        {
            PlayFeedback(FeedbackKeys.Bomb);
        }

        private void OnEnemyAppeared(Enemy enemy)
        {
            if (enemy.IsBoss)
            {
                PlayFeedback(FeedbackKeys.BossAppeared);
            }
        }

        private void OnEnemyKilled(Enemy enemy)
        {
            PlayFeedback(FeedbackKeys.EnemyKilled);
        }

        // 道中の敵の段階が替わっても手触りは出さないので、feedback.json に行が無く、音だけを直に鳴らす。
        private void OnPhaseChanged(Enemy enemy)
        {
            if (enemy.IsBoss)
            {
                PlayFeedback(FeedbackKeys.BossPhaseChanged);
            }
            else
            {
                PlaySound(SoundKeys.PhaseChanged);
            }
        }

        private void OnEnded(Outcome outcome)
        {
            PlayFeedback(outcome == Outcome.Won ? FeedbackKeys.Won : FeedbackKeys.Lost);
            PlayMusic(outcome == Outcome.Won ? MusicCue.Victory : MusicCue.Defeat);
            if (Game.EnemyBullets.Dropped > 0)
            {
                Debug.LogWarning(Log.BulletsDropped(Game.EnemyBullets.Dropped, Game.EnemyBullets.Capacity));
            }
        }
    }
}
