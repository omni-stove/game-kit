using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Platformer.Core;
using UnityEngine;

namespace Platformer.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を受け取り、
    // そのイベントと状態 (Health・Player.Abilities・Room など) から自分の UI を作る。
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField]
        private AssetOverride<TextAsset> _abilities;

        [SerializeField]
        private AssetOverride<TextAsset> _enemies;

        [SerializeField]
        private AssetOverride<TextAsset> _behaviors;

        [SerializeField]
        private AssetOverride<TextAsset> _rooms;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private Sounds _sounds = new Sounds();

        [SerializeField]
        private Camera _camera;

        [SerializeField, Tooltip("敵のビヘイビアツリーの揺らぎの種。同じ種なら同じ入力で同じ動きになる")]
        private int _seed;

        [SerializeField, Tooltip("セーブ地点の進みを残すセーブの名前。ゲームごとに変えると、別のゲームのセーブを読まない")]
        private string _saveSlot = Game.DefaultSaveSlot;

        private GameKit.Core.ISaveStorage _storage;
        private Stage _stage;
        private CameraRig _rig;
        private AudioSource _audio;
        // GameKit.Core を using しないのは、Platformer.Core の AbilitySpec と同じ名前の型があり、どちらか決まらなくなるため。
        private readonly GameKit.Core.ButtonLatch _presses = new GameKit.Core.ButtonLatch();

        // 止まった後の 1 フレームで刻みを溜め込みすぎないよう、1 フレームに進める刻みの数は tuning.json の maxStepsPerFrame で抑える。
        private GameKit.Core.FixedStep _steps;

        public event Action<Game> GameStarted;

        public Content Content { get; private set; }

        public Game Game { get; private set; }

        public Controls Controls { get; private set; }

        public Stage Stage => _stage;

        public Camera Camera => _camera;

        // 自機を追ってカメラを置く。Awake でカメラに付ける。
        public CameraRig Rig => _rig;

        public Look Look => _look;

        public Sounds Sounds => _sounds;

        public string SaveSlot => string.IsNullOrWhiteSpace(_saveSlot) ? Game.DefaultSaveSlot : _saveSlot.Trim();

        public bool IsReady => Game != null && Controls != null && _stage != null;

        // 差し替えの欄に入っている JSON。空の欄は null で、Play ではキットの Resources/Platformer のファイルを読む。
        public DataFileSet Files => ResourcePaths.NewFiles()
            .Set(ResourcePaths.TuningFile, _tuning.Asset)
            .Set(ResourcePaths.AbilitiesFile, _abilities.Asset)
            .Set(ResourcePaths.EnemiesFile, _enemies.Asset)
            .Set(ResourcePaths.BehaviorsFile, _behaviors.Asset)
            .Set(ResourcePaths.RoomsFile, _rooms.Asset)
            .Set(ResourcePaths.InputActionsFile, _inputActions.Asset);

        public void Wire(Camera camera)
        {
            _camera = camera;
        }

        // セーブ地点の進みを書く置き場。Awake より前に入れなければ、Play では FileSaveStorage を使う。
        public void UseSaves(GameKit.Core.ISaveStorage storage)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        // 別の部屋を遊ぶゲームが同じ名前のセーブを読むと、知らない部屋のセーブを断って始めからになるので、シーンを組むときにゲームごとの名前を入れる。
        public void UseSaveSlot(string slot)
        {
            if (string.IsNullOrWhiteSpace(slot))
            {
                throw new ArgumentException("the save slot must not be empty", nameof(slot));
            }

            _saveSlot = slot.Trim();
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
            _abilities = files[ResourcePaths.AbilitiesFile];
            _enemies = files[ResourcePaths.EnemiesFile];
            _behaviors = files[ResourcePaths.BehaviorsFile];
            _rooms = files[ResourcePaths.RoomsFile];
            _inputActions = files[ResourcePaths.InputActionsFile];
        }

        // シーンの組み立てと Play で同じ読み方をするよう、読む元を差し替えの参照か Resources から決めるところまでをここに置く。
        public static Content LoadContent(
            TextAsset tuning, TextAsset abilities, TextAsset enemies, TextAsset behaviors, TextAsset rooms, ICollection<string> problems)
        {
            return ContentJson.Read(
                KitDataPaths.Source(tuning, ResourcePaths.TuningPath),
                KitDataPaths.Source(abilities, ResourcePaths.AbilitiesPath),
                KitDataPaths.Source(enemies, ResourcePaths.EnemiesPath),
                KitDataPaths.Source(behaviors, ResourcePaths.BehaviorsPath),
                KitDataPaths.Source(rooms, ResourcePaths.RoomsPath),
                problems);
        }

        public static Content LoadContentFromResources(ICollection<string> problems)
        {
            return LoadContent(ResourcePaths.NewFiles(), problems);
        }

        // 空の欄はキットの Resources/Platformer のファイルで埋めて読む。
        public static Content LoadContent(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var resolved = files.WithResources(ResourcePaths.Folder);
            return ContentJson.Read(
                resolved.Source(ResourcePaths.TuningFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.AbilitiesFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.EnemiesFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.BehaviorsFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.RoomsFile, ResourcePaths.Folder),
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

        public void NewGame()
        {
            if (Content == null)
            {
                throw new InvalidOperationException("the content is read in Awake; call NewGame after it");
            }

            if (Game != null)
            {
                Unsubscribe(Game);
            }

            Game = new Game(Content, _storage, SaveSlot, OnLogged, _seed);
            ResetSteps();
            Subscribe(Game);
            if (_stage == null)
            {
                _stage = Stage.Create(Game, _look);
            }
            else
            {
                _stage.Sync(Game);
            }

            FollowPlayer();
            GameStarted?.Invoke(Game);
        }

        // 負けたら最後のセーブへ戻り、勝ったら始めから遊び直す。勝った後にセーブへ戻すと、ゴールの手前からやり直すだけになるため。
        public void Restart()
        {
            if (Game == null || Game.Outcome == Outcome.Won)
            {
                NewGame();
                return;
            }

            Game.Continue();
            ResetSteps();
            _stage?.Sync(Game);
            SnapCamera();
        }

        private static void OnLogged(string line) => Debug.Log(line);

        // 負けている間に溜まった端数の秒と押下を、遊び直した最初の刻みに持ち込まない。
        private void ResetSteps()
        {
            _steps = new GameKit.Core.FixedStep(Content.Spec.StepsPerSecond, Content.Spec.MaxStepsPerFrame);
            _presses.Clear();
        }

        private void Awake()
        {
            var problems = new List<string>();
            Content = ReadContent(problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            var input = ResolveInputActions();
            if (input == null)
            {
                Debug.LogError(Log.NoInputActions(KitDataPaths.SourceName(ResourcePaths.InputActionsPath)));
                enabled = false;
                return;
            }

            try
            {
                Controls = Controls.Load(input.text);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError(Log.InputActionsRejected(input.name, e.Message));
                enabled = false;
                return;
            }

            _storage ??= CreateStorage();
            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }

            EnsureCamera();
        }

        // Awake で始めないのは、Awake の順は決まっておらず、ほかの部品が Awake で GameStarted に付く前に最初の GameStarted を出しうるため。
        private void Start()
        {
            NewGame();
        }

        // 置き場を作れない環境 (書き込めない persistentDataPath など) でも遊べるよう、セーブを Game の中にだけ残して続ける。
        private static GameKit.Core.ISaveStorage CreateStorage()
        {
            try
            {
                return FileSaveStorage.CreateDefault();
            }
            catch (Exception e) when (e is ArgumentException || e is System.IO.IOException || e is UnauthorizedAccessException || e is NotSupportedException)
            {
                Debug.LogWarning(Log.SaveFolderUnavailable(e.Message));
                return null;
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

            Controls?.Dispose();
            Controls = null;
            if (_stage != null)
            {
                Destroy(_stage.gameObject);
            }
        }

        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            if (Game.Outcome != Outcome.None)
            {
                if (Controls.Restart.WasPressedThisFrame())
                {
                    Restart();
                }
            }
            else
            {
                var input = Controls.Read();
                _presses.Add(input.Presses);
                var steps = _steps.Advance(Time.deltaTime);
                for (var i = 0; i < steps && Game.Outcome == Outcome.None; i++)
                {
                    Game.Step(input.WithPresses(_presses.TakePresses()));
                }
            }

            _stage.Sync(Game);
        }

        // 置き場所は CameraRig が LateUpdate で決めるので、ここでは正射影の大きさと奥行きだけを合わせる。
        private void LateUpdate()
        {
            if (!IsReady || _camera == null)
            {
                return;
            }

            SideCamera.Lens(_camera, Content.Spec.CameraHeight, Content.Spec.CameraDistance);
        }

        private void EnsureCamera()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_camera == null)
            {
                _camera = new GameObject("Camera").AddComponent<Camera>();
                _camera.clearFlags = CameraClearFlags.SolidColor;
                _camera.backgroundColor = Color.black;
            }

            _rig = _camera.GetComponent<CameraRig>();
            if (_rig == null)
            {
                _rig = _camera.gameObject.AddComponent<CameraRig>();
            }

            _rig.TargetCamera = _camera;
            SideCamera.Lens(_camera, Content.Spec.CameraHeight, Content.Spec.CameraDistance);
        }

        // 部屋の中で映す範囲の真ん中を追わせる。Game を作り直したときに、新しい Game の自機へ付け直す。
        private void FollowPlayer()
        {
            if (_rig == null)
            {
                return;
            }

            _rig.Offset = SideCamera.Offset(Content.Spec.CameraDistance);

            // 先読みを付けると、部屋の端で止めた点より先へカメラが進んで部屋の外を映す。遅れの上限も、部屋を移る間の流れを引き寄せないよう外す。
            _rig.UseFollow(new GameKit.Core.CameraFollowSpec(
                lookaheadSeconds: 0f,
                lookaheadMaxDistance: 0f,
                maxLagDistance: float.MaxValue));

            // 横から映すカメラを、速さで寄せたり傾けたりしないよう、手触りには止まっている入力を渡す。
            _rig.Follow(() => CameraFocus().ToNumerics(), () => default(GameKit.Core.CameraFeelInput));
            SnapCamera();
        }

        private Vector3 CameraFocus()
        {
            var focus = Game.Player.Body.Box.Center;
            return SideCamera.Focus(new Vector2(focus.X, focus.Y), new Vector2(Game.Grid.Width, Game.Grid.Height), Content.Spec.CameraHeight, _camera.aspect);
        }

        // 部屋は原点に組み直すので、追従の遅れを残すと前の部屋の位置から流れて見える。部屋に入ったら今の部屋へ置き直す。
        private void SnapCamera()
        {
            if (_rig != null && Game != null)
            {
                _rig.Snap();
            }
        }

        private void Subscribe(Game game)
        {
            game.RoomEntered += OnRoomEntered;
            game.AbilityGained += OnAbilityGained;
            game.Saved += OnSaved;
            game.PlayerHurt += OnPlayerHurt;
            game.PlayerAttacked += OnPlayerAttacked;
            game.EnemyHurt += OnEnemyHurt;
            game.EnemyKilled += OnEnemyKilled;
            game.EnemyShot += OnEnemyShot;
            game.Ended += OnEnded;
        }

        private void Unsubscribe(Game game)
        {
            game.RoomEntered -= OnRoomEntered;
            game.AbilityGained -= OnAbilityGained;
            game.Saved -= OnSaved;
            game.PlayerHurt -= OnPlayerHurt;
            game.PlayerAttacked -= OnPlayerAttacked;
            game.EnemyHurt -= OnEnemyHurt;
            game.EnemyKilled -= OnEnemyKilled;
            game.EnemyShot -= OnEnemyShot;
            game.Ended -= OnEnded;
        }

        private void OnRoomEntered(RoomSpec room, string exitId)
        {
            _sounds.RoomEntered.Play(_audio);
            SnapCamera();
        }

        private void OnAbilityGained(AbilitySpec ability, PickupSpec pickup) => _sounds.AbilityGained.Play(_audio);

        private void OnSaved(Progress progress) => _sounds.Saved.Play(_audio);

        private void OnPlayerHurt(int damage, string sourceId) => _sounds.PlayerHurt.Play(_audio);

        private void OnPlayerAttacked() => _sounds.Attack.Play(_audio);

        private void OnEnemyHurt(Enemy enemy, int damage) => _sounds.EnemyHit.Play(_audio);

        private void OnEnemyKilled(Enemy enemy) => _sounds.EnemyDown.Play(_audio);

        private void OnEnemyShot(Enemy enemy) => _sounds.EnemyShot.Play(_audio);

        private void OnEnded(Outcome outcome) => (outcome == Outcome.Won ? _sounds.Won : _sounds.Lost).Play(_audio);
    }
}
