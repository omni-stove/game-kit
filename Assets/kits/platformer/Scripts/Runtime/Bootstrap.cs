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

        private Stage _stage;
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

        public Look Look => _look;

        public Sounds Sounds => _sounds;

        public bool IsReady => Game != null && Controls != null && _stage != null;

        // 差し替えの欄に入っている JSON。空の欄は null で、Play ではキットの Resources/Platformer のファイルを読む。
        public Files Files => new Files
        {
            Tuning = _tuning.Asset,
            Abilities = _abilities.Asset,
            Enemies = _enemies.Asset,
            Behaviors = _behaviors.Asset,
            Rooms = _rooms.Asset,
            InputActions = _inputActions.Asset,
        };

        public void Wire(Camera camera)
        {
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
            _abilities = files.Abilities;
            _enemies = files.Enemies;
            _behaviors = files.Behaviors;
            _rooms = files.Rooms;
            _inputActions = files.InputActions;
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
                new AssetOverride<TextAsset>(files.Abilities).Resolve(() => Resources.Load<TextAsset>(ResourcePaths.AbilitiesPath)),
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
            if (Content == null)
            {
                throw new InvalidOperationException("the content is read in Awake; call NewGame after it");
            }

            if (Game != null)
            {
                Unsubscribe(Game);
            }

            Game = new Game(Content, log: OnLogged, seed: _seed);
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

        private void LateUpdate()
        {
            if (!IsReady || _camera == null)
            {
                return;
            }

            var focus = Game.Player.Body.Box.Center;
            SideCamera.Frame(_camera, new Vector2(focus.X, focus.Y), new Vector2(Game.Grid.Width, Game.Grid.Height), Content.Spec.CameraHeight);
        }

        private void EnsureCamera()
        {
            if (_camera != null)
            {
                return;
            }

            _camera = Camera.main;
            if (_camera != null)
            {
                return;
            }

            _camera = new GameObject("Camera").AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.black;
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

        private void OnRoomEntered(RoomSpec room, string exitId) => _sounds.RoomEntered.Play(_audio);

        private void OnAbilityGained(AbilitySpec ability, PickupSpec pickup) => _sounds.AbilityGained.Play(_audio);

        private void OnSaved(Progress progress) => _sounds.Saved.Play(_audio);

        private void OnPlayerHurt(int damage, string sourceId) => _sounds.PlayerHurt.Play(_audio);

        private void OnPlayerAttacked() => _sounds.Attack.Play(_audio);

        private void OnEnemyHurt(Enemy enemy, int damage) => _sounds.EnemyHit.Play(_audio);

        private void OnEnemyKilled(Enemy enemy)
        {
            _sounds.EnemyDown.Play(_audio);
            Debug.Log(Log.EnemyKilled(Game.Room.Id, enemy.Spec.Id, enemy.Index));
        }

        private void OnEnemyShot(Enemy enemy) => _sounds.EnemyShot.Play(_audio);

        private void OnEnded(Outcome outcome) => (outcome == Outcome.Won ? _sounds.Won : _sounds.Lost).Play(_audio);
    }
}
