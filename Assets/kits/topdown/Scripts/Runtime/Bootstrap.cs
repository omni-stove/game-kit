using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using TopDown.Core;
using UnityEngine;

namespace TopDown.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を受け取り、
    // そのイベントと状態から自分の UI を作る。手触り・音・ポーズと設定・タッチ操作は KitHost が用意し、ゲームは Host から差し替える。
    // KitHost より先に Update を回すのは、パッドの Start で終わった後にやり直すかを、ポーズが Start で開いてキットの操作を止める前に読むため。
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class Bootstrap : MonoBehaviour
    {
        public const int ExecutionOrder = -100;

        // 設定の保存先のキーの頭。ほかのキットの設定と混ざらないよう、キットの名前にする。
        public const string SettingsKeyPrefix = "TopDown";

        private const int _noFrame = -1;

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

        [SerializeField, Tooltip("キーごとのクリップ・音量・間引きの JSON。空ならキットの Resources/" + ResourcePaths.SoundsPath + ".json")]
        private AssetOverride<TextAsset> _sounds;

        [SerializeField, Tooltip("タッチ操作の並べ方の JSON。空ならキットの Resources/" + ResourcePaths.TouchControlsPath + ".json。Touchscreen の無い機器では出さない")]
        private AssetOverride<TextAsset> _touchControls;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField, Tooltip("効果音のキー (swing・enemyHit など) を Id にしてクリップを入れたカタログ。空なら Resources のカタログを使い、それも無ければ鳴らさない")]
        private SoundCatalog _soundCatalog;

        [SerializeField, Tooltip("遊んでいる間 (Match)・勝ち (Victory)・負け (Defeat) の曲のカタログ。空なら Resources のカタログを使い、それも無ければ無音のまま続ける")]
        private MusicCatalog _musicCatalog;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private ArenaStage _stage;

        [SerializeField]
        private Camera _camera;

        [SerializeField, Tooltip("敵のビヘイビアツリーの揺らぎの種。同じ種なら同じ入力で同じ動きになる")]
        private int _seed;

        private FrameClock<InputFrame> _clock;

        private KitHost _host;

        private SettingsMenuHost _listenedMenu;

        private bool _heldByPause;

        private int _restartFrame = _noFrame;

        private int _pauseOpenedFrame = _noFrame;

        public event Action<Game> GameStarted;

        public Content Content { get; private set; }

        public FeedbackSpec FeedbackSpec { get; private set; }

        public SoundSpec SoundSpec { get; private set; }

        public Game Game { get; private set; }

        public Controls Controls { get; private set; }

        public KitHost Host => _host;

        public FeedbackPlayer Feedback => _host != null ? _host.Feedback : null;

        public SoundPlayer Sounds => _host != null ? _host.Sounds : null;

        public MusicPlayback Music => _host != null ? _host.Music : null;

        public SettingsMenuHost Settings => _host != null ? _host.PauseMenu : null;

        public bool IsPaused => _host != null && _host.IsPaused;

        public ArenaStage Stage => _stage;

        public Camera Camera => _camera;

        public Look Look => _look;

        public SoundCatalog SoundCatalog => _soundCatalog;

        public MusicCatalog MusicCatalog => _musicCatalog;

        public bool IsReady => Game != null && Controls != null;

        // 差し替えの欄に入っている JSON。キーは ResourcePaths の *File。空の欄は null で、Play ではキットの Resources/TopDown のファイルを読む。
        public DataFileSet Files => ResourcePaths.NewFiles()
            .Set(ResourcePaths.TuningFile, _tuning.Asset)
            .Set(ResourcePaths.StaminaFile, _stamina.Asset)
            .Set(ResourcePaths.EnemiesFile, _enemies.Asset)
            .Set(ResourcePaths.BehaviorsFile, _behaviors.Asset)
            .Set(ResourcePaths.RoomsFile, _rooms.Asset)
            .Set(ResourcePaths.FeedbackFile, _feedback.Asset)
            .Set(ResourcePaths.SoundsFile, _sounds.Asset)
            .Set(ResourcePaths.TouchControlsFile, _touchControls.Asset)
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
            _sounds = files[ResourcePaths.SoundsFile];
            _touchControls = files[ResourcePaths.TouchControlsFile];
            _inputActions = files[ResourcePaths.InputActionsFile];
        }

        // 読めない feedback.json はキットの既定の行に戻し、誤りの場所は problems に残す。手触りの誤りで遊べなくしないため。
        public static FeedbackSpec LoadFeedback(DataFileSet files, ICollection<string> problems)
        {
            var all = ResourcePaths.RequireKitFiles(files, nameof(files)).WithResources(ResourcePaths.Folder);
            return ContentSourceReader.ReadOr(
                all.Source(ResourcePaths.FeedbackFile, ResourcePaths.Folder), FeedbackJson.Parse, Feedbacks.Default, Log.Tag, problems);
        }

        // 読めない sounds.json もキットの既定の行に戻す。行の無いキーを鳴らすと SoundPlayer が警告するので、空の行には戻さない。
        public static SoundSpec LoadSounds(DataFileSet files, ICollection<string> problems)
        {
            var all = ResourcePaths.RequireKitFiles(files, nameof(files)).WithResources(ResourcePaths.Folder);
            return ContentSourceReader.ReadOr(
                all.Source(ResourcePaths.SoundsFile, ResourcePaths.Folder), SoundJson.Parse, SoundKeys.Default, Log.Tag, problems);
        }

        // KitHost はタッチ操作の並べ方を Resources の共通の場所から読み、その欄はコードから入れられないので、その場所だけを欄かキットのフォルダの JSON に差し替える。
        // ほかの場所 (ボタンの絵柄・シーンの表) は fromResources のまま読む。
        public static TextAsset ReadHostResource(string path, TextAsset touchControls, Func<string, TextAsset> fromResources)
        {
            if (fromResources == null)
            {
                throw new ArgumentNullException(nameof(fromResources));
            }

            if (string.Equals(path, TouchControlsJson.ResourcePath, StringComparison.Ordinal))
            {
                if (touchControls != null)
                {
                    return touchControls;
                }

                var kit = fromResources(ResourcePaths.TouchControlsPath);
                if (kit != null)
                {
                    return kit;
                }
            }

            return fromResources(path);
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

        public SoundSpec ReadSounds(ICollection<string> problems)
        {
            return LoadSounds(Files, problems);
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
                if (_host != null)
                {
                    _host.Settle();
                }
            }

            Game = new Game(Content, _seed);
            _clock = GameClock.For(Game);
            _heldByPause = false;
            Subscribe(Game);
            EnsureStage();
            _stage.Place(Game);
            Game.Start();
            PlayMusic(MusicCues.Playing);
            GameStarted?.Invoke(Game);
        }

        public bool TogglePause()
        {
            return _host != null && _host.TogglePause();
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
            SoundSpec = ReadSounds(problems);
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
            _camera = KitStartup.EnsureCamera(_camera);
            SetUpHost();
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

            if (_listenedMenu != null)
            {
                _listenedMenu.Opened -= OnPauseOpened;
                _listenedMenu = null;
            }

            // メニューが止めたアクションを戻すのに入力の定義を使うので、KitHost の後片付けを待たず、定義を消す前に閉じる。
            if (_host != null)
            {
                _host.Settle();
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

            ClosePauseOpenedByRestart();

            // パッドの Start は Restart と Pause の両方に割り当ててあるので、終わった後はやり直しを先に見る。
            if (Game.State == GameModeState.Ended && Controls.Restart.WasPressedThisFrame())
            {
                NewGame();
                _restartFrame = Time.frameCount;
                return;
            }

            // ポーズは KitHost がこの後の Update で開け閉めするので、開け閉めした押下で攻撃や回避を預けない。
            if (!Controls.Pause.WasPressedThisFrame())
            {
                Advance(Controls.Read(), Time.deltaTime);
            }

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

        // やり直した Start の押下で KitHost か画面が同じフレームにポーズを開いたら、次のフレームで閉じる。
        // 同じフレームで閉じると、画面が入力で開いたものとして開き直すため。
        private void ClosePauseOpenedByRestart()
        {
            if (_restartFrame == _noFrame || Time.frameCount <= _restartFrame)
            {
                return;
            }

            var openedByRestart = _pauseOpenedFrame == _restartFrame;
            _restartFrame = _noFrame;
            var menu = Settings;
            if (openedByRestart && menu != null && menu.IsOpen)
            {
                menu.Close();
            }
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

        // ゲームがシーンで同じ物に KitHost や部品を付けていれば、その設定を活かして使う。
        // 割り当てのマップの名前と Pause を渡すのは、渡さなければ "Player" のマップを探し、キットのマップを止めず、Pause で閉じられないため。
        private void SetUpHost()
        {
            _host = GetComponent<KitHost>();
            if (_host == null)
            {
                _host = gameObject.AddComponent<KitHost>();
            }

            if (!_host.IsPrepared)
            {
                if (_host.ResourceReader == null)
                {
                    var touchControls = _touchControls.Asset;
                    _host.ResourceReader = path => ReadHostResource(path, touchControls, Resources.Load<TextAsset>);
                }

                _host.Prepare(new KitHostOptions(SettingsKeyPrefix, Controls.Actions, Controls.MapName, Controls.Pause));
            }

            if (_host.Feedback != null)
            {
                _host.Feedback.Use(FeedbackSpec);
            }

            if (_host.Sounds != null)
            {
                _host.Sounds.Use(SoundSpec);
                if (_soundCatalog != null)
                {
                    _host.Sounds.Catalog = _soundCatalog;
                }
            }

            if (_host.Music != null && _musicCatalog != null)
            {
                _host.Music.Catalog = _musicCatalog;
            }

            _listenedMenu = _host.PauseMenu;
            if (_listenedMenu != null)
            {
                _listenedMenu.Opened += OnPauseOpened;
            }
        }

        private void OnPauseOpened()
        {
            _pauseOpenedFrame = Time.frameCount;
        }

        // 音と手触りを持つ出来事は feedback.json の行の sound で 1 度に出し、手触りの無い出来事 (振り・敵の構え) だけ音を直に鳴らす。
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

        private void OnPlayerAttacked() => PlaySound(SoundKeys.Swing);

        private void OnPlayerDodged() => PlayFeedback(Feedbacks.Dodged);

        private void OnPlayerHurt(int damage) => PlayFeedback(Feedbacks.PlayerHurt);

        private void OnEnemyAttacked(Enemy enemy) => PlaySound(SoundKeys.EnemyWindup);

        // 敵が傷を負うのは自機の振りが当たったときだけなので、当たった手触りをここで出す。
        private void OnEnemyHurt(Enemy enemy, int damage) => PlayFeedback(Feedbacks.AttackHit);

        private void OnEnemyKilled(Enemy enemy) => PlayFeedback(Feedbacks.EnemyKilled);

        private void OnDoorOpened(int door) => PlayFeedback(Feedbacks.DoorOpened);

        private void OnRoomCleared(int room)
        {
            PlayFeedback(Feedbacks.RoomCleared);
            var rooms = Content.Layout.Rooms;
            Debug.Log(Log.RoomCleared(room, rooms[room].Id, Game.ClearedRooms + 1, rooms.Count));
        }

        private void OnEnded(Outcome outcome)
        {
            PlayFeedback(outcome == Outcome.Won ? Feedbacks.Won : Feedbacks.Lost);
            PlayMusic(MusicCues.For(outcome));
            Debug.Log(Log.Ended(outcome, Game.ElapsedSeconds, Game.ClearedRooms, Content.Layout.Rooms.Count));
        }
    }
}
