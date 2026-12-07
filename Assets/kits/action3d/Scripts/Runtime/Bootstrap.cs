using System;
using System.Collections.Generic;
using Action3D.Core;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Action3D.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を受け取り、
    // そのイベントと状態から自分の UI を作る。
    public sealed class Bootstrap : MonoBehaviour
    {
        // 止まった後の 1 フレームで刻みを溜め込みすぎないよう、1 回に渡す時間を抑える。刻みの数の上限は tuning.json の maxStepsPerFrame が決める。
        public const float MaxStepSeconds = 0.1f;

        [SerializeField]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField]
        private AssetOverride<TextAsset> _enemies;

        [SerializeField]
        private AssetOverride<TextAsset> _stages;

        [SerializeField]
        private AssetOverride<TextAsset> _camera;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private Sounds _sounds = new Sounds();

        [SerializeField]
        private Camera _sceneCamera;

        [SerializeField, Tooltip("取った星とコインの最高数を残すセーブの名前。ゲームごとに変えると、別のゲームのセーブを読まない")]
        private string _saveSlot = Game.DefaultSaveSlot;

        private ISaveStorage _storage;
        private AudioSource _audio;
        private CameraRig _rig;
        private StageView _view;
        private float _clock;

        public event Action<Game> GameStarted;

        public Content Content { get; private set; }

        public OrbitSpec OrbitSpec { get; private set; }

        public Orbit Orbit { get; private set; }

        public Game Game { get; private set; }

        public Controls Controls { get; private set; }

        public StageView View => _view;

        public Camera Camera => _sceneCamera;

        public CameraRig Rig => _rig;

        public Look Look => _look;

        public Sounds Sounds => _sounds;

        public string SaveSlot => string.IsNullOrWhiteSpace(_saveSlot) ? Game.DefaultSaveSlot : _saveSlot.Trim();

        public bool IsReady => Game != null && Controls != null;

        // 差し替えの欄に入っている JSON。空の欄は null で、Play ではキットの Resources/Action3D のファイルを読む。
        public Files Files => new Files
        {
            Tuning = _tuning.Asset,
            Enemies = _enemies.Asset,
            Stages = _stages.Asset,
            Camera = _camera.Asset,
            InputActions = _inputActions.Asset,
        };

        // 読むのは Awake の 1 度だけなので、シーンを組むときに入れる。Play の途中で入れても次に Play するまで使われない。
        public void Use(Files files)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            _tuning = files.Tuning;
            _enemies = files.Enemies;
            _stages = files.Stages;
            _camera = files.Camera;
            _inputActions = files.InputActions;
        }

        public void Wire(Camera camera)
        {
            _sceneCamera = camera;
        }

        // 取った星を書く置き場。Awake より前に入れなければ、Play では FileSaveStorage を使う。
        public void UseSaves(ISaveStorage storage)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        // 別のステージを遊ぶゲームが同じ名前のセーブを読むと、知らない星として断ったうえで自分の星で書き潰すので、シーンを組むときにゲームごとの名前を入れる。
        public void UseSaveSlot(string slot)
        {
            if (string.IsNullOrWhiteSpace(slot))
            {
                throw new ArgumentException("the save slot must not be empty", nameof(slot));
            }

            _saveSlot = slot.Trim();
        }

        // シーンの組み立てと Play で同じ読み方をするよう、読む元を差し替えの参照か Resources から決めるところまでをここに置く。
        public static Content LoadContent(TextAsset tuning, TextAsset enemies, TextAsset stages, ICollection<string> problems)
        {
            return ContentJson.Read(
                Source(tuning, ResourcePaths.TuningPath),
                Source(enemies, ResourcePaths.EnemiesPath),
                Source(stages, ResourcePaths.StagesPath),
                problems);
        }

        public static Content LoadContent(Files files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            return LoadContent(
                Resolve(files.Tuning, ResourcePaths.TuningPath),
                Resolve(files.Enemies, ResourcePaths.EnemiesPath),
                Resolve(files.Stages, ResourcePaths.StagesPath),
                problems);
        }

        public static Content LoadContentFromResources(ICollection<string> problems)
        {
            return LoadContent(new Files(), problems);
        }

        public static OrbitSpec LoadOrbit(TextAsset camera, ICollection<string> problems)
        {
            return OrbitJson.Read(Source(camera, ResourcePaths.CameraPath), problems);
        }

        public static OrbitSpec LoadOrbit(Files files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            return LoadOrbit(Resolve(files.Camera, ResourcePaths.CameraPath), problems);
        }

        // Awake の外でも同じ読み方を確かめられるよう、差し替えの参照を先に見て空なら Resources を読むところを分ける。
        public Content ReadContent(ICollection<string> problems)
        {
            return LoadContent(Files, problems);
        }

        public OrbitSpec ReadOrbit(ICollection<string> problems)
        {
            return LoadOrbit(Files, problems);
        }

        public TextAsset ResolveInputActions()
        {
            return Resolve(_inputActions.Asset, ResourcePaths.InputActionsPath);
        }

        // 負けた後や、ゲームが UI から始め直すときに呼ぶ。セーブを読み直し、ハブから遊び直す。
        public void NewGame()
        {
            if (Content == null)
            {
                throw new InvalidOperationException("the bootstrap has not read its JSON yet; it does so in Awake");
            }

            Orbit ??= new Orbit(OrbitSpec ?? OrbitSpec.Default);
            if (Game != null)
            {
                // 置き場が無いと星は Game の中にしか無いので、Game を作り直さず Restart で残す。StageEntered から ShowStage が走る。
                Game.Restart();
                GameStarted?.Invoke(Game);
                return;
            }

            Game = new Game(Content, _storage, SaveSlot, line => Debug.Log(line, this));
            Subscribe(Game);
            ShowStage();
            GameStarted?.Invoke(Game);
        }

        private static TextAsset Resolve(TextAsset set, string resourcePath)
        {
            return new AssetOverride<TextAsset>(set).Resolve(() => Resources.Load<TextAsset>(resourcePath));
        }

        private static ContentSource Source(TextAsset asset, string resourcePath)
        {
            return asset != null ? new ContentSource(asset.text, asset.name) : new ContentSource(null, "Resources/" + resourcePath + ".json");
        }

        private void Awake()
        {
            var problems = new List<string>();
            Content = ReadContent(problems);
            OrbitSpec = ReadOrbit(problems);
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

            _storage ??= CreateStorage();
            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }

            Orbit = new Orbit(OrbitSpec);
            EnsureCamera();
            NewGame();
        }

        // 置き場を作れない環境 (書き込めない persistentDataPath など) でも遊べるよう、セーブを Game の中にだけ残して続ける。
        private static ISaveStorage CreateStorage()
        {
            try
            {
                return FileSaveStorage.CreateDefault();
            }
            catch (Exception e) when (e is ArgumentException || e is System.IO.IOException || e is UnauthorizedAccessException || e is NotSupportedException)
            {
                Debug.LogWarning($"{Log.Tag} the save folder could not be used ({e.Message}); the stars are kept only until the game is closed");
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

            if (_view != null)
            {
                Destroy(_view.gameObject);
            }

            Controls?.Dispose();
            Controls = null;
        }

        // カメラの向きはこのフレームの入力で先に回し、回した向きで移動の入力を読む。カメラを置くのは CameraRig の LateUpdate。
        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            if (Game.Outcome != Outcome.None && Controls.Restart.WasPressedThisFrame())
            {
                NewGame();
                return;
            }

            var delta = Mathf.Min(Time.deltaTime, MaxStepSeconds);
            Orbit.Turn(Controls.ReadLook(), Controls.ReadPoint(), delta);
            Game.Step(Controls.Read(Orbit.Yaw), delta);
            _clock += delta;
            if (_view != null && _view.Fits(Game))
            {
                _view.Sync(Game, _clock);
            }

            AimCamera();
        }

        private void AimCamera()
        {
            if (_rig == null)
            {
                return;
            }

            var focus = Orbit.Focus(Game.Player.Feet);
            _rig.Offset = StageView.ToUnity(Orbit.Offset(focus, Game.Stage));
        }

        private void EnsureCamera()
        {
            if (_sceneCamera == null)
            {
                _sceneCamera = Camera.main;
            }

            if (_sceneCamera == null)
            {
                _sceneCamera = new GameObject("Camera").AddComponent<Camera>();
            }

            _rig = _sceneCamera.GetComponent<CameraRig>();
            if (_rig == null)
            {
                _rig = _sceneCamera.gameObject.AddComponent<CameraRig>();
            }

            _rig.TargetCamera = _sceneCamera;
            _rig.Follow(() => Orbit.Focus(Game.Player.Feet));
        }

        // 入ったステージの見た目を作り直し、カメラを自機の後ろへ戻して、追従の遅れを捨てる。
        private void ShowStage()
        {
            if (_view != null)
            {
                DestroyView(_view);
                _view = null;
            }

            _view = StageView.Create(Game, _look);
            Orbit.Reset(Game.Player.Facing);
            SnapCamera();
        }

        private void SnapCamera()
        {
            if (_rig == null || Game == null)
            {
                return;
            }

            AimCamera();
            _rig.Snap();
        }

        private static void DestroyView(StageView view)
        {
            // 消す前に隠すのは、Destroy がフレームの終わりまで待つ間に、前のステージと新しいステージの見た目が重なって映らないため。
            view.gameObject.SetActive(false);
            if (Application.isPlaying)
            {
                Destroy(view.gameObject);
            }
            else
            {
                DestroyImmediate(view.gameObject);
            }
        }

        private void Subscribe(Game game)
        {
            game.StageEntered += OnStageEntered;
            game.StarTaken += OnStarTaken;
            game.CoinTaken += OnCoinTaken;
            game.DoorOpened += OnDoorOpened;
            game.EnemyStomped += OnEnemyStomped;
            game.Fell += OnFell;
            game.PlayerHurt += OnPlayerHurt;
            game.Ended += OnEnded;
            game.PlayerMoved += OnPlayerMoved;
        }

        private void Unsubscribe(Game game)
        {
            game.StageEntered -= OnStageEntered;
            game.StarTaken -= OnStarTaken;
            game.CoinTaken -= OnCoinTaken;
            game.DoorOpened -= OnDoorOpened;
            game.EnemyStomped -= OnEnemyStomped;
            game.Fell -= OnFell;
            game.PlayerHurt -= OnPlayerHurt;
            game.Ended -= OnEnded;
            game.PlayerMoved -= OnPlayerMoved;
        }

        private void Play(AssetOverride<AudioClip> clip)
        {
            if (_audio != null && clip.IsSet)
            {
                _audio.PlayOneShot(clip.Asset);
            }
        }

        private void OnStageEntered(StageSpec stage, DoorSpec door) => ShowStage();

        private void OnStarTaken(StageSpec stage, PickupSpec star, bool first) => Play(_sounds.Star);

        private void OnCoinTaken(StageSpec stage, PickupSpec coin) => Play(_sounds.Coin);

        private void OnDoorOpened(StageSpec stage, DoorSpec door) => Play(_sounds.DoorOpened);

        private void OnEnemyStomped(Enemy enemy) => Play(_sounds.Stomp);

        private void OnFell(StageSpec stage, Checkpoint checkpoint)
        {
            Play(_sounds.Fell);
            SnapCamera();
        }

        private void OnPlayerHurt(int damage, string sourceId) => Play(_sounds.Hurt);

        private void OnEnded(Outcome outcome) => Play(outcome == Outcome.Won ? _sounds.Won : _sounds.Lost);

        private void OnPlayerMoved(PlayerEvent events)
        {
            if ((events & (PlayerEvent.Jumped | PlayerEvent.DoubleJumped | PlayerEvent.WallJumped)) != 0)
            {
                Play(_sounds.Jump);
            }

            if ((events & PlayerEvent.PoundStarted) != 0)
            {
                Play(_sounds.Pound);
            }
        }
    }
}
