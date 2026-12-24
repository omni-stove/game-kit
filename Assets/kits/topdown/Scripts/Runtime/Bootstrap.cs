using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using TopDown.Core;
using UnityEngine;

namespace TopDown.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を受け取り、
    // そのイベントと状態から自分の UI を作る。ポーズと設定のメニューも画面を持たず、ゲームが Settings の状態とイベントから作る。
    public sealed class Bootstrap : MonoBehaviour
    {
        // 設定の保存先のキーの頭。ほかのキットの設定と混ざらないよう、キットの名前にする。
        public const string SettingsKeyPrefix = "TopDown";

        public const string RestartStopReason = "restart";

        [SerializeField]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField]
        private AssetOverride<TextAsset> _stamina;

        [SerializeField]
        private AssetOverride<TextAsset> _enemies;

        [SerializeField]
        private AssetOverride<TextAsset> _behaviors;

        [SerializeField]
        private AssetOverride<TextAsset> _rooms;

        [SerializeField]
        private AssetOverride<TextAsset> _feedback;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private Sounds _sounds = new Sounds();

        [SerializeField]
        private ArenaStage _stage;

        [SerializeField]
        private Camera _camera;

        [SerializeField, Tooltip("敵のビヘイビアツリーの揺らぎの種。同じ種なら同じ入力で同じ動きになる")]
        private int _seed;

        private AudioSource _audio;

        private FrameClock<InputFrame> _clock;

        private FeedbackPlayer _feedbackPlayer;

        private SettingsMenuHost _settings;

        private bool _heldByPause;

        public event Action<Game> GameStarted;

        public Content Content { get; private set; }

        public FeedbackSpec FeedbackSpec { get; private set; }

        public Game Game { get; private set; }

        public Controls Controls { get; private set; }

        public FeedbackPlayer Feedback => _feedbackPlayer;

        public SettingsMenuHost Settings => _settings;

        public bool IsPaused => _settings != null && _settings.IsOpen;

        public ArenaStage Stage => _stage;

        public Camera Camera => _camera;

        public Look Look => _look;

        public Sounds Sounds => _sounds;

        public bool IsReady => Game != null && Controls != null;

        // 差し替えの欄に入っている JSON。キーは ResourcePaths の *File。空の欄は null で、Play ではキットの Resources/TopDown のファイルを読む。
        public DataFileSet Files => ResourcePaths.NewFiles()
            .Set(ResourcePaths.TuningFile, _tuning.Asset)
            .Set(ResourcePaths.StaminaFile, _stamina.Asset)
            .Set(ResourcePaths.EnemiesFile, _enemies.Asset)
            .Set(ResourcePaths.BehaviorsFile, _behaviors.Asset)
            .Set(ResourcePaths.RoomsFile, _rooms.Asset)
            .Set(ResourcePaths.FeedbackFile, _feedback.Asset)
            .Set(ResourcePaths.InputActionsFile, _inputActions.Asset);

        public void Wire(ArenaStage stage, Camera camera)
        {
            _stage = stage;
            _camera = camera;
        }

        // 読むのは Awake の 1 度だけなので、シーンを組むときに入れる。Play の途中で入れても次に Play するまで使われない。
        // files は ResourcePaths.NewFiles か FromResources で作った組。キットのファイル名の無い組は ArgumentException で断る。
        public void Use(DataFileSet files)
        {
            ResourcePaths.RequireKitFiles(files, nameof(files));
            _tuning = files[ResourcePaths.TuningFile];
            _stamina = files[ResourcePaths.StaminaFile];
            _enemies = files[ResourcePaths.EnemiesFile];
            _behaviors = files[ResourcePaths.BehaviorsFile];
            _rooms = files[ResourcePaths.RoomsFile];
            _feedback = files[ResourcePaths.FeedbackFile];
            _inputActions = files[ResourcePaths.InputActionsFile];
        }

        // 読めない feedback.json はキットの既定の行に戻し、誤りの場所は problems に残す。手触りの誤りで遊べなくしないため。
        public static FeedbackSpec LoadFeedback(DataFileSet files, ICollection<string> problems)
        {
            var all = ResourcePaths.RequireKitFiles(files, nameof(files)).WithResources(ResourcePaths.Folder);
            return ContentSourceReader.ReadOr(
                all.Source(ResourcePaths.FeedbackFile, ResourcePaths.Folder), FeedbackJson.Parse, Feedbacks.Default, Log.Tag, problems);
        }

        // 設定のメニューの JSON にポーズのアクションが無くても、開いたメニューを Pause で閉じられるようにする。
        public static SettingsMenuSpec KeepPause(SettingsMenuSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            foreach (var path in spec.KeepEnabled)
            {
                if (string.Equals(path, Controls.PausePath, StringComparison.Ordinal))
                {
                    return spec;
                }
            }

            var keep = new List<string>(spec.KeepEnabled) { Controls.PausePath };
            return new SettingsMenuSpec(spec.Pages, spec.TimeMode, spec.SuspendMaps, keep);
        }

        public static Content LoadContentFromResources(ICollection<string> problems)
        {
            return LoadContent(ResourcePaths.NewFiles(), problems);
        }

        public static Content LoadContent(DataFileSet files, ICollection<string> problems)
        {
            var all = ResourcePaths.RequireKitFiles(files, nameof(files)).WithResources(ResourcePaths.Folder);
            return ContentJson.Read(
                all.Source(ResourcePaths.TuningFile, ResourcePaths.Folder),
                all.Source(ResourcePaths.StaminaFile, ResourcePaths.Folder),
                all.Source(ResourcePaths.EnemiesFile, ResourcePaths.Folder),
                all.Source(ResourcePaths.BehaviorsFile, ResourcePaths.Folder),
                all.Source(ResourcePaths.RoomsFile, ResourcePaths.Folder),
                problems);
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

        public void NewGame()
        {
            if (Game != null)
            {
                Unsubscribe(Game);
                ClearLeftovers(RestartStopReason);
            }

            Game = new Game(Content, _seed);
            _clock = GameClock.For(Game);
            _heldByPause = false;
            Subscribe(Game);
            EnsureStage();
            _stage.Place(Game);
            Game.Start();
            GameStarted?.Invoke(Game);
        }

        public bool TogglePause()
        {
            return _settings != null && _settings.Toggle();
        }

        // 入力を引数で受けるのは、機器無しでも Update と同じ流れを通せるようにするため。
        // ポーズを開いたときと閉じた最初のフレームに、預かっていた押下と押した分を捨てるのは、メニューを開け閉めした押下や
        // 開く前に預けた押下が、閉じた後に攻撃や回避として出ないようにするため。
        public int Advance(InputFrame input, double frameSeconds)
        {
            if (!IsReady)
            {
                return 0;
            }

            if (IsPaused)
            {
                if (!_heldByPause)
                {
                    _heldByPause = true;
                    _clock.Reset();
                }

                return 0;
            }

            if (_heldByPause)
            {
                _heldByPause = false;
                _clock.Reset();
                input = input.WithPresses(0);
            }

            return _clock.Advance(input, input.Presses, frameSeconds);
        }

        private void Awake()
        {
            var problems = new List<string>();
            Content = ReadContent(problems);
            FeedbackSpec = ReadFeedback(problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            if (!KitStartup.TryLoadControls(ResolveInputActions(), Log.Tag, ResourcePaths.InputActionsPath, Controls.Load, out var controls, this))
            {
                enabled = false;
                return;
            }

            Controls = controls;
            _audio = KitStartup.EnsureAudio(gameObject);
            _camera = KitStartup.EnsureCamera(_camera);
            SetUpFeedback();
            SetUpSettings();
        }

        // Awake で始めると、ほかの部品が自分の Awake や OnEnable で GameStarted を受け取る前に最初の知らせが出てしまうので、Start まで待つ。
        private void Start()
        {
            if (Controls == null)
            {
                return;
            }

            NewGame();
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

            // メニューが止めたアクションを戻すのに入力の定義を使うので、定義を消す前に閉じる。
            ClearLeftovers(GamepadMotors.StopDisabled);
            if (ReferenceEquals(TimeScaleArbiter.Pause, _settings))
            {
                TimeScaleArbiter.Pause = null;
            }

            Controls?.Dispose();
            Controls = null;
        }

        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            // パッドの Start は Restart と Pause の両方に割り当ててあるので、終わった後はやり直しを先に見る。
            if (Game.State == GameModeState.Ended && Controls.Restart.WasPressedThisFrame())
            {
                NewGame();
                return;
            }

            if (Controls.Pause.WasPressedThisFrame())
            {
                TogglePause();
            }

            Advance(Controls.Read(), Time.deltaTime);
            _stage.Sync(Game);
        }

        private void LateUpdate()
        {
            if (!IsReady || _camera == null)
            {
                return;
            }

            var player = Game.Player.Position.ToUnity();
            var focus = player + (Vector3.up * (Content.Spec.PlayerHeight * 0.5f));
            _camera.transform.position = player + Content.Spec.CameraOffset.ToUnity();
            _camera.transform.LookAt(focus, Vector3.up);
        }

        private void EnsureStage()
        {
            if (_stage != null && _stage.Fits(Game, _look))
            {
                return;
            }

            // 部屋や敵の数、体や体力バーの寸法、差し替えの見た目がシーンを組んだときと違えば、組み直さなくても遊べるよう Play の間だけ作り直す。
            if (_stage != null)
            {
                Debug.LogWarning(_stage.Fits(Game)
                    ? $"{Log.Tag} the stage in the scene was built with another look; rebuilding it with the look on '{name}' for this play"
                    : $"{Log.Tag} the stage in the scene does not match the JSON files; rebuilding it for this play (rerun the scene builder to keep it)");
                Destroy(_stage.gameObject);
            }

            _stage = ArenaStage.Create(Game, _look);
        }

        // ゲームがシーンで同じ物に部品を付けていれば、その設定 (画面効果の出し先など) を活かして使う。
        private void SetUpFeedback()
        {
            _feedbackPlayer = GetComponent<FeedbackPlayer>();
            if (_feedbackPlayer == null)
            {
                _feedbackPlayer = gameObject.AddComponent<FeedbackPlayer>();
            }

            _feedbackPlayer.Use(FeedbackSpec);

            // ヒットストップは減速の決まりが On でないと断られる。ほかの部品が先に決めていれば、その持ち主を奪わない。
            if (TimeScaleArbiter.Rule != SlowMotion.On)
            {
                TimeScaleArbiter.ApplyRules(SlowMotion.On, this);
            }
        }

        // 割り当てのマップの名前を渡すのは、渡さなければ "Player" を探し、キットのマップを止めないため。
        private void SetUpSettings()
        {
            _settings = GetComponent<SettingsMenuHost>();
            if (_settings == null)
            {
                _settings = gameObject.AddComponent<SettingsMenuHost>();
            }

            _settings.Use(KeepPause(_settings.Spec));
            _settings.Configure(new SettingsMenuHostOptions(
                SettingsKeyPrefix, Controls.Actions, new PlayerBindingsOptions(Controls.MapName)));

            // 渡さなければ、開いている間もヒットストップの秒が減り振動が続く。
            TimeScaleArbiter.Pause = _settings;
        }

        // ヒットストップの要求を消しても、速さは TimeScaleArbiter が次のフレームで戻す。ここで速さを書くと、戻す元の値がずれるため。
        private void ClearLeftovers(string stopReason)
        {
            if (_settings != null)
            {
                _settings.Close();
            }

            if (_feedbackPlayer != null)
            {
                TimeScaleArbiter.Cancel(_feedbackPlayer.HitStopSpec.Reason);
                _feedbackPlayer.StopRumble(stopReason);
            }
        }

        private void PlayFeedback(string key)
        {
            if (_feedbackPlayer != null)
            {
                _feedbackPlayer.Play(key);
            }
        }

        private void Subscribe(Game game)
        {
            game.PlayerAttacked += OnPlayerAttacked;
            game.PlayerDodged += OnPlayerDodged;
            game.PlayerHurt += OnPlayerHurt;
            game.EnemyAttacked += OnEnemyAttacked;
            game.EnemyHurt += OnEnemyHurt;
            game.EnemyKilled += OnEnemyKilled;
            game.DoorOpened += OnDoorOpened;
            game.RoomCleared += OnRoomCleared;
            game.Ended += OnEnded;
        }

        private void Unsubscribe(Game game)
        {
            game.PlayerAttacked -= OnPlayerAttacked;
            game.PlayerDodged -= OnPlayerDodged;
            game.PlayerHurt -= OnPlayerHurt;
            game.EnemyAttacked -= OnEnemyAttacked;
            game.EnemyHurt -= OnEnemyHurt;
            game.EnemyKilled -= OnEnemyKilled;
            game.DoorOpened -= OnDoorOpened;
            game.RoomCleared -= OnRoomCleared;
            game.Ended -= OnEnded;
        }

        private void OnPlayerAttacked() => _sounds.Swing.Play(_audio);

        private void OnPlayerDodged()
        {
            _sounds.Dodge.Play(_audio);
            PlayFeedback(Feedbacks.Dodged);
        }

        private void OnPlayerHurt(int damage)
        {
            _sounds.PlayerHurt.Play(_audio);
            PlayFeedback(Feedbacks.PlayerHurt);
        }

        private void OnEnemyAttacked(Enemy enemy) => _sounds.EnemyWindup.Play(_audio);

        // 敵が傷を負うのは自機の振りが当たったときだけなので、当たった手触りをここで出す。
        private void OnEnemyHurt(Enemy enemy, int damage)
        {
            _sounds.EnemyHit.Play(_audio);
            PlayFeedback(Feedbacks.AttackHit);
        }

        private void OnEnemyKilled(Enemy enemy)
        {
            _sounds.EnemyDown.Play(_audio);
            PlayFeedback(Feedbacks.EnemyKilled);
        }

        private void OnDoorOpened(int door) => PlayFeedback(Feedbacks.DoorOpened);

        private void OnRoomCleared(int room)
        {
            _sounds.RoomCleared.Play(_audio);
            PlayFeedback(Feedbacks.RoomCleared);
            var rooms = Content.Layout.Rooms;
            Debug.Log(Log.RoomCleared(room, rooms[room].Id, Game.ClearedRooms + 1, rooms.Count));
        }

        private void OnEnded(Outcome outcome)
        {
            var won = outcome == Outcome.Won;
            (won ? _sounds.Won : _sounds.Lost).Play(_audio);
            PlayFeedback(won ? Feedbacks.Won : Feedbacks.Lost);
            Debug.Log(Log.Ended(outcome, Game.ElapsedSeconds, Game.ClearedRooms, Content.Layout.Rooms.Count));
        }
    }
}
