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
    public sealed class Bootstrap : MonoBehaviour
    {
        // 設定の保存先のキーの頭。キット同士で音量や割り当ての保存が混ざらないよう、キットの名前にする。
        public const string SettingsKeyPrefix = "Shmup";

        public const string ReplaySlotPrefix = "shmup-replay";

        public const string RumbleStopNewGame = "newGame";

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

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private Sounds _sounds = new Sounds();

        [SerializeField]
        private Camera _camera;

        private Field _field;
        private FrameClock<InputFrame> _clock;
        private AudioSource _audio;
        private FeedbackPlayer _feedbackPlayer;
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

        public Sounds Sounds => _sounds;

        public FeedbackPlayer Feedback => _feedbackPlayer;

        // ゲームの UI はこの部品の Menu・Opened・Closed から画面を作り、Move・Adjust・Decide・Back で操作を渡す。
        public SettingsMenuHost PauseMenu => _pauseMenu;

        public bool IsPaused => _pauseMenu != null && _pauseMenu.IsOpen;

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
            .Set(ResourcePaths.FeedbackFile, _feedback.Asset);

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

        // Awake の外でも同じ読み方を確かめられるよう、差し替えの参照を先に見て空なら Resources を読むところを分ける。
        public Content ReadContent(ICollection<string> problems)
        {
            return LoadContent(Files, problems);
        }

        public FeedbackSpec ReadFeedback(ICollection<string> problems)
        {
            return LoadFeedback(Files, problems);
        }

        public TextAsset ResolveInputActions()
        {
            return _inputActions.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.InputActionsPath));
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
            _audio = KitStartup.EnsureAudio(gameObject);
            // 作ったカメラだけを黒で塗る。シーンに置いたカメラの背景は作り手が決めたものなので替えない。
            _camera = KitStartup.EnsureCamera(_camera, made =>
            {
                made.clearFlags = CameraClearFlags.SolidColor;
                made.backgroundColor = Color.black;
            });
            PrepareFeedback(feedback);
            PreparePause(settingsKeyPrefix);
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

        // UI が無くても Pause の操作で開いて閉じられるよう、Update から呼ぶ。ゲームの UI のボタンからも呼べる。
        public bool TogglePause()
        {
            return _pauseMenu != null && _pauseMenu.Toggle();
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

            if (_pauseMenu != null)
            {
                _pauseMenu.Opened -= OnPauseOpened;
                _pauseMenu.Closed -= OnPauseClosed;
                _pauseMenu.Close();
            }

            if (_pauseMenu is object && ReferenceEquals(TimeScaleArbiter.Pause, _pauseMenu))
            {
                TimeScaleArbiter.Pause = null;
            }

            StopFeedback(GamepadMotors.StopDisabled);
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

            if (Controls.Pause.WasPressedThisFrame())
            {
                TogglePause();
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

        private void PrepareFeedback(FeedbackSpec spec)
        {
            _feedbackPlayer = GetComponent<FeedbackPlayer>();
            if (_feedbackPlayer == null)
            {
                _feedbackPlayer = gameObject.AddComponent<FeedbackPlayer>();
            }

            _feedbackPlayer.Use(spec);

            // TimeScaleArbiter は決まりが On でなければヒットストップを断る。ほかの部品が先に決めていれば、その持ち主を奪わない。
            if (TimeScaleArbiter.Rule != SlowMotion.On)
            {
                TimeScaleArbiter.ApplyRules(SlowMotion.On, this);
            }
        }

        private void PreparePause(string keyPrefix)
        {
            _pauseMenu = GetComponent<SettingsMenuHost>();
            if (_pauseMenu == null)
            {
                _pauseMenu = gameObject.AddComponent<SettingsMenuHost>();
            }

            // ゲームの止めるマップに Pause もあるので、データに書き忘れても開いたまま閉じられなくならないよう足しておく。
            var spec = _pauseMenu.Spec;
            if (!Contains(spec.KeepEnabled, InputActions.PausePath))
            {
                var keep = new List<string>(spec.KeepEnabled) { InputActions.PausePath };
                _pauseMenu.Use(new SettingsMenuSpec(spec.Pages, spec.TimeMode, spec.SuspendMaps, keep));
            }

            _pauseMenu.Configure(new SettingsMenuHostOptions(keyPrefix, Controls.Actions, new PlayerBindingsOptions(InputActions.MapName)));
            _pauseMenu.Opened += OnPauseOpened;
            _pauseMenu.Closed += OnPauseClosed;
            TimeScaleArbiter.Pause = _pauseMenu;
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

        private static bool Contains(IReadOnlyList<string> names, string name)
        {
            foreach (var item in names)
            {
                if (string.Equals(item, name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private void Begin(InputReplay replay, string replayId)
        {
            if (Content == null)
            {
                throw new InvalidOperationException("the content is read in Awake; call NewGame after it");
            }

            // 前の遊びのヒットストップ・振動・ポーズで止めた時間を、新しい遊びに残さない。
            if (_pauseMenu != null)
            {
                _pauseMenu.Close();
            }

            StopFeedback(RumbleStopNewGame);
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

        private void StopFeedback(string rumbleStopReason)
        {
            if (_feedbackPlayer == null)
            {
                return;
            }

            TimeScaleArbiter.Cancel(_feedbackPlayer.HitStopSpec.Reason);
            _feedbackPlayer.StopRumble(rumbleStopReason);
        }

        private void PlayFeedback(string key)
        {
            if (_feedbackPlayer != null)
            {
                _feedbackPlayer.Play(key);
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
            _sounds.PlayerHit.Play(_audio);
            PlayFeedback(FeedbackKeys.PlayerHit);
        }

        private void OnBombed(Player player)
        {
            _sounds.Bomb.Play(_audio);
            PlayFeedback(FeedbackKeys.Bomb);
        }

        private void OnEnemyAppeared(Enemy enemy)
        {
            if (enemy.IsBoss)
            {
                _sounds.BossAppeared.Play(_audio);
                PlayFeedback(FeedbackKeys.BossAppeared);
            }
        }

        private void OnEnemyKilled(Enemy enemy)
        {
            _sounds.EnemyDown.Play(_audio);
            PlayFeedback(FeedbackKeys.EnemyKilled);
        }

        private void OnPhaseChanged(Enemy enemy)
        {
            _sounds.PhaseChanged.Play(_audio);
            if (enemy.IsBoss)
            {
                PlayFeedback(FeedbackKeys.BossPhaseChanged);
            }
        }

        private void OnEnded(Outcome outcome)
        {
            (outcome == Outcome.Won ? _sounds.Won : _sounds.Lost).Play(_audio);
            PlayFeedback(outcome == Outcome.Won ? FeedbackKeys.Won : FeedbackKeys.Lost);
            if (Game.EnemyBullets.Dropped > 0)
            {
                Debug.LogWarning(Log.BulletsDropped(Game.EnemyBullets.Dropped, Game.EnemyBullets.Capacity));
            }
        }
    }
}
