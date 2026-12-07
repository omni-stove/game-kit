using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Shmup.Core;
using UnityEngine;

namespace Shmup.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を受け取り、
    // そのイベントと状態 (Score・Player.Lives など) から自分の UI を作る。
    public sealed class Bootstrap : MonoBehaviour
    {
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
        private Look _look = new Look();

        [SerializeField]
        private Sounds _sounds = new Sounds();

        [SerializeField]
        private Camera _camera;

        private Field _field;
        private FixedClock _clock;
        private AudioSource _audio;
        private bool _bombPressed;

        public event Action<Game> GameStarted;

        public Content Content { get; private set; }

        public Game Game { get; private set; }

        public Controls Controls { get; private set; }

        public Field Field => _field;

        public Camera Camera => _camera;

        public Look Look => _look;

        public Sounds Sounds => _sounds;

        public bool IsReady => Game != null && Controls != null && _field != null;

        // 差し替えの欄に入っている JSON。空の欄は null で、Play ではキットの Resources/Shmup のファイルを読む。
        public Files Files => new Files
        {
            Tuning = _tuning.Asset,
            Patterns = _patterns.Asset,
            Enemies = _enemies.Asset,
            Stage = _stage.Asset,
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
            _patterns = files.Patterns;
            _enemies = files.Enemies;
            _stage = files.Stage;
            _inputActions = files.InputActions;
        }

        // シーンの組み立てと Play で同じ読み方をするよう、読む元を差し替えの参照か Resources から決めるところまでをここに置く。
        public static Content LoadContent(TextAsset tuning, TextAsset patterns, TextAsset enemies, TextAsset stage, ICollection<string> problems)
        {
            return ContentJson.Read(
                Source(tuning, ResourcePaths.TuningPath),
                Source(patterns, ResourcePaths.PatternsPath),
                Source(enemies, ResourcePaths.EnemiesPath),
                Source(stage, ResourcePaths.StagePath),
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
                new AssetOverride<TextAsset>(files.Patterns).Resolve(() => Resources.Load<TextAsset>(ResourcePaths.PatternsPath)),
                new AssetOverride<TextAsset>(files.Enemies).Resolve(() => Resources.Load<TextAsset>(ResourcePaths.EnemiesPath)),
                new AssetOverride<TextAsset>(files.Stage).Resolve(() => Resources.Load<TextAsset>(ResourcePaths.StagePath)),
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

            Game = new Game(Content);
            Subscribe(Game);
            _clock = new FixedClock(Game.StepSeconds);
            _bombPressed = false;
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

        private static GameKit.Core.ContentSource Source(TextAsset asset, string resourcePath)
        {
            return asset != null ? new GameKit.Core.ContentSource(asset.text, asset.name) : new GameKit.Core.ContentSource(null, "Resources/" + resourcePath + ".json");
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

            if (Game.IsOver && Controls.Restart.WasPressedThisFrame())
            {
                NewGame();
            }

            if (!Game.IsOver)
            {
                _bombPressed |= Controls.Bomb.WasPressedThisFrame();
                var steps = _clock.Advance(Time.deltaTime);
                for (var i = 0; i < steps && !Game.IsOver; i++)
                {
                    Game.Step(Controls.Read(_bombPressed));
                    _bombPressed = false;
                }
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

        private void Play(AssetOverride<AudioClip> clip)
        {
            if (_audio != null && clip.IsSet)
            {
                _audio.PlayOneShot(clip.Asset);
            }
        }

        private static void OnLogged(string line) => Debug.Log(line);

        private void OnPlayerHit(Player player) => Play(_sounds.PlayerHit);

        private void OnBombed(Player player) => Play(_sounds.Bomb);

        private void OnEnemyAppeared(Enemy enemy)
        {
            if (enemy.IsBoss)
            {
                Play(_sounds.BossAppeared);
            }
        }

        private void OnEnemyKilled(Enemy enemy) => Play(_sounds.EnemyDown);

        private void OnPhaseChanged(Enemy enemy) => Play(_sounds.PhaseChanged);

        private void OnEnded(Outcome outcome)
        {
            Play(outcome == Outcome.Won ? _sounds.Won : _sounds.Lost);
            if (Game.EnemyBullets.Dropped > 0)
            {
                Debug.LogWarning(Log.BulletsDropped(Game.EnemyBullets.Dropped, Game.EnemyBullets.Capacity));
            }
        }
    }
}
