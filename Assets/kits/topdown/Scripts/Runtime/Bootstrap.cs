using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using TopDown.Core;
using UnityEngine;

namespace TopDown.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を受け取り、
    // そのイベントと状態から自分の UI を作る。
    public sealed class Bootstrap : MonoBehaviour
    {
        // 止まった後の 1 フレームで壁を抜けないよう、1 回に進める時間を抑える。
        public const float MaxStepSeconds = 0.1f;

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

        public event Action<Game> GameStarted;

        public Content Content { get; private set; }

        public Game Game { get; private set; }

        public Controls Controls { get; private set; }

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
            _inputActions = files[ResourcePaths.InputActionsFile];
        }

        // シーンの組み立てと Play で同じ読み方をするよう、読む元を差し替えの参照か Resources から決めるところまでをここに置く。
        public static Content LoadContent(
            TextAsset tuning, TextAsset stamina, TextAsset enemies, TextAsset behaviors, TextAsset rooms, ICollection<string> problems)
        {
            return ContentJson.Read(
                KitDataPaths.Source(tuning, ResourcePaths.TuningPath),
                KitDataPaths.Source(stamina, ResourcePaths.StaminaPath),
                KitDataPaths.Source(enemies, ResourcePaths.EnemiesPath),
                KitDataPaths.Source(behaviors, ResourcePaths.BehaviorsPath),
                KitDataPaths.Source(rooms, ResourcePaths.RoomsPath),
                problems);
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

        public TextAsset ResolveInputActions()
        {
            return _inputActions.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.InputActionsPath));
        }

        public void NewGame()
        {
            if (Game != null)
            {
                Unsubscribe(Game);
            }

            Game = new Game(Content, _seed);
            Subscribe(Game);
            EnsureStage();
            _stage.Place(Game);
            Game.Start();
            GameStarted?.Invoke(Game);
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
                Debug.LogError($"{Log.Tag} no input actions at Resources/{ResourcePaths.InputActionsPath}.json; the game cannot be played");
                enabled = false;
                return;
            }

            try
            {
                Controls = Controls.Load(input.text);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError($"{Log.Tag} the input actions '{input.name}' could not be used: {e.Message}");
                enabled = false;
                return;
            }

            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }

            EnsureCamera();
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

            Controls?.Dispose();
            Controls = null;
        }

        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            if (Game.State == GameModeState.Ended && Controls.Restart.WasPressedThisFrame())
            {
                NewGame();
                return;
            }

            Game.Step(Controls.Read(), Mathf.Min(Time.deltaTime, MaxStepSeconds));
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
            if (_stage != null && _stage.Fits(Game))
            {
                return;
            }

            // 部屋や敵の数がシーンを組んだときと違えば、組み直さなくても遊べるよう Play の間だけ作り直す。
            if (_stage != null)
            {
                Debug.LogWarning($"{Log.Tag} the stage in the scene does not match the rooms; rebuilding it for this play (rerun the scene builder to keep it)");
                Destroy(_stage.gameObject);
            }

            _stage = ArenaStage.Create(Game, _look);
        }

        private void EnsureCamera()
        {
            if (_camera != null)
            {
                return;
            }

            _camera = Camera.main;
            if (_camera == null)
            {
                _camera = new GameObject("Camera").AddComponent<Camera>();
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
            game.RoomCleared -= OnRoomCleared;
            game.Ended -= OnEnded;
        }

        private void OnPlayerAttacked() => _sounds.Swing.Play(_audio);

        private void OnPlayerDodged() => _sounds.Dodge.Play(_audio);

        private void OnPlayerHurt(int damage) => _sounds.PlayerHurt.Play(_audio);

        private void OnEnemyAttacked(Enemy enemy) => _sounds.EnemyWindup.Play(_audio);

        private void OnEnemyHurt(Enemy enemy, int damage) => _sounds.EnemyHit.Play(_audio);

        private void OnEnemyKilled(Enemy enemy) => _sounds.EnemyDown.Play(_audio);

        private void OnRoomCleared(int room)
        {
            _sounds.RoomCleared.Play(_audio);
            var rooms = Content.Layout.Rooms;
            Debug.Log(Log.RoomCleared(room, rooms[room].Id, Game.ClearedRooms + 1, rooms.Count));
        }

        private void OnEnded(Outcome outcome)
        {
            (outcome == Outcome.Won ? _sounds.Won : _sounds.Lost).Play(_audio);
            Debug.Log(Log.Ended(outcome, Game.ElapsedSeconds, Game.ClearedRooms, Content.Layout.Rooms.Count));
        }
    }
}
