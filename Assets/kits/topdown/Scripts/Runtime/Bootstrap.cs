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

        // 差し替えの欄に入っている JSON。空の欄は null で、Play ではキットの Resources/TopDown のファイルを読む。
        public Files Files => new Files
        {
            Tuning = _tuning.Asset,
            Stamina = _stamina.Asset,
            Enemies = _enemies.Asset,
            Behaviors = _behaviors.Asset,
            Rooms = _rooms.Asset,
            InputActions = _inputActions.Asset,
        };

        public void Wire(ArenaStage stage, Camera camera)
        {
            _stage = stage;
            _camera = camera;
        }

        // 読むのは Awake の 1 度だけなので、シーンを組むときに入れる。Play の途中で入れても次に Play するまで使われない。
        public void Use(Files files)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            _tuning = files.Tuning;
            _stamina = files.Stamina;
            _enemies = files.Enemies;
            _behaviors = files.Behaviors;
            _rooms = files.Rooms;
            _inputActions = files.InputActions;
        }

        // シーンの組み立てと Play で同じ読み方をするよう、読む元を差し替えの参照か Resources から決めるところまでをここに置く。
        public static Content LoadContent(
            TextAsset tuning, TextAsset stamina, TextAsset enemies, TextAsset behaviors, TextAsset rooms, ICollection<string> problems)
        {
            return ContentJson.Read(
                Source(tuning, ResourcePaths.TuningPath),
                Source(stamina, ResourcePaths.StaminaPath),
                Source(enemies, ResourcePaths.EnemiesPath),
                Source(behaviors, ResourcePaths.BehaviorsPath),
                Source(rooms, ResourcePaths.RoomsPath),
                problems);
        }

        public static Content LoadContentFromResources(ICollection<string> problems)
        {
            return LoadContent(new Files(), problems);
        }

        public static Content LoadContent(Files files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            return LoadContent(
                new AssetOverride<TextAsset>(files.Tuning).Resolve(() => Resources.Load<TextAsset>(ResourcePaths.TuningPath)),
                new AssetOverride<TextAsset>(files.Stamina).Resolve(() => Resources.Load<TextAsset>(ResourcePaths.StaminaPath)),
                new AssetOverride<TextAsset>(files.Enemies).Resolve(() => Resources.Load<TextAsset>(ResourcePaths.EnemiesPath)),
                new AssetOverride<TextAsset>(files.Behaviors).Resolve(() => Resources.Load<TextAsset>(ResourcePaths.BehaviorsPath)),
                new AssetOverride<TextAsset>(files.Rooms).Resolve(() => Resources.Load<TextAsset>(ResourcePaths.RoomsPath)),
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

        private static ContentSource Source(TextAsset asset, string resourcePath)
        {
            return asset != null ? new ContentSource(asset.text, asset.name) : new ContentSource(null, "Resources/" + resourcePath + ".json");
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

            var player = ArenaStage.ToUnity(Game.Player.Position);
            var focus = player + (Vector3.up * (Content.Spec.PlayerHeight * 0.5f));
            _camera.transform.position = player + ArenaStage.ToUnity(Content.Spec.CameraOffset);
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

        private void Play(AssetOverride<AudioClip> clip)
        {
            if (_audio != null && clip.IsSet)
            {
                _audio.PlayOneShot(clip.Asset);
            }
        }

        private void OnPlayerAttacked() => Play(_sounds.Swing);

        private void OnPlayerDodged() => Play(_sounds.Dodge);

        private void OnPlayerHurt(int damage) => Play(_sounds.PlayerHurt);

        private void OnEnemyAttacked(Enemy enemy) => Play(_sounds.EnemyWindup);

        private void OnEnemyHurt(Enemy enemy, int damage) => Play(_sounds.EnemyHit);

        private void OnEnemyKilled(Enemy enemy) => Play(_sounds.EnemyDown);

        private void OnRoomCleared(int room)
        {
            Play(_sounds.RoomCleared);
            var rooms = Content.Layout.Rooms;
            Debug.Log(Log.RoomCleared(room, rooms[room].Id, Game.ClearedRooms + 1, rooms.Count));
        }

        private void OnEnded(Outcome outcome)
        {
            Play(outcome == Outcome.Won ? _sounds.Won : _sounds.Lost);
            Debug.Log(Log.Ended(outcome, Game.ElapsedSeconds, Game.ClearedRooms, Content.Layout.Rooms.Count));
        }
    }
}
