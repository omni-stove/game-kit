using System;
using System.Collections.Generic;
using GameKit.Runtime;
using RailShooter.Core;
using UnityEngine;

namespace RailShooter.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を受け取り、
    // そのイベントと状態から自分の UI を作る。
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField]
        private AssetOverride<TextAsset> _paths;

        [SerializeField]
        private AssetOverride<TextAsset> _enemies;

        [SerializeField]
        private AssetOverride<TextAsset> _stages;

        [SerializeField]
        private AssetOverride<TextAsset> _view;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private Sounds _sounds = new Sounds();

        [SerializeField]
        private Camera _camera;

        [SerializeField, Tooltip("遊ぶステージの id (stages.json)。空か見つからなければ stages.json の先頭のステージ")]
        private string _stageId = StageCatalog.OpeningId;

        private AudioSource _audio;
        private GameKit.Core.FixedStep _step;
        private UnityEngine.Vector2 _pendingMouseAim;
        private readonly GameKit.Core.ButtonLatch _presses = new GameKit.Core.ButtonLatch();

        public event Action<Game> GameStarted;

        public Content Content { get; private set; }

        public ViewSpec View { get; private set; }

        public Game Game { get; private set; }

        public Chase Chase { get; private set; }

        public RailStage Stage { get; private set; }

        public Controls Controls { get; private set; }

        public Camera Camera => _camera;

        public Look Look => _look;

        public Sounds Sounds => _sounds;

        public string StageId => _stageId;

        public bool IsReady => Game != null && Controls != null;

        // 差し替えの欄に入っている JSON。空の欄は null で、Play ではキットの Resources/RailShooter のファイルを読む。
        public DataFileSet Files => ResourcePaths.NewFiles()
            .Set(ResourcePaths.TuningFile, _tuning.Asset)
            .Set(ResourcePaths.PathsFile, _paths.Asset)
            .Set(ResourcePaths.EnemiesFile, _enemies.Asset)
            .Set(ResourcePaths.StagesFile, _stages.Asset)
            .Set(ResourcePaths.ViewFile, _view.Asset)
            .Set(ResourcePaths.InputActionsFile, _inputActions.Asset);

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
            _paths = files[ResourcePaths.PathsFile];
            _enemies = files[ResourcePaths.EnemiesFile];
            _stages = files[ResourcePaths.StagesFile];
            _view = files[ResourcePaths.ViewFile];
            _inputActions = files[ResourcePaths.InputActionsFile];
        }

        public void UseStage(string stageId)
        {
            _stageId = stageId;
        }

        // シーンの組み立てと Play で同じ読み方をするよう、読む元を差し替えの参照か Resources から決めるところまでをここに置く。
        public static Content LoadContent(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            return ContentJson.Read(
                Source(files, ResourcePaths.TuningFile),
                Source(files, ResourcePaths.PathsFile),
                Source(files, ResourcePaths.EnemiesFile),
                Source(files, ResourcePaths.StagesFile),
                problems);
        }

        public static ViewSpec LoadView(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            return ViewJson.Read(Source(files, ResourcePaths.ViewFile), problems);
        }

        public static Content LoadContentFromResources(ICollection<string> problems)
        {
            return LoadContent(ResourcePaths.NewFiles(), problems);
        }

        // Awake の外でも同じ読み方を確かめられるよう、差し替えの参照を先に見て空なら Resources を読むところを分ける。
        public Content ReadContent(ICollection<string> problems)
        {
            return LoadContent(Files, problems);
        }

        public ViewSpec ReadView(ICollection<string> problems)
        {
            return LoadView(Files, problems);
        }

        public TextAsset ResolveInputActions()
        {
            return _inputActions.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.InputActionsPath));
        }

        // 欄の id のステージが無ければ、遊べないまま止めずに先頭のステージで始め、その旨を problems に残す。
        public static StageSpec PickStage(Content content, string stageId, ICollection<string> problems)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var stages = content.Stages.Stages;
            if (stages.Count == 0)
            {
                problems.Add(Log.Tag + " stages.json has no stage to fly");
                return null;
            }

            if (!string.IsNullOrWhiteSpace(stageId) && content.Stages.Contains(stageId.Trim()))
            {
                return content.Stages.Find(stageId.Trim());
            }

            if (!string.IsNullOrWhiteSpace(stageId))
            {
                problems.Add(Log.Tag + " no stage '" + stageId + "' in stages.json; flying '" + stages[0].Id + "' instead");
            }

            return stages[0];
        }

        // Awake を通さなくても (シーンの組み立てやテストから) 遊び始められるよう、読み込みと始めを分ける。
        public bool Prepare(ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            Content = ReadContent(problems);
            View = ReadView(problems);
            _step = new GameKit.Core.FixedStep(View.StepsPerSecond, View.MaxStepsPerFrame);
            var stage = PickStage(Content, _stageId, problems);
            if (stage == null)
            {
                return false;
            }

            _stageId = stage.Id;
            return true;
        }

        public void NewGame()
        {
            if (Content == null || View == null)
            {
                throw new InvalidOperationException("the content is not read yet; call Prepare first");
            }

            if (Game != null)
            {
                Unsubscribe(Game);
            }

            Game = Content.NewGame(_stageId);
            Subscribe(Game);
            Log.Follow(Game, line => Debug.Log(line));
            Chase = new Chase(View, Game.Spec);
            Chase.Snap(Game);
            _step?.Reset();
            _presses.Clear();

            if (Stage != null)
            {
                UnityObjects.DestroySafely(Stage.gameObject);
            }

            Stage = RailStage.Create(Game, _look, View);
            PlaceCamera();
            GameStarted?.Invoke(Game);
        }

        // 1 歩を進める。Update は固定の刻みの数だけこれを呼ぶ。
        public void Tick(InputFrame input)
        {
            if (Game == null)
            {
                throw new InvalidOperationException("no game has started");
            }

            var seconds = _step != null ? (float)_step.StepSeconds : 1f / ViewSpec.DefaultStepsPerSecond;
            Game.Step(input, seconds);
            Chase.Step(Game, seconds);
        }

        // 空の欄はキットの Resources を読む。DataFileSet.WithResources で埋めないのは、出どころの名前を Resources のファイルの名前にして、誤りのログで作り手が開くファイルを示すため。
        private static GameKit.Core.ContentSource Source(DataFileSet files, string file)
        {
            var asset = files[file];
            var resourcePath = KitDataPaths.PathIn(ResourcePaths.Folder, file);
            if (asset != null)
            {
                return KitDataPaths.Source(asset, resourcePath);
            }

            var shipped = Resources.Load<TextAsset>(resourcePath);
            return new GameKit.Core.ContentSource(shipped != null ? shipped.text : null, KitDataPaths.SourceName(resourcePath));
        }

        private void Awake()
        {
            var problems = new List<string>();
            var ready = Prepare(problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            if (!ready)
            {
                enabled = false;
                return;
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

            if (Game.IsOver)
            {
                if (Controls.Restart.WasPressedThisFrame())
                {
                    NewGame();
                }

                return;
            }

            var input = Controls.Read();
            // マウスの動いた量は InputFrame の長さ 1 の切り詰めを通さず、生の値を溜めて動いた量として Ship に渡す。切ると描画のフレームレートで照準の動く量が変わるため。
            if (Controls.AimIsMouseDelta)
            {
                var raw = Controls.ReadAimRaw();
                _pendingMouseAim += new UnityEngine.Vector2(raw.X, raw.Y);
                input = input.WithAim(System.Numerics.Vector2.Zero);
            }

            var steps = Frame(input, Time.deltaTime);
            Stage.Sync(Game, CameraRotation(), steps * (float)_step.StepSeconds);
        }

        // 1 フレームの入力で固定の刻みの数だけ進め、進めた刻みの数を返す。
        // 押した・離した瞬間を ButtonLatch に預けるのは、刻みが 0 回のフレームに押して離したボタンを次の刻みで使うため。
        public int Frame(InputFrame input, float deltaTime)
        {
            if (Game == null || _step == null)
            {
                throw new InvalidOperationException("no game has started");
            }

            _presses.Add(input.Presses);
            var steps = _step.Advance(deltaTime);
            if (steps > 0 && _pendingMouseAim != UnityEngine.Vector2.zero)
            {
                var amount = _pendingMouseAim * (1f / ViewSpec.DefaultStepsPerSecond);
                Game.Ship.ShiftAim(new System.Numerics.Vector2(amount.x, amount.y));
                _pendingMouseAim = UnityEngine.Vector2.zero;
            }

            for (var i = 0; i < steps && !Game.IsOver; i++)
            {
                Tick(input.WithPresses(_presses.TakePresses()));
            }

            return steps;
        }

        private void LateUpdate()
        {
            if (IsReady)
            {
                PlaceCamera();
            }
        }

        private Quaternion CameraRotation()
        {
            return RailStage.Rotation(Chase.Pose(Game));
        }

        private void PlaceCamera()
        {
            if (_camera == null)
            {
                return;
            }

            var pose = Chase.Pose(Game);
            _camera.transform.SetPositionAndRotation(pose.Position.ToUnity(), RailStage.Rotation(pose));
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
            game.ShotFired += OnShotFired;
            game.TargetMarked += OnTargetMarked;
            game.EnemyShotFired += OnEnemyShotFired;
            game.EnemyShotDeflected += OnEnemyShotDeflected;
            game.PlayerHit += OnPlayerHit;
            game.EnemyDestroyed += OnEnemyDestroyed;
            game.ChainDestroyed += OnChainDestroyed;
            game.RingPassed += OnRingPassed;
            game.BossAppeared += OnBossAppeared;
            game.BossPartDestroyed += OnBossPartDestroyed;
            game.Decided += OnDecided;
        }

        private void Unsubscribe(Game game)
        {
            game.ShotFired -= OnShotFired;
            game.TargetMarked -= OnTargetMarked;
            game.EnemyShotFired -= OnEnemyShotFired;
            game.EnemyShotDeflected -= OnEnemyShotDeflected;
            game.PlayerHit -= OnPlayerHit;
            game.EnemyDestroyed -= OnEnemyDestroyed;
            game.ChainDestroyed -= OnChainDestroyed;
            game.RingPassed -= OnRingPassed;
            game.BossAppeared -= OnBossAppeared;
            game.BossPartDestroyed -= OnBossPartDestroyed;
            game.Decided -= OnDecided;
        }

        private void OnShotFired(Shot shot) => (shot.Kind == GameKit.Core.ShotKind.Homing ? _sounds.HomingShot : _sounds.Shot).Play(_audio);

        private void OnTargetMarked(Target target) => _sounds.Marked.Play(_audio);

        private void OnEnemyShotFired(EnemyShot shot) => _sounds.EnemyShot.Play(_audio);

        private void OnEnemyShotDeflected(EnemyShot shot) => _sounds.Deflected.Play(_audio);

        private void OnPlayerHit(EnemyShot shot) => _sounds.PlayerHit.Play(_audio);

        private void OnEnemyDestroyed(Enemy enemy) => _sounds.EnemyDown.Play(_audio);

        private void OnChainDestroyed(Chain chain) => _sounds.Chain.Play(_audio);

        private void OnRingPassed(RingSpec ring, int healed) => _sounds.Ring.Play(_audio);

        private void OnBossAppeared(Boss boss) => _sounds.BossAppeared.Play(_audio);

        private void OnBossPartDestroyed(BossPart part) => _sounds.BossPartDown.Play(_audio);

        private void OnDecided(Outcome outcome) => (outcome == Outcome.Won ? _sounds.Won : _sounds.Lost).Play(_audio);
    }
}
