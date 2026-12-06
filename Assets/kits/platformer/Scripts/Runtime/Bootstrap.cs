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
                Source(tuning, ResourcePaths.TuningPath),
                Source(abilities, ResourcePaths.AbilitiesPath),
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
            _stage?.Sync(Game);
        }

        private static GameKit.Core.ContentSource Source(TextAsset asset, string resourcePath)
        {
            return asset != null ? new GameKit.Core.ContentSource(asset.text, asset.name) : new GameKit.Core.ContentSource(null, "Resources/" + resourcePath + ".json");
        }

        private static void OnLogged(string line) => Debug.Log(line);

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
                Debug.LogError(Log.NoInputActions("Resources/" + ResourcePaths.InputActionsPath + ".json"));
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
                Game.Step(Controls.Read(), Time.deltaTime);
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

        private void Play(AssetOverride<AudioClip> clip)
        {
            if (_audio != null && clip.IsSet)
            {
                _audio.PlayOneShot(clip.Asset);
            }
        }

        private void OnRoomEntered(RoomSpec room, string exitId) => Play(_sounds.RoomEntered);

        private void OnAbilityGained(AbilitySpec ability, PickupSpec pickup) => Play(_sounds.AbilityGained);

        private void OnSaved(Progress progress) => Play(_sounds.Saved);

        private void OnPlayerHurt(int damage, string sourceId) => Play(_sounds.PlayerHurt);

        private void OnPlayerAttacked() => Play(_sounds.Attack);

        private void OnEnemyHurt(Enemy enemy, int damage) => Play(_sounds.EnemyHit);

        private void OnEnemyKilled(Enemy enemy)
        {
            Play(_sounds.EnemyDown);
            Debug.Log(Log.EnemyKilled(Game.Room.Id, enemy.Spec.Id, enemy.Index));
        }

        private void OnEnemyShot(Enemy enemy) => Play(_sounds.EnemyShot);

        private void OnEnded(Outcome outcome) => Play(outcome == Outcome.Won ? _sounds.Won : _sounds.Lost);
    }
}
